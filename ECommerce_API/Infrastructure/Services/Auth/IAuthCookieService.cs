using System;

namespace ECommerce_API.Infrastructure.Services.Auth
{
    public interface IAuthCookieService
    {
        void Issue(string tokenPlain, DateTime expiresUtc);
        string? Read();
        void Revoke();
    }
}
