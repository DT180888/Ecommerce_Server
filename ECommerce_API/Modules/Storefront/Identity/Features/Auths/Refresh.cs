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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;

using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class Refresh
    {
        public sealed record Result(bool IsSuccess, string? AccessToken = null, int ExpiresIn = 0);

        public sealed record Command(string? RemoteIp) : IRequest<Result>;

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
                var plain = cookies.Read();
                if (string.IsNullOrEmpty(plain)) return new Result(false);

                var hash = tokens.ComputeHash(plain);
                var rt = await db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
                if (rt is null || !rt.IsActive) return new Result(false);

                var user = await users.FindByIdAsync(rt.UserId);
                if (user is null) return new Result(false);

                var (newPlain, newHash, exp) = tokens.CreateRefreshToken();
                var ip = request.RemoteIp;

                var old = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
                if (old is not null)
                {
                    old.RevokedAt = DateTime.UtcNow;
                    old.RevokedByIp = ip;
                    old.ReplacedByTokenHash = newHash;
                }

                db.RefreshTokens.Add(new RefreshToken
                {
                    TokenHash = newHash,
                    ExpiresAt = exp,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByIp = ip,
                    UserId = user.Id
                });

                await db.SaveChangesAsync(ct);
                cookies.Issue(newPlain, exp);

                var roles = await users.GetRolesAsync(user);
                var extraClaims = await users.GetAllUserClaimsAsync(user, roleManager);
                var access = tokens.CreateAccessToken(user.Id, user.Email, roles, extraClaims);

                var jwtOptions = jwt.Value;
                return new Result(true, access, jwtOptions.ExpireMinutes * 60);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/auth/refresh", async (
                    HttpContext context,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var remoteIp = context.Connection.RemoteIpAddress?.ToString();
                    var command = new Command(remoteIp);
                    var res = await mediator.Send(command, ct);

                    if (!res.IsSuccess)
                    {
                        return Results.Unauthorized();
                    }

                    return Results.Ok(ApiResponse.Success(new { access_token = res.AccessToken, token_type = "Bearer", expires_in = res.ExpiresIn }));
                })
                .WithName("Refresh")
                .WithTags("Auth")
                .AllowAnonymous();
            }
        }
    }
}
