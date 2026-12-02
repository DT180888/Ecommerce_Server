using System.Security.Claims;
using ECommerce_API.Common.Extensions;
using ECommerce_Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace ECommerce_API.Infrastructure.Services;

[RegisterScoped]
public sealed class UserContext : IUserContext
{
    private readonly IHttpContextAccessor _http;

    public UserContext(IHttpContextAccessor http)
    {
        _http = http;
    }

    public string? UserId =>
        _http.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public string? Email =>
        _http.HttpContext?.User?.FindFirst(ClaimTypes.Email)?.Value;

    public string? Role =>
        _http.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
}
