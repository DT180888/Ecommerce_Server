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

namespace ECommerce_API.Modules.Crm.Features.CustomerNotes
{
    public static class CustomerNotesEndpoints
    {
        // DTO
        public sealed record CustomerNoteDto(
            long Id,
            string UserId,
            string AuthorAdminId,
            string AuthorName,
            string Content,
            string Category,
            bool IsPinned,
            DateTime CreatedAt
        );

        // --- 1. LIST NOTES ---
        public sealed record ListCustomerNotesQuery(string UserId) : IRequest<IEnumerable<CustomerNoteDto>>;

        internal sealed class ListCustomerNotesHandler(IApplicationDbContext db) : IRequestHandler<ListCustomerNotesQuery, IEnumerable<CustomerNoteDto>>
        {
            public async Task<IEnumerable<CustomerNoteDto>> Handle(ListCustomerNotesQuery q, CancellationToken ct)
            {
                return await db.CustomerNotes
                    .AsNoTracking()
                    .Where(n => n.UserId == q.UserId)
                    .OrderByDescending(n => n.IsPinned)
                    .ThenByDescending(n => n.CreatedAt)
                    .Select(n => new CustomerNoteDto(
                        n.Id,
                        n.UserId,
                        n.AuthorAdminId,
                        n.AuthorName,
                        n.Content,
                        n.Category,
                        n.IsPinned,
                        n.CreatedAt
                    ))
                    .ToListAsync(ct);
            }
        }

        // --- 2. CREATE NOTE ---
        public sealed record CreateNoteRequest(string Content, string? Category, bool? IsPinned);

        public sealed record CreateNoteCommand(string UserId, string Content, string Category, bool IsPinned) : IRequest<CustomerNoteDto>;

        public sealed class CreateNoteValidator : AbstractValidator<CreateNoteCommand>
        {
            public CreateNoteValidator()
            {
                RuleFor(x => x.UserId).NotEmpty();
                RuleFor(x => x.Content).NotEmpty().MaximumLength(2000);
                RuleFor(x => x.Category).MaximumLength(50);
            }
        }

        internal sealed class CreateNoteHandler(IApplicationDbContext db, IUserContext userContext) : IRequestHandler<CreateNoteCommand, CustomerNoteDto>
        {
            public async Task<CustomerNoteDto> Handle(CreateNoteCommand c, CancellationToken ct)
            {
                var adminId = userContext.UserId ?? "System";
                string authorName = "Nhân viên CSKH";

                if (!string.IsNullOrWhiteSpace(userContext.UserId))
                {
                    var profile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userContext.UserId, ct);
                    if (!string.IsNullOrWhiteSpace(profile?.FullName))
                    {
                        authorName = profile.FullName;
                    }
                    else if (!string.IsNullOrWhiteSpace(userContext.Email))
                    {
                        authorName = userContext.Email;
                    }
                }

                var note = new CustomerNote
                {
                    UserId = c.UserId,
                    AuthorAdminId = adminId,
                    AuthorName = authorName,
                    Content = c.Content.Trim(),
                    Category = string.IsNullOrWhiteSpace(c.Category) ? "General" : c.Category.Trim(),
                    IsPinned = c.IsPinned,
                    CreatedAt = DateTime.UtcNow
                };

                db.CustomerNotes.Add(note);
                await db.SaveChangesAsync(ct);

                return new CustomerNoteDto(
                    note.Id,
                    note.UserId,
                    note.AuthorAdminId,
                    note.AuthorName,
                    note.Content,
                    note.Category,
                    note.IsPinned,
                    note.CreatedAt
                );
            }
        }

        // --- 3. DELETE NOTE ---
        public sealed record DeleteNoteCommand(string UserId, long NoteId) : IRequest;

        internal sealed class DeleteNoteHandler(IApplicationDbContext db) : IRequestHandler<DeleteNoteCommand>
        {
            public async Task Handle(DeleteNoteCommand c, CancellationToken ct)
            {
                var note = await db.CustomerNotes.FirstOrDefaultAsync(n => n.Id == c.NoteId && n.UserId == c.UserId, ct);
                if (note is null)
                {
                    throw new KeyNotFoundException("Ghi chú không tồn tại.");
                }

                db.CustomerNotes.Remove(note);
                await db.SaveChangesAsync(ct);
            }
        }

        // --- 4. TOGGLE PIN ---
        public sealed record TogglePinRequest(bool IsPinned);
        public sealed record TogglePinCommand(string UserId, long NoteId, bool IsPinned) : IRequest;

        internal sealed class TogglePinHandler(IApplicationDbContext db) : IRequestHandler<TogglePinCommand>
        {
            public async Task Handle(TogglePinCommand c, CancellationToken ct)
            {
                var note = await db.CustomerNotes.FirstOrDefaultAsync(n => n.Id == c.NoteId && n.UserId == c.UserId, ct);
                if (note is null)
                {
                    throw new KeyNotFoundException("Ghi chú không tồn tại.");
                }

                note.IsPinned = c.IsPinned;
                await db.SaveChangesAsync(ct);
            }
        }

        // --- ENDPOINT REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var group = app.MapGroup("api/v1/admin/customers/{userId}/notes")
                    .WithTags("Admin CRM - Customer Notes");

                group.MapGet("", async (
                    string userId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new ListCustomerNotesQuery(userId), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("ListCustomerNotes")
                .RequireAnyPermission(Permissions.Crm.ViewProfile360, Permissions.Crm.ManageNotes);

                group.MapPost("", async (
                    string userId,
                    CreateNoteRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var cmd = new CreateNoteCommand(
                        userId,
                        req.Content,
                        req.Category ?? "General",
                        req.IsPinned ?? false
                    );
                    var result = await mediator.Send(cmd, ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("CreateCustomerNote")
                .RequireAuthorization(Permissions.Crm.ManageNotes);

                group.MapDelete("{noteId:long}", async (
                    string userId,
                    long noteId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new DeleteNoteCommand(userId, noteId), ct);
                    return Results.Ok(ApiResponse.Success("Đã xóa ghi chú thành công."));
                })
                .WithName("DeleteCustomerNote")
                .RequireAuthorization(Permissions.Crm.ManageNotes);

                group.MapPatch("{noteId:long}/pin", async (
                    string userId,
                    long noteId,
                    TogglePinRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new TogglePinCommand(userId, noteId, req.IsPinned), ct);
                    var msg = req.IsPinned ? "Đã ghim ghi chú." : "Đã bỏ ghim ghi chú.";
                    return Results.Ok(ApiResponse.Success(msg));
                })
                .WithName("TogglePinCustomerNote")
                .RequireAuthorization(Permissions.Crm.ManageNotes);
            }
        }
    }
}

