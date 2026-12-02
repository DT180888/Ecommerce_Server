
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ECommerce_API.Modules.Ordering.Features.Status
{
    public sealed class GetStatusDictionaries : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("api/v1/status-dictionary").WithTags("Status");

            group.MapGet("orders", () =>
            {
                var statusDict = EnumExtensions.GetOrderStatusDictionary();
                return Results.Ok(ApiResponse.Success(statusDict));
            })
            .WithName("GetOrderStatusDictionary")
            .AllowAnonymous();

            group.MapGet("payments", () =>
            {
                var statusDict = EnumExtensions.GetPaymentStatusDictionary();
                return Results.Ok(ApiResponse.Success(statusDict));
            })
            .WithName("GetPaymentStatusDictionary")
            .AllowAnonymous();

            group.MapGet("shipments", () =>
            {
                var statusDict = EnumExtensions.GetShipmentStatusDictionary();
                return Results.Ok(ApiResponse.Success(statusDict));
            })
            .WithName("GetShipmentStatusDictionary")
            .AllowAnonymous();
        }
    }
}
