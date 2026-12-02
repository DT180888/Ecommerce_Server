using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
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

namespace ECommerce_API.Modules.Marketing.Features.Reviews.Admin
{
    public static class AdminReviewManagement
    {
        // --- 1. GET ALL REVIEWS (ADMIN) ---
        public sealed record ListAdminReviewsQuery(
            long? ProductId = null,
            byte? Rating = null,
            string? Ratings = null,
            bool? IsApproved = null,
            string? Title = null,
            string? Content = null,
            string? Keyword = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            string? SortBy = null,
            string? SortDir = null,
            int Page = 1,
            int Size = 20
        ) : IRequest<ListAdminReviewsResponse>;

        public sealed record ListAdminReviewsResponse(
            IEnumerable<AdminReviewDto> Items,
            int Page,
            int Size,
            long Total
        );

        public sealed record AdminReviewDto(
            long ReviewId,
            long ProductId,
            string ProductName,
            string UserId,
            string ReviewerName,
            byte Rating,
            string? Title,
            string? Content,
            bool IsApproved,
            DateTime CreatedAt,
            string? ReplyMessage,
            string? RepliedByName,
            DateTime? RepliedAt
        );

        internal sealed class ListAdminReviewsHandler(IApplicationDbContext db) : IRequestHandler<ListAdminReviewsQuery, ListAdminReviewsResponse>
        {
            public async Task<ListAdminReviewsResponse> Handle(ListAdminReviewsQuery q, CancellationToken ct)
            {
                var query = db.ProductReviews.AsNoTracking().AsQueryable();

                if (q.ProductId.HasValue && q.ProductId.Value > 0)
                {
                    query = query.Where(r => r.ProductId == q.ProductId.Value);
                }

                if (q.Rating.HasValue && q.Rating.Value >= 1 && q.Rating.Value <= 5)
                {
                    query = query.Where(r => r.Rating == q.Rating.Value);
                }
                else if (!string.IsNullOrWhiteSpace(q.Ratings))
                {
                    var rList = q.Ratings.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => byte.TryParse(s.Trim(), out var r) ? (byte?)r : null)
                        .Where(r => r.HasValue)
                        .Select(r => r!.Value)
                        .ToList();
                    if (rList.Any())
                    {
                        query = query.Where(r => rList.Contains(r.Rating));
                    }
                }

                if (q.IsApproved.HasValue)
                {
                    query = query.Where(r => r.IsApproved == q.IsApproved.Value);
                }

                if (!string.IsNullOrWhiteSpace(q.Title))
                {
                    var t = q.Title.Trim().ToLower();
                    query = query.Where(r => r.Title != null && r.Title.ToLower().Contains(t));
                }

                if (!string.IsNullOrWhiteSpace(q.Content))
                {
                    var c = q.Content.Trim().ToLower();
                    query = query.Where(r => r.Content != null && r.Content.ToLower().Contains(c));
                }

                if (q.CreatedFrom.HasValue)
                {
                    query = query.Where(r => r.CreatedAt >= q.CreatedFrom.Value);
                }
                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    query = query.Where(r => r.CreatedAt <= toDate);
                }

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim();
                    var matchingProductIds = db.Products
                        .AsNoTracking()
                        .Where(p => p.Name.Contains(kw))
                        .Select(p => p.ProductID);

                    query = query.Where(r =>
                        (r.Title != null && r.Title.Contains(kw)) ||
                        (r.Content != null && r.Content.Contains(kw)) ||
                        matchingProductIds.Contains(r.ProductId));
                }

                var total = await query.CountAsync(ct);

                var page = Math.Max(1, q.Page);
                var size = Math.Clamp(q.Size, 1, 100);

                var sortField = (q.SortBy ?? "created").ToLowerInvariant();
                var sortDirection = (q.SortDir ?? "desc").ToLowerInvariant();

