using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Carts
{
    public static class GetMyCart
    {
        public sealed record Query(string UserId) : IRequest<Response>;

        public sealed record CartItem(
            long CartItemId,
            long SkuId,
            long ProductId,
            string ProductSlug,
            string Name,
            string SkuCode,
            long PriceMinor,
            int Quantity,
            string? PrimaryImageUrl,
            bool IsSelected
        );

        public sealed record Response(
            long CartId,
            int TotalItems,
            long SubtotalMinor,
            IEnumerable<CartItem> Items
        );

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var cart = await db.Carts.Include(c => c.CartItems)
                                         .FirstOrDefaultAsync(c => c.UserId == q.UserId, ct);

                if (cart is null)
                    return new Response(0, 0, 0, Enumerable.Empty<CartItem>());

                var skuIds = cart.CartItems.Select(i => i.SkuId).ToList();
                var skus = await db.ProductSkus
                    .Where(s => skuIds.Contains(s.Id))
                    .Select(s => new { s.Id, s.ProductId, s.SkuCode, s.PriceMinor })
                    .ToListAsync(ct);

                var productIds = skus.Select(s => s.ProductId).Distinct().ToList();
                var products = await db.Products
                    .Where(p => productIds.Contains(p.ProductID))
                    .Select(p => new { p.ProductID, p.Name, p.Slug })
                    .ToListAsync(ct);

                var primaryImages = await db.ProductImages
                    .Where(i => productIds.Contains(i.ProductId))
                    .GroupBy(i => i.ProductId)
                    .Select(g => new {
                        ProductId = g.Key,
                        Url = g.OrderByDescending(x => x.IsPrimary)
                               .ThenBy(x => x.SortOrder)
                               .Select(x => x.Url)
                               .FirstOrDefault()
                    })
                    .ToListAsync(ct);

                var items = from it in cart.CartItems
                            join s in skus on it.SkuId equals s.Id
                            join p in products on s.ProductId equals p.ProductID
                            join img in primaryImages on p.ProductID equals img.ProductId into _img
                            from img in _img.DefaultIfEmpty()
                            select new CartItem(
                                it.CartItemId,
                                it.SkuId,
                                s.ProductId,
                                p.Slug,
                                p.Name,
                                s.SkuCode,
                                it.PriceMinorSnapshot,
                                it.Quantity,
                                img?.Url,
                                it.IsSelected
                            );

                var list = items.ToList();
                var subtotal = list.Where(x => x.IsSelected).Sum(x => x.PriceMinor * x.Quantity);

                return new Response(cart.CartId, list.Sum(x => x.Quantity), subtotal, list);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId))
                    {
                        return Results.Unauthorized();
                    }

                    var response = await mediator.Send(new Query(userId), ct);
                    return Results.Ok(ApiResponse.Success(response));
                };

                app.MapGet("api/v1/me/cart", handler)
                    .WithName("GetMyCart")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapGet("api/v1/cart", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
