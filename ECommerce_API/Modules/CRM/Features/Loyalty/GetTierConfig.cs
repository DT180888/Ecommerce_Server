using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Loyalty
{
    public static class GetTierConfig
    {
        public sealed record TierConfigDto(
            string TierName,
            string ColorHex,
            long MinAnnualSpendMinor,
            double PointMultiplier,
            string Description,
            List<string> Perks
        );

        public sealed record Query : IRequest<IEnumerable<TierConfigDto>>;

        internal sealed class Handler : IRequestHandler<Query, IEnumerable<TierConfigDto>>
        {
            public Task<IEnumerable<TierConfigDto>> Handle(Query q, CancellationToken ct)
            {
                var tiers = new List<TierConfigDto>
                {
                    new(
                        TierName: "Standard",
                        ColorHex: "#71717A",
                        MinAnnualSpendMinor: 0,
                        PointMultiplier: 1.0,
                        Description: "Hạng thành viên tiêu chuẩn dành cho khách hàng mới.",
                        Perks: new() { "Tích 1 điểm cho mỗi 10.000 đ chi tiêu", "Nhận ưu đãi vào dịp sinh nhật" }
                    ),
                    new(
                        TierName: "Silver",
                        ColorHex: "#94A3B8",
                        MinAnnualSpendMinor: LoyaltyEngine.SilverThresholdMinor,
                        PointMultiplier: 1.2,
                        Description: "Hạng Bạc dành cho khách hàng chi tiêu từ 5.000.000 đ/năm.",
                        Perks: new() { "Hệ số tích điểm x1.2", "Voucher sinh nhật 100.000 đ", "Ưu tiên xử lý đổi trả RMA" }
                    ),
                    new(
                        TierName: "Gold",
                        ColorHex: "#F59E0B",
                        MinAnnualSpendMinor: LoyaltyEngine.GoldThresholdMinor,
                        PointMultiplier: 1.5,
                        Description: "Hạng Vàng dành cho khách hàng chi tiêu từ 15.000.000 đ/năm.",
                        Perks: new() { "Hệ số tích điểm x1.5", "Voucher sinh nhật 200.000 đ", "Miễn phí vận chuyển 3 đơn/tháng", "Hỗ trợ riêng qua hotline VIP" }
                    ),
                    new(
                        TierName: "Diamond",
                        ColorHex: "#06B6D4",
                        MinAnnualSpendMinor: LoyaltyEngine.DiamondThresholdMinor,
                        PointMultiplier: 2.0,
                        Description: "Hạng Kim Cương cao cấp nhất dành cho khách hàng chi tiêu từ 30.000.000 đ/năm.",
                        Perks: new() { "Hệ số tích điểm x2.0", "Voucher sinh nhật 500.000 đ", "Miễn phí vận chuyển toàn bộ đơn hàng", "Trải nghiệm sớm các bộ sưu tập mới" }
                    )
                };

                return Task.FromResult<IEnumerable<TierConfigDto>>(tiers);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/loyalty/tiers-config", async (
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new Query(), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Admin CRM - Loyalty")
                .WithName("GetLoyaltyTiersConfigAdmin")
                .RequireAuthorization(Permissions.Crm.ViewLoyalty);

                app.MapGet("api/v1/loyalty/tiers-config", async (
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new Query(), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Customer Portal - Loyalty")
                .WithName("GetLoyaltyTiersConfigPublic")
                .AllowAnonymous();
            }
        }
    }
}