                if (sortField.EndsWith("_asc")) { sortDirection = "asc"; sortField = sortField[..^4]; }
                else if (sortField.EndsWith("_desc")) { sortDirection = "desc"; sortField = sortField[..^5]; }

                bool isAsc = sortDirection == "asc";

                query = sortField switch
                {
                    "id" or "reviewid" => isAsc ? query.OrderBy(r => r.ReviewId) : query.OrderByDescending(r => r.ReviewId),
                    "product" or "productid" or "productname" => isAsc ? query.OrderBy(r => r.ProductId) : query.OrderByDescending(r => r.ProductId),
                    "reviewer" or "reviewername" or "user" => isAsc ? query.OrderBy(r => r.UserId) : query.OrderByDescending(r => r.UserId),
                    "title" => isAsc ? query.OrderBy(r => r.Title) : query.OrderByDescending(r => r.Title),
                    "rating" => isAsc ? query.OrderBy(r => r.Rating) : query.OrderByDescending(r => r.Rating),
                    "approved" or "isapproved" => isAsc ? query.OrderBy(r => r.IsApproved) : query.OrderByDescending(r => r.IsApproved),
                    _ => isAsc ? query.OrderBy(r => r.CreatedAt) : query.OrderByDescending(r => r.CreatedAt),
                };

                var reviewsRaw = await query
                    .Skip((page - 1) * size)
                    .Take(size)
                    .ToListAsync(ct);

                var productIds = reviewsRaw.Select(r => r.ProductId).Distinct().ToList();
                var products = await db.Products
                    .AsNoTracking()
                    .Where(p => productIds.Contains(p.ProductID))
                    .ToDictionaryAsync(p => p.ProductID, p => p.Name, ct);

                var userIds = reviewsRaw.Select(r => r.UserId).Distinct().ToList();
                var userProfiles = await db.UserProfiles
                    .AsNoTracking()
                    .Where(up => userIds.Contains(up.UserId))
                    .ToDictionaryAsync(up => up.UserId, up => up.FullName, ct);

                var dtos = reviewsRaw.Select(r =>
                {
                    products.TryGetValue(r.ProductId, out var productName);
                    userProfiles.TryGetValue(r.UserId, out var fullName);

                    return new AdminReviewDto(
                        r.ReviewId,
                        r.ProductId,
                        productName ?? $"Sản phẩm #{r.ProductId}",
                        r.UserId,
                        !string.IsNullOrWhiteSpace(fullName) ? fullName : "Khách hàng",
                        r.Rating,
                        r.Title,
                        r.Content,
                        r.IsApproved,
                        r.CreatedAt,
                        r.ReplyMessage,
                        r.RepliedByName,
                        r.RepliedAt
                    );
                });

