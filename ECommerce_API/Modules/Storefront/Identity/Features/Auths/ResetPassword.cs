using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class ResetPassword
    {
        public sealed record Request(string UserId, string Token, string NewPassword);

        public sealed record Result(bool IsSuccess, string? Error = null, IEnumerable<IdentityError>? Errors = null, bool IsNotFound = false);

        public sealed record Command(string UserId, string Token, string NewPassword) : IRequest<Result>;

        internal sealed class Handler(UserManager<IdentityUser> users) : IRequestHandler<Command, Result>
        {
            public async Task<Result> Handle(Command request, CancellationToken ct)
            {
                var user = await users.FindByIdAsync(request.UserId);
                if (user is null)
                {
                    return new Result(false, IsNotFound: true);
                }

                string decodedToken = request.Token;
                try
                {
                    var tokenBytes = WebEncoders.Base64UrlDecode(request.Token);
                    decodedToken = Encoding.UTF8.GetString(tokenBytes);
                }
                catch
                {
                    return new Result(false, "Invalid token.");
                }

                var res = await users.ResetPasswordAsync(user, decodedToken, request.NewPassword);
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
                app.MapPost("api/v1/auth/reset-password", async (
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Command(req.UserId, req.Token, req.NewPassword), ct);
                    if (!res.IsSuccess)
                    {
                        if (res.IsNotFound)
                        {
                            return Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu"));
                        }
                        if (res.Errors != null)
                        {
                            return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", res.Errors));
                        }
                        return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", new { error = res.Error }));
                    }
                    return Results.Ok(ApiResponse.Success());
                })
                .WithName("ResetPassword")
                .WithTags("Auth")
                .AllowAnonymous();
            }
        }
    }
}
