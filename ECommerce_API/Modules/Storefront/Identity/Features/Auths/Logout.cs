using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Infrastructure.Services.Auth;
using ECommerce_Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class Logout
    {
        public sealed record Command(string? RemoteIp) : IRequest;

        internal sealed class Handler(
            IAuthCookieService cookies,
            ITokenService tokens,
            ECommerce_API.Modules.Storefront.Persistence.StorefrontDbContext db
        ) : IRequestHandler<Command>
        {
            public async Task Handle(Command request, CancellationToken ct)
            {
                var plain = cookies.Read();
                if (!string.IsNullOrEmpty(plain))
                {
                    var hash = tokens.ComputeHash(plain);
                    var rt = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
                    if (rt is not null)
                    {
                        rt.RevokedAt = DateTime.UtcNow;
                        rt.RevokedByIp = request.RemoteIp;
                        await db.SaveChangesAsync(ct);
                    }
                }
                cookies.Revoke();
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/auth/logout", async (
                    HttpContext context,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var remoteIp = context.Connection.RemoteIpAddress?.ToString();
                    await mediator.Send(new Command(remoteIp), ct);
                    return Results.Ok(ApiResponse.Success());
                })
                .WithName("Logout")
                .WithTags("Auth")
                .RequireAuthorization();
            }
        }
    }
}
