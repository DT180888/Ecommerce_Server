using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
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

namespace ECommerce_API.Modules.Crm.Features.CustomerTags
{
    public static class CustomerTagsEndpoints
    {
        public sealed record CustomerTagDto(
            int Id,
            string Name,
            string ColorHex,
            string? Description,
            int CustomerCount
        );

        // --- 1. LIST ALL TAGS ---
        public sealed record ListCustomerTagsQuery : IRequest<IEnumerable<CustomerTagDto>>;

        internal sealed class ListCustomerTagsHandler(IApplicationDbContext db) : IRequestHandler<ListCustomerTagsQuery, IEnumerable<CustomerTagDto>>
        {
            public async Task<IEnumerable<CustomerTagDto>> Handle(ListCustomerTagsQuery q, CancellationToken ct)
            {
                var tags = await db.CustomerTags
                    .AsNoTracking()
                    .Include(t => t.UserTags)
                    .OrderBy(t => t.Name)
                    .Select(t => new CustomerTagDto(
                        t.Id,
                        t.Name,
                        t.ColorHex,
                        t.Description,
                        t.UserTags.Count
                    ))
                    .ToListAsync(ct);

                return tags;
            }
        }

        // --- 2. CREATE TAG ---
        public sealed record CreateTagRequest(string Name, string? ColorHex, string? Description);

        public sealed record CreateTagCommand(string Name, string ColorHex, string? Description) : IRequest<CustomerTagDto>;

        public sealed class CreateTagValidator : AbstractValidator<CreateTagCommand>
        {
            public CreateTagValidator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
                RuleFor(x => x.ColorHex).NotEmpty().MaximumLength(20);
                RuleFor(x => x.Description).MaximumLength(255);
            }
        }

        internal sealed class CreateTagHandler(IApplicationDbContext db) : IRequestHandler<CreateTagCommand, CustomerTagDto>
        {
            public async Task<CustomerTagDto> Handle(CreateTagCommand c, CancellationToken ct)
            {
                var existing = await db.CustomerTags.AnyAsync(t => t.Name.ToLower() == c.Name.Trim().ToLower(), ct);
                if (existing)
                {
                    throw new InvalidOperationException($"Nhãn '{c.Name}' đã tồn tại.");
                }

                var tag = new CustomerTag
                {
                    Name = c.Name.Trim(),
                    ColorHex = string.IsNullOrWhiteSpace(c.ColorHex) ? "#71717A" : c.ColorHex.Trim(),
                    Description = c.Description?.Trim()
                };

                db.CustomerTags.Add(tag);
                await db.SaveChangesAsync(ct);

                return new CustomerTagDto(tag.Id, tag.Name, tag.ColorHex, tag.Description, 0);
            }
        }

        // --- 3. ASSIGN TAGS TO USER ---
        public sealed record AssignTagsRequest(List<int> TagIds);

        public sealed record AssignTagsCommand(string UserId, List<int> TagIds) : IRequest;

        internal sealed class AssignTagsHandler(IApplicationDbContext db) : IRequestHandler<AssignTagsCommand>
        {
            public async Task Handle(AssignTagsCommand c, CancellationToken ct)
            {
                // Verify tags exist
                var validTagIds = await db.CustomerTags
                    .AsNoTracking()
                    .Where(t => c.TagIds.Contains(t.Id))
                    .Select(t => t.Id)
                    .ToListAsync(ct);

                // Existing tags for this user
                var existingUserTags = await db.UserCustomerTags
                    .Where(ut => ut.UserId == c.UserId)
                    .ToListAsync(ct);

                // Remove unselected
                var toRemove = existingUserTags.Where(ut => !validTagIds.Contains(ut.TagId)).ToList();
                if (toRemove.Count > 0)
                {
                    db.UserCustomerTags.RemoveRange(toRemove);
                }

                // Add new
                var existingIds = existingUserTags.Select(ut => ut.TagId).ToHashSet();
                var now = DateTime.UtcNow;
                foreach (var tagId in validTagIds)
                {
                    if (!existingIds.Contains(tagId))
                    {
                        db.UserCustomerTags.Add(new UserCustomerTag
                        {
                            UserId = c.UserId,
                            TagId = tagId,
                            AssignedAt = now
                        });
                    }
                }

                await db.SaveChangesAsync(ct);
            }
        }

        // --- ENDPOINT REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                // Tags management group
                var tagGroup = app.MapGroup("api/v1/admin/customers/tags")
                    .WithTags("Admin CRM - Customer Tags");

                tagGroup.MapGet("", async (ISender mediator, CancellationToken ct) =>
                {
                    var result = await mediator.Send(new ListCustomerTagsQuery(), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("ListCustomerTags")
                .RequireAnyPermission(Permissions.Crm.ViewProfile360, Permissions.Crm.ManageTags);

                tagGroup.MapPost("", async (CreateTagRequest req, ISender mediator, CancellationToken ct) =>
                {
                    var cmd = new CreateTagCommand(req.Name, req.ColorHex ?? "#71717A", req.Description);
                    var result = await mediator.Send(cmd, ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("CreateCustomerTag")
                .RequireAuthorization(Permissions.Crm.ManageTags);

                // Assign tags to user endpoint
                app.MapPut("api/v1/admin/customers/{userId}/tags", async (
                    string userId,
                    AssignTagsRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new AssignTagsCommand(userId, req.TagIds ?? new List<int>()), ct);
                    return Results.Ok(ApiResponse.Success("Đã cập nhật nhãn cho khách hàng."));
                })
                .WithTags("Admin CRM - Customer Tags")
                .WithName("AssignCustomerTags")
                .RequireAuthorization(Permissions.Crm.ManageTags);
            }
        }
    }
}

