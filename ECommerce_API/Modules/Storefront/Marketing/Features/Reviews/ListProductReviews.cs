using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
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
    public static class ListProductReviews
    {
        public sealed record Query(
            long ProductId,
            int Page = 1,
            int Size = 10,
            byte? RatingFilter = null
        ) : IRequest<Response>;

        public sealed record Response(
            double AverageRating,
            int TotalReviews,
            Dictionary<byte, int> RatingCounts,
            IEnumerable<ReviewDto> Items,
            int Page,
            int Size,
            long TotalFiltered
        );

        public sealed record ReviewDto(
            long ReviewId,
            string UserId,
            string ReviewerName,
            byte Rating,
            string? Title,
            string? Content,
            DateTime CreatedAt,
            string? ReplyMessage = null,
            string? RepliedByName = null,
            DateTime? RepliedAt = null
        );

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var baseQuery = db.ProductReviews
                    .AsNoTracking()
                    .Where(r => r.ProductId == q.ProductId && r.IsApproved);

                var totalReviews = await baseQuery.CountAsync(ct);

                if (totalReviews == 0)
                {
                    var emptyRatingCounts = new Dictionary<byte, int>
                    {
                        { 5, 0 }, { 4, 0 }, { 3, 0 }, { 2, 0 }, { 1, 0 }
                    };
                    return new Response(0, 0, emptyRatingCounts, Enumerable.Empty<ReviewDto>(), q.Page, q.Size, 0);
                }

                // Average rating
                var avgRatingRaw = await baseQuery.AverageAsync(r => (double)r.Rating, ct);
                var avgRating = Math.Round(avgRatingRaw, 1);

                // Rating distribution
                var ratingCountsGroup = await baseQuery
                    .GroupBy(r => r.Rating)
                    .Select(g => new { Rating = g.Key, Count = g.Count() })
                    .ToListAsync(ct);

                var ratingCounts = new Dictionary<byte, int>
                {
                    { 5, ratingCountsGroup.FirstOrDefault(x => x.Rating == 5)?.Count ?? 0 },
                    { 4, ratingCountsGroup.FirstOrDefault(x => x.Rating == 4)?.Count ?? 0 },
                    { 3, ratingCountsGroup.FirstOrDefault(x => x.Rating == 3)?.Count ?? 0 },
                    { 2, ratingCountsGroup.FirstOrDefault(x => x.Rating == 2)?.Count ?? 0 },
                    { 1, ratingCountsGroup.FirstOrDefault(x => x.Rating == 1)?.Count ?? 0 }
                };

                // Filter by specific rating if requested
                var filteredQuery = baseQuery;
                if (q.RatingFilter.HasValue && q.RatingFilter.Value >= 1 && q.RatingFilter.Value <= 5)
                {
                    filteredQuery = filteredQuery.Where(r => r.Rating == q.RatingFilter.Value);
                }

                var totalFiltered = await filteredQuery.CountAsync(ct);

                var page = Math.Max(1, q.Page);
                var size = Math.Clamp(q.Size, 1, 50);

                var reviewsRaw = await filteredQuery
                    .OrderByDescending(r => r.CreatedAt)
                    .Skip((page - 1) * size)
                    .Take(size)
                    .ToListAsync(ct);

                // Join with UserProfile to get User Names
                var userIds = reviewsRaw.Select(r => r.UserId).Distinct().ToList();
                var userProfiles = await db.UserProfiles
                    .AsNoTracking()
                    .Where(up => userIds.Contains(up.UserId))
                    .ToDictionaryAsync(up => up.UserId, up => up.FullName, ct);

                var reviewDtos = reviewsRaw.Select(r =>
                {
                    userProfiles.TryGetValue(r.UserId, out var fullName);
                    var name = !string.IsNullOrWhiteSpace(fullName) ? fullName : "Khách hàng";
                    return new ReviewDto(
                        r.ReviewId,
                        r.UserId,
                        name,
                        r.Rating,
                        r.Title,
                        r.Content,
                        r.CreatedAt,
                        r.ReplyMessage,
                        r.RepliedByName,
                        r.RepliedAt
                    );
                });

                return new Response(
                    avgRating,
                    totalReviews,
                    ratingCounts,
                    reviewDtos,
                    page,
                    size,
                    totalFiltered
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/catalog/products/{productId:long}/reviews", async (
                    long productId,
                    int? page,
                    int? size,
                    byte? rating,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(
                        productId,
                        page ?? 1,
                        size ?? 10,
                        rating
                    ), ct);

                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithTags("Reviews")
                .WithName("ListProductReviews")
                .AllowAnonymous();
            }
        }
    }
}
