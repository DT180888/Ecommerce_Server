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
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Loyalty
{
    public static class AdjustLoyaltyPoints
    {
        public sealed record Request(int PointsDelta, string Reason);

        public sealed record Command(string UserId, int PointsDelta, string Reason, string AdminId) : IRequest<Response>;

        public sealed record Response(
            string UserId,
            int PointsDelta,
            int NewBalance,
            string Reason,
            DateTime AdjustedAt
        );

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.UserId).NotEmpty();
                RuleFor(x => x.PointsDelta).NotEqual(0).WithMessage("Số điểm điều chỉnh phải khác 0.");
                RuleFor(x => x.Reason).NotEmpty().MaximumLength(255).WithMessage("Lý do điều chỉnh là bắt buộc.");
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, Response>
        {
            public async Task<Response> Handle(Command c, CancellationToken ct)
            {
                var profile = await db.UserLoyaltyProfiles
                    .FirstOrDefaultAsync(p => p.UserId == c.UserId, ct);

                var now = DateTime.UtcNow;

                if (profile is null)
                {
                    profile = new UserLoyaltyProfile
                    {
                        UserId = c.UserId,
                        PointsBalance = 0,
                        LifetimePointsEarned = 0,
                        CurrentTier = "Standard",
                        AnnualSpendMinor = 0,
                        UpdatedAt = now
                    };
                    db.UserLoyaltyProfiles.Add(profile);
                }

                profile.PointsBalance = Math.Max(0, profile.PointsBalance + c.PointsDelta);
                if (c.PointsDelta > 0)
                {
                    profile.LifetimePointsEarned += c.PointsDelta;
                }
                profile.UpdatedAt = now;

                var ledger = new LoyaltyPointLedger
                {
                    UserId = c.UserId,
                    PointsDelta = c.PointsDelta,
                    BalanceAfter = profile.PointsBalance,
                    SourceType = "AdminManualAdjust",
                    Description = $"[Admin Điều chỉnh] {c.Reason.Trim()}",
                    CreatedByAdminId = c.AdminId,
                    CreatedAt = now
                };

                db.LoyaltyPointLedgers.Add(ledger);
                await db.SaveChangesAsync(ct);

                return new Response(profile.UserId, c.PointsDelta, profile.PointsBalance, c.Reason, now);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/admin/loyalty/users/{userId}/adjust-points", async (
                    string userId,
                    Request req,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var adminId = userContext.UserId ?? "Admin";
                    var result = await mediator.Send(new Command(
                        UserId: userId,
                        PointsDelta: req.PointsDelta,
                        Reason: req.Reason,
                        AdminId: adminId
                    ), ct);

                    return Results.Ok(ApiResponse.Success(result, "Điều chỉnh điểm thưởng thành công."));
                })
                .WithTags("Admin CRM - Loyalty")
                .WithName("AdjustCustomerLoyaltyPoints")
                .RequireAuthorization(Permissions.Crm.AdjustPoints);
            }
        }
    }
}

