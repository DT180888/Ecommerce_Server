using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Uploads
{
    public static class UploadTempImage
    {
        public sealed record Command(List<IFormFile> Files) : IRequest<List<ImageStoredResult>>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Files).NotNull().WithMessage("Files list cannot be null.");
                RuleFor(x => x.Files.Count).GreaterThan(0).WithMessage("No files uploaded.");
            }
        }

        internal sealed class Handler(IImageStorage storage) : IRequestHandler<Command, List<ImageStoredResult>>
        {
            public async Task<List<ImageStoredResult>> Handle(Command c, CancellationToken ct)
            {
                if (c.Files is null || c.Files.Count == 0)
                    throw new InvalidOperationException("No files uploaded.");

                var results = new List<ImageStoredResult>();
                foreach (var file in c.Files)
                {
                    if (file.Length == 0)
                        throw new InvalidOperationException("File is empty.");

                    var res = await storage.SaveAsync(file, "tmp", ct);
                    results.Add(res);
                }
                return results;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/uploads/tmp", async (
                    IFormFileCollection files,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var fileList = files?.ToList() ?? new List<IFormFile>();
                    var res = await mediator.Send(new Command(fileList), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("UploadTempImage")
                .WithTags("Uploads")
                .DisableAntiforgery()
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