                return new ListAdminReviewsResponse(dtos, page, size, total);
            }
        }

        // --- 2. TOGGLE APPROVE REVIEW ---
        public sealed record SetReviewApprovalRequest(bool IsApproved);

        public sealed record SetReviewApprovalCommand(long ReviewId, bool IsApproved) : IRequest;

        internal sealed class SetReviewApprovalHandler(IApplicationDbContext db) : IRequestHandler<SetReviewApprovalCommand>
        {
            public async Task Handle(SetReviewApprovalCommand c, CancellationToken ct)
            {
                var review = await db.ProductReviews.FirstOrDefaultAsync(r => r.ReviewId == c.ReviewId, ct);
                if (review is null)
                    throw new KeyNotFoundException("Review không tồn tại.");

                review.IsApproved = c.IsApproved;
                await db.SaveChangesAsync(ct);
            }
        }

        // --- 3. REPLY TO REVIEW ---
        public sealed record ReplyToReviewRequest(string Message);

        public sealed record ReplyToReviewCommand(long ReviewId, string Message) : IRequest;

        public sealed class ReplyToReviewValidator : AbstractValidator<ReplyToReviewCommand>
        {
            public ReplyToReviewValidator()
            {
                RuleFor(x => x.ReviewId).GreaterThan(0);
                RuleFor(x => x.Message).NotEmpty().MaximumLength(2000);
            }
        }

        internal sealed class ReplyToReviewHandler(IApplicationDbContext db, IUserContext userContext) : IRequestHandler<ReplyToReviewCommand>
        {
            public async Task Handle(ReplyToReviewCommand c, CancellationToken ct)
            {
                var review = await db.ProductReviews.FirstOrDefaultAsync(r => r.ReviewId == c.ReviewId, ct);
                if (review is null)
                    throw new KeyNotFoundException("Review không tồn tại.");

                var adminId = userContext.UserId;
                string authorName = "Quản trị viên";
                if (!string.IsNullOrWhiteSpace(adminId))
                {
                    var profile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == adminId, ct);
                    if (!string.IsNullOrWhiteSpace(profile?.FullName))
                    {
                        authorName = profile.FullName;
                    }
                    else if (!string.IsNullOrWhiteSpace(userContext.Email))
                    {
                        authorName = userContext.Email;
                    }
                }

                review.ReplyMessage = c.Message.Trim();
                review.RepliedByAdminId = adminId;
                review.RepliedByName = authorName;
                review.RepliedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(ct);
            }
        }

        // --- 4. DELETE REVIEW ---
        public sealed record DeleteReviewCommand(long ReviewId) : IRequest;

        internal sealed class DeleteReviewHandler(IApplicationDbContext db) : IRequestHandler<DeleteReviewCommand>
        {
            public async Task Handle(DeleteReviewCommand c, CancellationToken ct)
            {
                var review = await db.ProductReviews.FirstOrDefaultAsync(r => r.ReviewId == c.ReviewId, ct);
                if (review is null)
                    throw new KeyNotFoundException("Review không tồn tại.");

                db.ProductReviews.Remove(review);
                await db.SaveChangesAsync(ct);
            }
        }

        // --- ENDPOINT REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var group = app.MapGroup("api/v1/admin/reviews")
                    .WithTags("Admin Reviews")
                    .RequireAuthorization(Permissions.Crm.ModerateReviews);

                group.MapGet("", async (
                    long? productId,
                    byte? rating,
                    string? ratings,
                    bool? isApproved,
                    string? title,
                    string? content,
                    string? keyword,
                    DateTime? createdFrom,
                    DateTime? createdTo,
                    string? sortBy,
                    string? sort,
                    string? sortDir,
                    int? page,
                    int? size,
                    int? pageSize,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var res = await mediator.Send(new ListAdminReviewsQuery(
                        productId,
                        rating,
                        ratings,
                        isApproved,
                        title,
                        content,
                        keyword,
                        createdFrom,
                        createdTo,
                        effectiveSort,
                        sortDir,
                        effectivePage,
                        effectiveSize
                    ), ct);

                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListAdminReviews");

                group.MapPatch("{id:long}/approve", async (
                    long id,
                    SetReviewApprovalRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new SetReviewApprovalCommand(id, req.IsApproved), ct);
                    var msg = req.IsApproved ? "Đã duyệt đánh giá thành công." : "Đã ẩn đánh giá.";
                    return Results.Ok(ApiResponse.Success(msg));
                })
                .WithName("SetReviewApproval");

                group.MapPost("{id:long}/reply", async (
                    long id,
                    ReplyToReviewRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new ReplyToReviewCommand(id, req.Message), ct);
                    return Results.Ok(ApiResponse.Success("Đã phản hồi đánh giá thành công."));
                })
                .WithName("ReplyToAdminReview");

                group.MapDelete("{id:long}", async (
                    long id,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new DeleteReviewCommand(id), ct);
                    return Results.Ok(ApiResponse.Success("Đã xóa đánh giá thành công."));
                })
                .WithName("DeleteAdminReview");
            }
        }
    }
}
