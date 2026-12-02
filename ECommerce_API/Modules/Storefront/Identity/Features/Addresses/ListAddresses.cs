using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Addresses
{
    public static class ListAddresses
    {
        public sealed record Response(
            IEnumerable<AddressDto> Items,
            int Page,
            int Size,
            long Total
        );

        public sealed record AddressDto(
            long AddressId,
            string? Label,
            string RecipientName,
            string? Phone,
            string Line1,
            string? Line2,
            string City,
            string? State,
            string? PostalCode,
            string Country,
            bool IsDefault
        );

        public sealed record Query(int Page = 1, int Size = 20) : IRequest<Response>;

        internal sealed class Handler(
            IApplicationDbContext db,
            IUserContext userContext) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var userId = userContext.UserId;
                if (string.IsNullOrEmpty(userId))
                {
                    throw new System.UnauthorizedAccessException();
                }

                var query = db.UserAddresses
                    .AsNoTracking()
                    .Where(a => a.UserId == userId && !a.IsDeleted);

                var total = await query.LongCountAsync(ct);

                var items = await query
                    .OrderByDescending(a => a.IsDefault)
                    .ThenByDescending(a => a.CreatedAt)
                    .Skip((q.Page - 1) * q.Size)
                    .Take(q.Size)
                    .Select(a => new AddressDto(
                        a.AddressId,
                        a.Label,
                        a.RecipientName,
                        a.Phone,
                        a.Line1,
                        a.Line2,
                        a.City,
                        a.State,
                        a.PostalCode,
                        a.Country,
                        a.IsDefault
                    ))
                    .ToListAsync(ct);

                return new Response(items, q.Page, q.Size, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    [FromQuery] int? page,
                    [FromQuery] int? size,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var query = new Query(page ?? 1, size ?? 20);
                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                };

                app.MapGet("api/v1/me/addresses", handler)
                    .WithName("ListAddresses")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapGet("api/v1/addresses", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
