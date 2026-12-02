using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class ChangePassword
    {
        public sealed record Request(string CurrentPassword, string NewPassword);

        public sealed record Result(bool IsSuccess, IEnumerable<IdentityError>? Errors = null, bool IsUnauthorized = false);

        public sealed record Command(string CurrentPassword, string NewPassword) : IRequest<Result>;

        internal sealed class Handler(
            UserManager<IdentityUser> users,
            IUserContext userContext
        ) : IRequestHandler<Command, Result>
        {
            public async Task<Result> Handle(Command request, CancellationToken ct)
            {
                var userId = userContext.UserId;
                if (string.IsNullOrEmpty(userId))
                {
                    return new Result(false, IsUnauthorized: true);
                }

                var user = await users.FindByIdAsync(userId);
                if (user is null)
                {
                    return new Result(false, IsUnauthorized: true);
                }

                var res = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
                if (res.Succeeded)
                {
                    return new Result(true);
                }

                return new Result(false, Errors: res.Errors);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/auth/change-password", async (
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Command(req.CurrentPassword, req.NewPassword), ct);
                    if (!res.IsSuccess)
                    {
                        if (res.IsUnauthorized)
                        {
                            return Results.Unauthorized();
                        }
                        return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", res.Errors));
                    }
                    return Results.Ok(ApiResponse.Success());
                })
                .WithName("ChangePassword")
                .WithTags("Auth")
                .RequireAuthorization();
            }
        }
    }
}
