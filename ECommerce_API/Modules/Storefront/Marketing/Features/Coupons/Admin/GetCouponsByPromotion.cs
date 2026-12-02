using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Marketing.Features.Coupons
{
    public static class GetCouponsByPromotion
    {
        public sealed record Response(IEnumerable<CouponDto> Items, int Page, int Size, long Total);

        public sealed record Query(int PromotionId, int PageNumber = 1, int PageSize = 20) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var query = db.Coupons.AsNoTracking().Where(x => x.PromotionId == q.PromotionId);

                var totalCount = await query.CountAsync(ct);
                var items = await query
                    .OrderBy(x => x.CouponId)
                    .Skip((q.PageNumber - 1) * q.PageSize)
                    .Take(q.PageSize)
                    .ToListAsync(ct);

                var dtos = items.Select(c => new CouponDto(
                    c.CouponId, c.Code, c.PromotionId, c.IsRedeemed, c.RedeemedBy, c.RedeemedAt, c.OwnerId, null
                )).ToList();

                return new Response(dtos, q.PageNumber, q.PageSize, totalCount);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/promotions/{promotionId}/coupons", async (int promotionId, int? pageNumber, int? pageSize, ISender mediator, CancellationToken ct) =>
                {
                    var result = await mediator.Send(new Query(promotionId, pageNumber ?? 1, pageSize ?? 20), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("GetCouponsByPromotion")
                .WithTags("Coupons")
                .RequireAuthorization(Permissions.Promotions.View); // Temp permission
            }
        }
    }
}
