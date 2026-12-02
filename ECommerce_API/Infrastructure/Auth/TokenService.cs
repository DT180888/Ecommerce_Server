using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ECommerce_API.Common.Extensions;

namespace ECommerce_API.Infrastructure.Auth;

[RegisterScoped]
public sealed class TokenService : ITokenService
{
    private readonly JwtOptions _opt;
    public TokenService(IOptions<JwtOptions> opt) => _opt = opt.Value;

    public string CreateAccessToken(string userId, string? email, IEnumerable<string> roles, IEnumerable<Claim>? extra = null)
    {
        // 1. Các Claims cơ bản về định danh
        var claims = new List<Claim>
        {
            // Sub (Subject) là chuẩn JWT cho User ID
            new(JwtRegisteredClaimNames.Sub, userId),
            
            // Jti (JWT ID) để định danh duy nhất cho token này (chống replay attack)
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            
            // Email
            new(JwtRegisteredClaimNames.Email, email ?? string.Empty),
            
            // NameIdentifier thường dùng để map với User.Identity.Name trong Controller
            new(ClaimTypes.NameIdentifier, userId)
        };

        // 2. Thêm Roles (FIXED: Chỉ add role từ danh sách roles, không add userId vào đây)
        // Lưu ý: ClaimTypes.Role sẽ tạo ra key là URL dài trong JWT
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        // 3. Thêm các claims phụ (Avatar, TenantId, v.v. nếu có)
        if (extra is not null) claims.AddRange(extra);

        // 4. Ký Token
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key));
        // Lưu ý: _opt.Key phải dài ít nhất 32 ký tự (256 bits) cho thuật toán HmacSha256
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(_opt.ExpireMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Phần Refresh Token này bạn làm rất tốt (Secure by design: trả về plain, lưu hash)
    public (string tokenPlain, string tokenHash, DateTime expires) CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var plain = Convert.ToBase64String(bytes);
        return (plain, ComputeHash(plain), DateTime.UtcNow.AddDays(_opt.RefreshExpireDays));
    }

    public string ComputeHash(string input)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
