using ECommerce_API.Common.Extensions;
using ECommerce_API.Modules.Identity.Contracts;
using ECommerce_Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Services;

[RegisterScoped]
public class IdentityModuleService(
    IApplicationDbContext db,
    UserManager<IdentityUser> userManager
) : IIdentityModule
{
    public async Task<UserAddressDto?> GetAddressByIdAsync(long addressId, string? userId = null, CancellationToken ct = default)
    {
        var query = db.UserAddresses.AsNoTracking().Where(a => a.AddressId == addressId && !a.IsDeleted);

        if (!string.IsNullOrEmpty(userId))
        {
            query = query.Where(a => a.UserId == userId);
        }

        var address = await query.FirstOrDefaultAsync(ct);
        if (address == null) return null;

        return new UserAddressDto(
            address.AddressId,
            address.UserId,
            address.RecipientName,
            address.Phone,
            address.Line1,
            address.Line2,
            address.City,
            address.State,
            address.PostalCode,
            address.Country,
            address.IsDefault
        );
    }

    public async Task<UserInfoDto?> GetUserByIdAsync(string userId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user == null) return null;

        var profile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);

        return new UserInfoDto(
            user.Id,
            user.Email ?? string.Empty,
            profile?.FullName,
            profile?.Phone ?? user.PhoneNumber
        );
    }

    public async Task<bool> UserExistsAsync(string userId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user != null;
    }
}
