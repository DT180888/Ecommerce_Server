using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Auths
{
    public static class Register
    {
        public sealed record Request(string Email);

        public sealed record Command(string Email) : IRequest<string?>;

        internal sealed class Handler(IIdentityService identityService, IEmailSender emailSender, IConfiguration configuration)
            : IRequestHandler<Command, string?>
        {
            public async Task<string?> Handle(Command request, CancellationToken ct)
            {
                var (succeeded, userId, token, error) = await identityService.RegisterUserAsync(request.Email);

                if (!succeeded) return error;

                var frontendUrl = (configuration["Frontend:StorefrontUrl"] ?? "http://localhost:5173").TrimEnd('/');
                var confirmLink = $"{frontendUrl}/auth/confirm-email?userId={userId}&token={token}";

                var emailSubject = "Kích hoạt tài khoản E-Commerce";
                var emailBody = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #ddd; border-radius: 8px;'>
                    <h2 style='color: #2563eb;'>Chào mừng bạn!</h2>
                    <p>Vui lòng bấm vào nút dưới đây để kích hoạt tài khoản:</p>
                    <div style='text-align: center; margin: 30px 0;'>
                        <a href='{confirmLink}' style='background-color: #2563eb; color: white; padding: 12px 24px; text-decoration: none; border-radius: 5px; font-weight: bold;'>
                            Kích hoạt tài khoản
                        </a>
                    </div>
                </div>";

                await emailSender.SendEmailAsync(request.Email, emailSubject, emailBody);

                return null;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/auth/register", async (Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(req.Email);
                    var error = await mediator.Send(command, ct);

                    if (error != null)
                    {
                        return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", new { error }));
                    }

                    return Results.Ok(ApiResponse.Success(new { message = "Vui lòng kiểm tra email để kích hoạt tài khoản." }));
                })
                .WithName("Register")
                .WithTags("Auth")
                .AllowAnonymous();
            }
        }
    }
}
