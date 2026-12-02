using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using ECommerce_API.Modules.Storefront.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ECommerce_API.Common.Extensions;

namespace ECommerce_Infrastructure.Identity;

[RegisterScoped]
public class IdentityService(
    UserManager<IdentityUser> _userManager,
    RoleManager<IdentityRole> _roleManager,
    StorefrontDbContext _context
    ) : IIdentityService
{
    public async Task<(IEnumerable<UserAdminDto> Items, int Total)> GetUsersAsync(
        int page,
        int size,
        string? search = null,
        string? email = null,
        string? fullName = null,
        string? phone = null,
        string? role = null,
        bool? isLocked = null,
        DateTime? createdFrom = null,
        DateTime? createdTo = null,
        string? sortBy = null,
        string? sortDir = null)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(size, 1, 100);

        var query = from u in _userManager.Users.AsNoTracking()
                    join p in _context.UserProfiles.AsNoTracking() on u.Id equals p.UserId into profiles
                    from p in profiles.DefaultIfEmpty()
                    select new { User = u, Profile = p };

        if (!string.IsNullOrWhiteSpace(email))
        {
            var e = email.Trim().ToLower();
            query = query.Where(x => x.User.Email != null && x.User.Email.ToLower().Contains(e));
        }

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            var fn = fullName.Trim().ToLower();
            query = query.Where(x => x.Profile != null && x.Profile.FullName != null && x.Profile.FullName.ToLower().Contains(fn));
        }

        if (!string.IsNullOrWhiteSpace(phone))
        {
            var pStr = phone.Trim();
            query = query.Where(x => (x.User.PhoneNumber != null && x.User.PhoneNumber.Contains(pStr)) ||
                                     (x.Profile != null && x.Profile.Phone != null && x.Profile.Phone.Contains(pStr)));
        }

        if (isLocked.HasValue)
        {
            if (isLocked.Value)
            {
                query = query.Where(x => x.User.LockoutEnd != null && x.User.LockoutEnd > DateTimeOffset.UtcNow);
            }
            else
            {
                query = query.Where(x => x.User.LockoutEnd == null || x.User.LockoutEnd <= DateTimeOffset.UtcNow);
            }
        }

        if (createdFrom.HasValue)
        {
            query = query.Where(x => x.Profile != null && x.Profile.CreatedAt >= createdFrom.Value);
        }
        if (createdTo.HasValue)
        {
            var toDate = createdTo.Value.TimeOfDay.TotalSeconds == 0
                ? createdTo.Value.Date.AddDays(1).AddTicks(-1)
                : createdTo.Value;
            query = query.Where(x => x.Profile != null && x.Profile.CreatedAt <= toDate);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(x =>
                (x.User.Email != null && x.User.Email.ToLower().Contains(s)) ||
                (x.User.UserName != null && x.User.UserName.ToLower().Contains(s)) ||
                (x.Profile != null && x.Profile.FullName != null && x.Profile.FullName.ToLower().Contains(s)) ||
                (x.Profile != null && x.Profile.Phone != null && x.Profile.Phone.Contains(s)) ||
                (x.User.PhoneNumber != null && x.User.PhoneNumber.Contains(s))
            );
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var roleUsers = await _userManager.GetUsersInRoleAsync(role.Trim());
            var roleUserIds = roleUsers.Select(u => u.Id).ToHashSet();
            query = query.Where(x => roleUserIds.Contains(x.User.Id));
        }

        var total = await query.CountAsync();

        var sortField = (sortBy ?? "created").ToLowerInvariant();
        var sortDirection = (sortDir ?? "desc").ToLowerInvariant();

        if (sortField.EndsWith("_asc")) { sortDirection = "asc"; sortField = sortField[..^4]; }
        else if (sortField.EndsWith("_desc")) { sortDirection = "desc"; sortField = sortField[..^5]; }

        bool isAsc = sortDirection == "asc";

        query = sortField switch
        {
            "name" or "fullname" => isAsc
                ? query.OrderBy(x => x.Profile != null ? x.Profile.FullName : "")
                : query.OrderByDescending(x => x.Profile != null ? x.Profile.FullName : ""),
            "email" => isAsc ? query.OrderBy(x => x.User.Email) : query.OrderByDescending(x => x.User.Email),
            "phone" => isAsc
                ? query.OrderBy(x => x.Profile != null ? x.Profile.Phone : x.User.PhoneNumber)
                : query.OrderByDescending(x => x.Profile != null ? x.Profile.Phone : x.User.PhoneNumber),
            "username" => isAsc ? query.OrderBy(x => x.User.UserName) : query.OrderByDescending(x => x.User.UserName),
            "id" or "userid" => isAsc ? query.OrderBy(x => x.User.Id) : query.OrderByDescending(x => x.User.Id),
            "created" or "createdat" or _ => isAsc
                ? query.OrderBy(x => x.Profile != null ? x.Profile.CreatedAt : DateTime.MinValue)
                : query.OrderByDescending(x => x.Profile != null ? x.Profile.CreatedAt : DateTime.MinValue),
        };

        var pageItems = await query
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync();

        if (pageItems.Count == 0) return (new List<UserAdminDto>(), total);

        var dtos = new List<UserAdminDto>();
        foreach (var item in pageItems)
        {
            var roles = await _userManager.GetRolesAsync(item.User);
            var userLocked = await _userManager.IsLockedOutAsync(item.User);

            dtos.Add(new UserAdminDto(
                Id: item.User.Id,
                Email: item.User.Email ?? "",
                FullName: item.Profile?.FullName,
                Phone: item.Profile?.Phone ?? item.User.PhoneNumber,
                IsLocked: userLocked,
                CreatedAt: item.Profile?.CreatedAt ?? DateTime.MinValue,
                Roles: roles
            ));
        }

        return (dtos, total);
    }

    public async Task<bool> AssignRoleAsync(string userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return false;

        // Bảo vệ tài khoản Admin gốc (Super Admin)
        if (user.Email == "admin@shop.local")
        {
            return false; // Hoặc throw exception tùy yêu cầu, ở đây trả về false để API báo lỗi
        }

        // A. Đảm bảo Role mới tồn tại trong hệ thống
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            await _roleManager.CreateAsync(new IdentityRole(roleName));
        }

        // B. Lấy danh sách roles hiện tại của user
        var currentRoles = await _userManager.GetRolesAsync(user);

        // C. Xóa TẤT CẢ role hiện tại (nếu có)
        // Lưu ý: Logic này làm cho user chỉ có tối đa 1 Role tại một thời điểm.
        // Nếu muốn Multi-role, hãy bỏ bước này đi.
        if (currentRoles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded) return false;
        }

        // D. Thêm role mới
        var addResult = await _userManager.AddToRoleAsync(user, roleName);
        if (!addResult.Succeeded) return false;

        // E. Cập nhật Security Stamp để claims được refresh/invalidate
        await _userManager.UpdateSecurityStampAsync(user);

        return true;
    }

    public async Task<(bool Succeeded, string? UserId, string? Token, string? Error)> RegisterUserAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);

        // CASE A: User đã tồn tại
        if (user != null)
        {
            if (user.EmailConfirmed)
            {
                return (false, null, null, "Email này đã được đăng ký. Vui lòng đăng nhập.");
            }
            // User tồn tại nhưng chưa active -> Gửi lại token cũ
        }
        else
        {
            // CASE B: Tạo mới IdentityUser (Chưa tạo Profile)
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = false // Quan trọng
                };

                // 1. Tạo Identity User
                // Lưu ý: Chưa set password ở đây vì user sẽ set khi confirm mail
                var result = await _userManager.CreateAsync(user);
                if (!result.Succeeded)
                {
                    return (false, null, null, string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                // 2. Gán Role mặc định "Customer"
                const string defaultRole = "Customer";
                if (!await _roleManager.RoleExistsAsync(defaultRole))
                {
                    await _roleManager.CreateAsync(new IdentityRole(defaultRole));
                }

                var roleResult = await _userManager.AddToRoleAsync(user, defaultRole);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return (false, null, null, "Lỗi khi gán quyền hạn mặc định.");
                }

                // --- ĐÃ XÓA ĐOẠN TẠO USER PROFILE TẠI ĐÂY ---
                // Chúng ta để dành việc này cho bước ConfirmEmail

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, null, null, "Lỗi hệ thống: " + ex.Message);
            }
        }

        // Tạo Token
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        return (true, user.Id, encodedToken, null);
    }
}
