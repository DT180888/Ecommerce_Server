using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Users.Admin
{
    public static class ListUsers
    {
        public sealed record Query(
            int Page = 1,
            int Size = 20,
            string? Search = null,
            string? Email = null,
            string? FullName = null,
            string? Phone = null,
            string? Role = null,
            bool? IsLocked = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<Response>;

        public sealed record Response(
            IEnumerable<UserAdminDto> Items,
            int Page,
            int Size,
            int Total
        );

        internal sealed class Handler(IIdentityService identityService)
            : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var safePage = Math.Max(1, q.Page);
                var safeSize = Math.Clamp(q.Size, 1, 100);

                var (items, total) = await identityService.GetUsersAsync(
                    safePage,
                    safeSize,
                    q.Search,
                    q.Email,
                    q.FullName,
                    q.Phone,
                    q.Role,
                    q.IsLocked,
                    q.CreatedFrom,
                    q.CreatedTo,
                    q.SortBy,
                    q.SortDir
                );

                return new Response(items, safePage, safeSize, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/users", async (
                    int? page,
                    int? size,
                    int? pageSize,
                    string? search,
                    string? email,
                    string? fullName,
                    string? phone,
                    string? role,
                    bool? isLocked,
                    DateTime? createdFrom,
                    DateTime? createdTo,
                    string? sortBy,
                    string? sort,
                    string? sortDir,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var query = new Query(
                        effectivePage,
                        effectiveSize,
                        search,
                        email,
                        fullName,
                        phone,
                        role,
                        isLocked,
                        createdFrom,
                        createdTo,
                        effectiveSort,
                        sortDir
                    );
                    var result = await mediator.Send(query, ct);

                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("ListUsersAdmin")
                .WithTags("AdminUsers")
                .RequireAuthorization(Permissions.Users.View);
            }
        }
    }
}
