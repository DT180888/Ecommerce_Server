using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Users.Admin
{
    public static class AssignRole
    {
        public sealed record Request(string Role);

        public sealed record Command(string UserId, string RoleName) : IRequest<bool>;

        internal sealed class Handler(IIdentityService identityService)
            : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                return await identityService.AssignRoleAsync(request.UserId, request.RoleName);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/admin/users/{userId}/roles", async (
                    string userId,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var command = new Command(userId, req.Role);
                    var result = await mediator.Send(command, ct);

                    if (!result)
                    {
                        return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", new { error = "Không tìm thấy user hoặc lỗi hệ thống." }));
                    }

                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("AssignRoleAdmin")
                .WithTags("AdminUsers")
                .RequireAuthorization(Permissions.Users.ManageRoles);
            }
        }
    }
}
