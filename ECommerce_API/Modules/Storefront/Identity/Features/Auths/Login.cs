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
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;

using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class Login
    {
        public sealed record Request(string Email, string Password);

        public enum LoginStatus
        {
            Success,
            UserNotFound,
            EmailNotConfirmed,
            PasswordNotSet,
            InvalidPassword
        }

        public sealed record Result(LoginStatus Status, string? AccessToken = null, int ExpiresIn = 0);

        public sealed record Command(string Email, string Password, string? RemoteIp) : IRequest<Result>;

        internal sealed class Handler(
            UserManager<IdentityUser> users,
            RoleManager<IdentityRole> roleManager,
            ITokenService tokens,
            ECommerce_API.Modules.Storefront.Persistence.StorefrontDbContext db,
            IOptions<JwtOptions> jwt,
            IAuthCookieService cookies
        ) : IRequestHandler<Command, Result>
        {
            public async Task<Result> Handle(Command request, CancellationToken ct)
            {
                var user = await users.FindByEmailAsync(request.Email);
                if (user is null) return new Result(LoginStatus.UserNotFound);

                if (!user.EmailConfirmed) return new Result(LoginStatus.EmailNotConfirmed);

                if (user.PasswordHash is null) return new Result(LoginStatus.PasswordNotSet);

                if (!await users.CheckPasswordAsync(user, request.Password))
                    return new Result(LoginStatus.InvalidPassword);

                var roles = await users.GetRolesAsync(user);
                var extraClaims = await users.GetAllUserClaimsAsync(user, roleManager);
                var access = tokens.CreateAccessToken(user.Id, user.Email, roles, extraClaims);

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
                cookies.Issue(plain, exp);

                var jwtOptions = jwt.Value;
                return new Result(LoginStatus.Success, access, jwtOptions.ExpireMinutes * 60);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/auth/login", async (
                    Request req,
                    HttpContext context,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var remoteIp = context.Connection.RemoteIpAddress?.ToString();
                    var command = new Command(req.Email, req.Password, remoteIp);
                    var res = await mediator.Send(command, ct);

                    return res.Status switch
                    {
                        LoginStatus.UserNotFound => Results.Unauthorized(),
                        LoginStatus.EmailNotConfirmed => Results.Json(new { error = "Vui lòng xác thực email trước khi đăng nhập." }, statusCode: StatusCodes.Status403Forbidden),
                        LoginStatus.PasswordNotSet => Results.Json(new { error = "Tài khoản chưa thiết lập mật khẩu." }, statusCode: StatusCodes.Status403Forbidden),
                        LoginStatus.InvalidPassword => Results.Unauthorized(),
                        LoginStatus.Success => Results.Ok(ApiResponse.Success(new { access_token = res.AccessToken, token_type = "Bearer", expires_in = res.ExpiresIn })),
                        _ => Results.StatusCode(StatusCodes.Status500InternalServerError)
                    };
                })
                .WithName("Login")
                .WithTags("Auth")
                .AllowAnonymous();
            }
        }
    }
}
