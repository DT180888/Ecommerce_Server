using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Abstractions;

namespace ECommerce_API.Modules.Marketing.Features.Promotions
{
    public static class ListActivePromotions
    {
        public sealed record Query() : IRequest<List<PromotionDto>>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, List<PromotionDto>>
        {
            public async Task<List<PromotionDto>> Handle(Query q, CancellationToken ct)
            {
                var now = DateTime.UtcNow;
                var items = await db.Promotions
                    .AsNoTracking()
                    .Where(x => x.IsActive 
                             && (!x.StartsAt.HasValue || x.StartsAt <= now)
                             && (!x.EndsAt.HasValue || x.EndsAt >= now))
                    .OrderByDescending(x => x.PromotionId)
                    .Take(20)
                    .ToListAsync(ct);

                var dtos = items.Select(p => new PromotionDto(
                    p.PromotionId, p.Code, p.Name, p.Type, p.Value, p.StartsAt, p.EndsAt,
                    p.IsActive, p.MaxRedemptions, p.RedemptionsCount,
                    Enumerable.Empty<int>(), Enumerable.Empty<long>(),
                    p.Scope, p.MinOrderAmount, p.MaxDiscountAmount
                )).ToList();

                return dtos;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/promotions/active", async (ISender mediator, CancellationToken ct) =>
                {
                    var result = await mediator.Send(new Query(), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("ListActivePromotions")
                .WithTags("Promotions");
            }
        }
    }
}
