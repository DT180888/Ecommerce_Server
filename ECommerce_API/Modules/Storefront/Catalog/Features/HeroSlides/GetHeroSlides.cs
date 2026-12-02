using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.HeroSlides
{
    public static class GetHeroSlides
    {
        public sealed record Response(IEnumerable<HeroSlideDto> Items, int Page, int Size, long Total);

        public sealed record HeroSlideDto(
            int Id,
            string BrandText,
            string TitleText,
            string? TagText,
            string? PriceText,
            string ActionUrl,
            int SortOrder,
            bool IsActive,
            HeroSlideAssets Assets
        );

        public sealed record Query(
            bool? IsActive = null,
            int Page = 1,
            int Size = 20,
            string? Keyword = null,
            string? Title = null,
            string? Brand = null,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var src = db.HeroSlides.AsNoTracking().AsQueryable();

                if (q.IsActive.HasValue)
                {
                    src = src.Where(x => x.IsActive == q.IsActive.Value);
                }

                if (!string.IsNullOrWhiteSpace(q.Title))
                {
                    var t = q.Title.Trim().ToLower();
                    src = src.Where(x => x.TitleText.ToLower().Contains(t));
                }

                if (!string.IsNullOrWhiteSpace(q.Brand))
                {
                    var b = q.Brand.Trim().ToLower();
                    src = src.Where(x => x.BrandText.ToLower().Contains(b));
                }

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim().ToLower();
                    src = src.Where(x => x.TitleText.ToLower().Contains(kw) || x.BrandText.ToLower().Contains(kw));
                }

                var total = await src.LongCountAsync(ct);

                var sortField = (q.SortBy ?? "sortorder").ToLowerInvariant();
                var sortDirection = (q.SortDir ?? "asc").ToLowerInvariant();

                if (sortField.EndsWith("_asc")) { sortDirection = "asc"; sortField = sortField[..^4]; }
                else if (sortField.EndsWith("_desc")) { sortDirection = "desc"; sortField = sortField[..^5]; }

                bool isAsc = sortDirection == "asc";

                src = sortField switch
                {
                    "id" => isAsc ? src.OrderBy(x => x.Id) : src.OrderByDescending(x => x.Id),
                    "brand" or "brandtext" => isAsc ? src.OrderBy(x => x.BrandText) : src.OrderByDescending(x => x.BrandText),
                    "title" or "titletext" => isAsc ? src.OrderBy(x => x.TitleText) : src.OrderByDescending(x => x.TitleText),
                    "status" or "isactive" => isAsc ? src.OrderBy(x => x.IsActive) : src.OrderByDescending(x => x.IsActive),
                    _ => isAsc ? src.OrderBy(x => x.SortOrder) : src.OrderByDescending(x => x.SortOrder),
                };

                var safePage = Math.Max(1, q.Page);
                var safeSize = Math.Clamp(q.Size, 1, 100);

                var items = await src
                    .Skip((safePage - 1) * safeSize)
                    .Take(safeSize)
                    .Select(x => new HeroSlideDto(
                        x.Id,
                        x.BrandText,
                        x.TitleText,
                        x.TagText,
                        x.PriceText,
                        x.ActionUrl,
                        x.SortOrder,
                        x.IsActive,
                        x.Assets
                    ))
                    .ToListAsync(ct);

                return new Response(items, safePage, safeSize, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/hero-slides", async (
                    bool? isActive,
                    string? keyword,
                    string? title,
                    string? brand,
                    int? page,
                    int? size,
                    int? pageSize,
                    string? sortBy,
                    string? sort,
                    string? sortDir,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var res = await mediator.Send(new Query(
                        isActive,
                        effectivePage,
                        effectiveSize,
                        keyword,
                        title,
                        brand,
                        effectiveSort,
                        sortDir
                    ), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetHeroSlides")
                .WithTags("HeroSlides")
                .AllowAnonymous();
            }
        }
    }
}
