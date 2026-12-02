using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using FluentValidation;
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

namespace ECommerce_API.Modules.Marketing.Features.Reviews
{
    public static class CreateProductReview
    {
        public sealed record Request(byte Rating, string? Title, string? Content);

        public sealed record Command(
            long ProductId,
            string UserId,
            byte Rating,
            string? Title,
            string? Content
        ) : IRequest<Response>;

        public sealed record Response(long ReviewId);

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.ProductId).GreaterThan(0);
                RuleFor(x => x.UserId).NotEmpty();
                RuleFor(x => x.Rating)
                    .InclusiveBetween((byte)1, (byte)5)
                    .WithMessage("Rating must be between 1 and 5.");
                RuleFor(x => x.Title)
                    .MaximumLength(200)
                    .WithMessage("Title cannot exceed 200 characters.");
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, Response>
        {
            public async Task<Response> Handle(Command c, CancellationToken ct)
            {
                // 1. Verify Product exists and not deleted
                var productExists = await db.Products
                    .AnyAsync(p => p.ProductID == c.ProductId && !p.IsDeleted, ct);

                if (!productExists)
                    throw new KeyNotFoundException("Product not found.");

                // 2. Check if user has purchased this product (Order status Completed or Delivered)
                var hasPurchased = await db.Orders
                    .Where(o => o.UserId == c.UserId && 
                               (o.Status == (byte)OrderStatus.Completed || o.Status == (byte)OrderStatus.Delivered))
                    .SelectMany(o => o.OrderItems)
                    .AnyAsync(oi => oi.Sku.ProductId == c.ProductId, ct);

                if (!hasPurchased)
                    throw new InvalidOperationException("Bạn cần mua và nhận sản phẩm này thành công trước khi gửi đánh giá.");

                // 3. Check for existing review by this user on this product
                var alreadyReviewed = await db.ProductReviews
                    .AnyAsync(r => r.ProductId == c.ProductId && r.UserId == c.UserId, ct);

                if (alreadyReviewed)
                    throw new InvalidOperationException("Bạn đã gửi đánh giá cho sản phẩm này rồi.");

                // 4. Create Review (Default IsApproved = false as selected by user Choice B)
                var review = new ProductReview
                {
                    ProductId = c.ProductId,
                    UserId = c.UserId,
                    Rating = c.Rating,
                    Title = c.Title,
                    Content = c.Content,
                    IsApproved = false, // Moderation required
                    CreatedAt = DateTime.UtcNow
                };

                db.ProductReviews.Add(review);
                await db.SaveChangesAsync(ct);

                return new Response(review.ReviewId);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/products/{productId:long}/reviews", async (
                    long productId,
                    Request req,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                    var res = await mediator.Send(new Command(
                        productId,
                        userId,
                        req.Rating,
                        req.Title,
                        req.Content
                    ), ct);

                    return Results.Ok(ApiResponse.Success(res, "Gửi đánh giá thành công. Đánh giá của bạn đang chờ Admin kiểm duyệt."));
                })
                .WithName("CreateProductReview")
                .WithTags("Reviews")
                .RequireAuthorization();
            }
        }
    }
}
