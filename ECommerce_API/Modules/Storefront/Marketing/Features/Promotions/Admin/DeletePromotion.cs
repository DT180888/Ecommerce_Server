using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Marketing.Features.Promotions
{
    public static class DeletePromotion
    {
        public sealed record Command(int Id) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var promotion = await db.Promotions.FindAsync([c.Id], ct);
                if (promotion == null) throw new InvalidOperationException("Promotion not found.");

                db.Promotions.Remove(promotion);
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/promotions/{id}", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("DeletePromotion")
                .WithTags("Promotions")
                .RequireAuthorization(Permissions.Promotions.Delete);
            }
        }
    }
}
