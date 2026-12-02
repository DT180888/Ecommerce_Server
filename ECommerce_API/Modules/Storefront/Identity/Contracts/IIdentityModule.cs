using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Contracts;

public sealed record UserAddressDto(
    long AddressId,
    string UserId,
    string RecipientName,
    string? Phone,
    string Line1,
    string? Line2,
    string City,
    string? State,
    string? PostalCode,
    string Country,
    bool IsDefault
);

public sealed record UserInfoDto(
    string UserId,
    string Email,
    string? FullName,
    string? Phone
);

public interface IIdentityModule
{
    Task<UserAddressDto?> GetAddressByIdAsync(long addressId, string? userId = null, CancellationToken ct = default);
    Task<UserInfoDto?> GetUserByIdAsync(string userId, CancellationToken ct = default);
    Task<bool> UserExistsAsync(string userId, CancellationToken ct = default);
}
