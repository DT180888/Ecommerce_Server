using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_API.Modules.Ordering.Features.Reports.Customers;
using ECommerce_API.Modules.Ordering.Features.Reports.Marketing;
using ECommerce_API.Modules.Ordering.Features.Reports.Sales;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Reports.Export
{
    public sealed class ExportReportEndpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("api/v1/admin/reports/{reportType}/export", async (
                [FromRoute] string reportType,
                [FromQuery] DateTime? from,
                [FromQuery] DateTime? to,
                [FromQuery] string? keyword,
                [FromQuery] int? parentId,
                [FromQuery] long? minSpendMinor,
                ISender mediator,
                CancellationToken ct) =>
            {
                var type = reportType.Trim().ToLowerInvariant();
                var dateSuffix = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");

                return type switch
                {
                    "customers" => await ExportCustomers(mediator, from, to, keyword, minSpendMinor, dateSuffix, ct),
                    "sales-by-category" or "category" => await ExportCategorySales(mediator, from, to, parentId, keyword, dateSuffix, ct),
                    "sales-by-brand" or "brand" => await ExportBrandSales(mediator, from, to, keyword, dateSuffix, ct),
                    "promotions-roi" or "promotions" => await ExportPromotionRoi(mediator, from, to, keyword, dateSuffix, ct),
                    _ => Results.BadRequest(new { message = $"Loại báo cáo '{reportType}' không hỗ trợ xuất file." })
                };
            })
            .WithName("ExportAdminReport")
            .WithTags("Reports")
            .RequireAuthorization(Permissions.Reports.Export);
        }

        private static async Task<IResult> ExportCustomers(
            ISender mediator,
            DateTime? from,
            DateTime? to,
            string? keyword,
            long? minSpendMinor,
            string dateSuffix,
            CancellationToken ct)
        {
            // Fetch all items for export
            var query = new GetTopCustomersReport.Query(from, to, keyword, minSpendMinor, "totalSpend", "desc", 1, 5000, IsExport: true);
            var report = await mediator.Send(query, ct);

            var sb = new StringBuilder();
            sb.AppendLine("Mã khách hàng,Họ và tên,Email,Số điện thoại,Tổng chi tiêu (VND),Số đơn hàng,Giá trị đơn TB (VND),Ngày mua đầu,Ngày mua cuối,Số ngày chưa mua lại,Phân hạng");

            foreach (var item in report.Items)
            {
                sb.AppendLine(string.Join(",",
                    Escape(item.UserId),
                    Escape(item.FullName ?? "Chưa đặt tên"),
                    Escape(item.Email ?? ""),
                    Escape(item.Phone ?? ""),
                    item.PeriodSpendMinor,
                    item.PeriodOrdersCount,
                    item.AverageOrderValueMinor,
                    item.FirstOrderDate.ToString("yyyy-MM-dd HH:mm"),
                    item.LastOrderDate.ToString("yyyy-MM-dd HH:mm"),
                    item.DaysSinceLastOrder,
                    Escape(item.CustomerTier)
                ));
            }

            return CreateCsvFileResult(sb.ToString(), $"BaoCao_KhachHang_{dateSuffix}.csv");
        }

        private static async Task<IResult> ExportCategorySales(
            ISender mediator,
            DateTime? from,
            DateTime? to,
            int? parentId,
            string? keyword,
            string dateSuffix,
            CancellationToken ct)
        {
            var query = new GetSalesByCategoryReport.Query(from, to, parentId, keyword, "revenue", "desc", 1, 5000, IsExport: true);
            var report = await mediator.Send(query, ct);

            var sb = new StringBuilder();
            sb.AppendLine("Mã danh mục,Tên danh mục,Đường dẫn (Slug),Số đơn hàng,Số lượng bán,Doanh thu (VND),Tỷ trọng (%)");

            foreach (var item in report.Items)
            {
                sb.AppendLine(string.Join(",",
                    item.CategoryId,
                    Escape(item.CategoryName),
                    Escape(item.CategorySlug),
                    item.TotalOrdersCount,
                    item.TotalQuantitySold,
                    item.TotalRevenueMinor,
                    item.ContributionPercentage
                ));
            }

            return CreateCsvFileResult(sb.ToString(), $"BaoCao_DoanhSo_DanhMuc_{dateSuffix}.csv");
        }

        private static async Task<IResult> ExportBrandSales(
            ISender mediator,
            DateTime? from,
            DateTime? to,
            string? keyword,
            string dateSuffix,
            CancellationToken ct)
        {
            var query = new GetSalesByBrandReport.Query(from, to, keyword, "revenue", "desc", 1, 5000, IsExport: true);
            var report = await mediator.Send(query, ct);

            var sb = new StringBuilder();
            sb.AppendLine("Mã thương hiệu,Tên thương hiệu,Số đơn hàng,Số lượng bán,Doanh thu (VND),Tỷ trọng (%)");

            foreach (var item in report.Items)
            {
                sb.AppendLine(string.Join(",",
                    item.BrandId?.ToString() ?? "",
                    Escape(item.BrandName),
                    item.TotalOrdersCount,
                    item.TotalQuantitySold,
                    item.TotalRevenueMinor,
                    item.ContributionPercentage
                ));
            }

            return CreateCsvFileResult(sb.ToString(), $"BaoCao_DoanhSo_ThuongHieu_{dateSuffix}.csv");
        }

        private static async Task<IResult> ExportPromotionRoi(
            ISender mediator,
            DateTime? from,
            DateTime? to,
            string? keyword,
            string dateSuffix,
            CancellationToken ct)
        {
            var query = new GetPromotionRoiReport.Query(from, to, keyword, "revenue", "desc", 1, 5000, IsExport: true);
            var report = await mediator.Send(query, ct);

            var sb = new StringBuilder();
            sb.AppendLine("Mã khuyến mãi,Tên chương trình,Mã Code,Số lượt dùng,Tổng tiền giảm (VND),Doanh thu mang lại (VND),Tỷ lệ chiết khấu (%),Hệ số đòn bẩy (x)");

            foreach (var item in report.Items)
            {
                sb.AppendLine(string.Join(",",
                    item.PromotionId,
                    Escape(item.PromotionName),
                    Escape(item.PromotionCode),
                    item.RedemptionsCount,
                    item.TotalDiscountMinor,
                    item.DrivenRevenueMinor,
                    item.DiscountRatioPercent,
                    item.RevenueMultiplier
                ));
            }

            return CreateCsvFileResult(sb.ToString(), $"BaoCao_HieuQua_KhuyenMai_{dateSuffix}.csv");
        }

        private static IResult CreateCsvFileResult(string csvContent, string fileName)
        {
            var preamble = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(csvContent);
            var finalBytes = new byte[preamble.Length + contentBytes.Length];

            Buffer.BlockCopy(preamble, 0, finalBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, finalBytes, preamble.Length, contentBytes.Length);

            return Results.File(finalBytes, "text/csv; charset=utf-8", fileName);
        }

        private static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }
            return value;
        }
    }
}

