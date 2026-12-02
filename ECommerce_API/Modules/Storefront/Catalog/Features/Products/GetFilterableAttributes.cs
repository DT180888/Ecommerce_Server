using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Products
{
    public static class GetFilterableAttributes
    {
        public sealed record FilterAttributeDto(
            int AttributeId,
            string Name,
            string Slug,
            string? Unit,
            List<string> Values
        );

        public sealed record Response(List<FilterAttributeDto> Attributes);

        public sealed record Query : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query request, CancellationToken ct)
            {
                // Lấy tất cả thuộc tính được đánh dấu là có thể lọc
                var attributes = await db.AttributeDefinitions
                    .AsNoTracking()
                    .Where(a => a.IsFilterable && !a.IsDeleted)
                    .ToListAsync(ct);

                var list = new List<FilterAttributeDto>();

                foreach (var attr in attributes)
                {
                    // Lấy các giá trị duy nhất từ thuộc tính tĩnh của sản phẩm
                    var staticValues = await db.ProductAttributeValues
                        .AsNoTracking()
                        .Where(v => v.AttributeId == attr.AttributeId && v.ValueText != null && v.ValueText != "")
                        .Select(v => v.ValueText!)
                        .Distinct()
                        .ToListAsync(ct);

                    // Lấy các giá trị duy nhất từ thuộc tính biến thể SKU
                    var variantValues = await db.SkuOptionValues
                        .AsNoTracking()
                        .Where(v => v.AttributeId == attr.AttributeId && v.Value != null && v.Value != "")
                        .Select(v => v.Value)
                        .Distinct()
                        .ToListAsync(ct);

                    var allValues = staticValues.Concat(variantValues)
                        .Distinct()
                        .OrderBy(v => v)
                        .ToList();

                    list.Add(new FilterAttributeDto(
                        attr.AttributeId,
                        attr.Name,
                        attr.Slug,
                        attr.Unit,
                        allValues
                    ));
                }

                return new Response(list);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/products/filters", async (
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetFilterableAttributes")
                .WithTags("Products")
                .AllowAnonymous();
            }
        }
    }
}
