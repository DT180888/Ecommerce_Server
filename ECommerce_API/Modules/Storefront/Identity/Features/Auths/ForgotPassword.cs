using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class ForgotPassword
    {
        public sealed record Request(string Email);

        public sealed record Result(bool IsSuccess, string? Message = null, bool IsForbid = false);

        public sealed record Command(string Email) : IRequest<Result>;

        internal sealed class Handler(
            UserManager<IdentityUser> users,
            IEmailSender emailSender,
            IConfiguration configuration
        ) : IRequestHandler<Command, Result>
        {
            public async Task<Result> Handle(Command request, CancellationToken ct)
            {
                var user = await users.FindByEmailAsync(request.Email);
                if (user is null)
                {
                    return new Result(true, "Nếu email tồn tại, link reset đã được gửi.");
                }

                if (!user.EmailConfirmed)
                {
                    return new Result(false, "Email chưa được xác thực.", IsForbid: true);
                }

                var token = await users.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                var frontendUrl = (configuration["Frontend:StorefrontUrl"] ?? "http://localhost:5173").TrimEnd('/');
                var resetLink = $"{frontendUrl}/auth/reset-password?userId={user.Id}&token={encodedToken}";

                var emailBody = $@"
                    <h3>Yêu cầu đặt lại mật khẩu</h3>
                    <p>Bấm vào link dưới đây để đặt lại mật khẩu:</p>
                    <a href='{resetLink}'>Đặt lại mật khẩu</a>";

                await emailSender.SendEmailAsync(user.Email!, "Reset Password E-Commerce", emailBody);

                return new Result(true, "Đã gửi email reset password.");
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/auth/forgot-password", async (
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new Command(req.Email), ct);
                    if (!result.IsSuccess)
                    {
                        if (result.IsForbid)
                        {
                            return Results.Json(new { error = result.Message }, statusCode: StatusCodes.Status403Forbidden);
                        }
                        return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", new { error = result.Message }));
                    }
                    return Results.Ok(ApiResponse.Success(new { message = result.Message }));
                })
                .WithName("ForgotPassword")
                .WithTags("Auth")
                .AllowAnonymous();
            }
        }
    }
}
