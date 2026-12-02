using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Infrastructure.Services.Auth;
using ECommerce_Domain.Entities;
using ECommerce_Infrastructure.Auth;
using ECommerce_Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using ECommerce_API.Common.Security;
using ECommerce_API.Common.Contracts.Events;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class ConfirmEmailAndSetPassword
    {
        public sealed record Request(string UserId, string Token, string NewPassword);

        public sealed record Result(bool IsSuccess, string? Error, string? AccessToken = null, int ExpiresIn = 0);

        public sealed record Command(string UserId, string Token, string NewPassword, string? RemoteIp) : IRequest<Result>;

        internal sealed class Handler(
            UserManager<IdentityUser> users,
            RoleManager<IdentityRole> roles,
            ITokenService tokens,
            ECommerce_API.Modules.Storefront.Persistence.StorefrontDbContext db,
            IOptions<JwtOptions> jwt,
            IAuthCookieService cookies,
            IPublisher publisher
        ) : IRequestHandler<Command, Result>
        {
            public async Task<Result> Handle(Command request, CancellationToken ct)
            {
                var user = await users.FindByIdAsync(request.UserId);
                if (user is null) return new Result(false, "User not found.");

                string decodedToken = request.Token;
                try
                {
                    var tokenBytes = WebEncoders.Base64UrlDecode(request.Token);
                    decodedToken = Encoding.UTF8.GetString(tokenBytes);
                }
                catch
                {
                    return new Result(false, "Token không hợp lệ.");
                }

                using var transaction = await db.Database.BeginTransactionAsync(ct);
                try
                {
                    if (!user.EmailConfirmed)
                    {
                        var confirmRes = await users.ConfirmEmailAsync(user, decodedToken);
                        if (!confirmRes.Succeeded)
                        {
                            return new Result(false, string.Join(", ", confirmRes.Errors.Select(e => e.Description)));
                        }
                    }

                    if (user.PasswordHash is not null)
                    {
                        return new Result(false, "Tài khoản đã được kích hoạt trước đó.");
                    }

                    var addPwd = await users.AddPasswordAsync(user, request.NewPassword);
                    if (!addPwd.Succeeded)
                    {
                        return new Result(false, string.Join(", ", addPwd.Errors.Select(e => e.Description)));
                    }

                    const string defaultRole = "Customer";
                    if (!await roles.RoleExistsAsync(defaultRole))
                    {
                        await roles.CreateAsync(new IdentityRole(defaultRole));
                    }

                    if (!await users.IsInRoleAsync(user, defaultRole))
                    {
                        await users.AddToRoleAsync(user, defaultRole);
                    }

                    var existingProfile = await db.UserProfiles
                        .FirstOrDefaultAsync(x => x.UserId == user.Id, ct);

                    if (existingProfile == null)
                    {
                        var newProfile = new UserProfile
                        {
                            UserId = user.Id,
                            FullName = user.Email?.Split('@')[0] ?? "User",
                            CreatedAt = DateTime.UtcNow,
                            CreatedBy = user.Id,
                        };
                        db.UserProfiles.Add(newProfile);
                    }

                    var userRoles = await users.GetRolesAsync(user);
                    var extraClaims = await users.GetAllUserClaimsAsync(user, roles);
                    var access = tokens.CreateAccessToken(user.Id, user.Email, userRoles, extraClaims);
                    var (plain, hash, exp) = tokens.CreateRefreshToken();

                    db.RefreshTokens.Add(new RefreshToken
                    {
                        TokenHash = hash,
                        ExpiresAt = exp,
                        CreatedAt = DateTime.UtcNow,
                        CreatedByIp = request.RemoteIp,
                        UserId = user.Id
                    });

                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);

                    // Publish Integration Event to CRM (Decoupled In-Process Mediator)
                    try
                    {
                        await publisher.Publish(new CustomerRegisteredIntegrationEvent(
                            UserId: user.Id,
                            Email: user.Email ?? "",
                            FullName: existingProfile?.FullName ?? user.Email?.Split('@')[0] ?? "Khách hàng",
                            PhoneNumber: user.PhoneNumber,
                            RegisteredAt: DateTime.UtcNow
                        ), ct);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Integration Event Error] Failed to publish CustomerRegisteredIntegrationEvent: {ex.Message}");
                    }

                    cookies.Issue(plain, exp);

                    var jwtOptions = jwt.Value;
                    return new Result(true, null, access, jwtOptions.ExpireMinutes * 60);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync(ct);
                    return new Result(false, $"Lỗi hệ thống khi kích hoạt tài khoản: {ex.Message}");
                }
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/auth/confirm-email-set-password", async (
                    Request req,
                    HttpContext context,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var remoteIp = context.Connection.RemoteIpAddress?.ToString();
                    var command = new Command(req.UserId, req.Token, req.NewPassword, remoteIp);
                    var res = await mediator.Send(command, ct);

                    if (!res.IsSuccess)
                    {
                        return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", new { error = res.Error }));
                    }

                    return Results.Ok(ApiResponse.Success(new { access_token = res.AccessToken, token_type = "Bearer", expires_in = res.ExpiresIn }));
                })
                .WithName("ConfirmEmailAndSetPassword")
                .WithTags("Auth")
                .AllowAnonymous();
            }
        }
    }
}
