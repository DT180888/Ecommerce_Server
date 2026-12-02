using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ECommerce_Application.Common.Interfaces
{
    public record UserAdminDto(
        string Id,              // Identity UserId
        string Email,
        string? FullName,       // Từ UserProfile
        string? Phone,          // Từ UserProfile (hoặc Identity)
        bool IsLocked,          // Trạng thái khóa (LockoutEnd)
        DateTime CreatedAt,     // Ngày tạo
        IList<string> Roles     // Danh sách quyền
    );

    public interface IIdentityService
    {
        // Hàm lấy danh sách user phân trang cho Admin hỗ trợ In-Header Filters
        Task<(IEnumerable<UserAdminDto> Items, int Total)> GetUsersAsync(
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
            string? sortDir = null
        );
        Task<bool> AssignRoleAsync(string userId, string roleName);
        Task<(bool Succeeded, string? UserId, string? Token, string? Error)> RegisterUserAsync(string email);

        // Các hàm khác sau này (Create, Delete, Lock...)
    }
}
