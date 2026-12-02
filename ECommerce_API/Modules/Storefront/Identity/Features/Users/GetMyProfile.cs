using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Users
{
    public static class GetMyProfile
    {
        public sealed record Response(
            string UserId,
            string? Email,
            string? FullName,
            string? Phone,
            DateOnly? DateOfBirth,
            DateTime CreatedAt
        );

        public sealed record Query : IRequest<Response>;

        internal sealed class Handler(
            IApplicationDbContext db,
            IUserContext userContext) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query query, CancellationToken ct)
            {
                var userId = userContext.UserId;
                if (string.IsNullOrEmpty(userId))
                {
                    throw new UnauthorizedAccessException();
                }

                var profile = await db.UserProfiles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.UserId == userId, ct);

                var email = userContext.Email;

                return new Response(
                    userId,
                    email,
                    profile?.FullName,
                    profile?.Phone,
                    profile?.DateOfBirth,
                    profile?.CreatedAt ?? DateTime.UtcNow
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (ISender mediator, CancellationToken ct) =>
                {
                    var response = await mediator.Send(new Query(), ct);
                    return Results.Ok(ApiResponse.Success(response));
                };

                app.MapGet("api/v1/me/profile", handler)
                    .WithName("GetMyProfile")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapGet("api/v1/users/me/profile", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
