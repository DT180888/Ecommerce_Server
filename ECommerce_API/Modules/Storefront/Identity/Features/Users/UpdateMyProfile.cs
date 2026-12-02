using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Common.Models;
using ECommerce_Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Users
{
    public static class UpdateMyProfile
    {
        public sealed record Request(
            string? FullName,
            string? Phone,
            DateOnly? DateOfBirth
        );

        public sealed record Command(
            string? FullName,
            string? Phone,
            DateOnly? DateOfBirth
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.FullName).MaximumLength(100);
                RuleFor(x => x.Phone).MaximumLength(20);
            }
        }

        internal sealed class Handler(
            IApplicationDbContext db,
            IUserContext userContext) : IRequestHandler<Command>
        {
            public async Task Handle(Command cmd, CancellationToken ct)
            {
                var userId = userContext.UserId;
                if (string.IsNullOrEmpty(userId))
                {
                    throw new UnauthorizedAccessException();
                }

                var profile = await db.UserProfiles
                    .FirstOrDefaultAsync(x => x.UserId == userId, ct);

                if (profile == null)
                {
                    profile = new UserProfile
                    {
                        UserId = userId,
                        FullName = cmd.FullName,
                        Phone = cmd.Phone,
                        DateOfBirth = cmd.DateOfBirth,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = userId
                    };
                    db.UserProfiles.Add(profile);
                }
                else
                {
                    profile.FullName = cmd.FullName;
                    profile.Phone = cmd.Phone;
                    profile.DateOfBirth = cmd.DateOfBirth;
                    profile.UpdatedAt = DateTime.UtcNow;
                    profile.UpdatedBy = userId;
                }

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(
                        req.FullName,
                        req.Phone,
                        req.DateOfBirth
                    ), ct);

                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapPut("api/v1/me/profile", handler)
                    .WithName("UpdateMyProfile")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapPut("api/v1/users/me/profile", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
