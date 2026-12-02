using System;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace ECommerce_API.Modules.Catalog.Features.Uploads
{
    public static class DeleteImage
    {
        public sealed record Command(string RelativePath) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.RelativePath)
                    .NotEmpty()
                    .WithMessage("Image relative path is required.");
            }
        }

        internal sealed class Handler(IImageStorage storage) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                if (!string.IsNullOrWhiteSpace(c.RelativePath))
                {
                    await storage.DeleteAsync(c.RelativePath, ct);
                }
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/uploads", async (
                    [FromQuery] string path,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(path), ct);
                    return Results.Ok(ApiResponse.Success("Image deleted successfully."));
                })
                .WithName("DeleteImage")
                .WithTags("Uploads")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
