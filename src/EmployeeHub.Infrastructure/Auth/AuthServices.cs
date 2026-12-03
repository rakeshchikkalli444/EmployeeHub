using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EmployeeHub.Application.Auth;
using EmployeeHub.Application.Common;
using EmployeeHub.Domain.Entities;
using EmployeeHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeHub.Infrastructure.Auth;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "EmployeeHub";
    public string Audience { get; set; } = "EmployeeHub.Client";
    /// <summary>Signing key. Must come from an environment variable / secret store in production.</summary>
    public string Key { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 7;
}

public class TokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _o = options.Value;

    public (string Token, DateTime ExpiresOn) CreateAccessToken(AppUser user)
    {
        var expires = DateTime.UtcNow.AddMinutes(_o.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_o.Issuer, _o.Audience, claims, expires: expires, signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}

public class AuthService(AppDbContext db, ITokenService tokens, IPasswordHasher<AppUser> hasher, IOptions<JwtOptions> options) : IAuthService
{
    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserName == request.UserName.Trim().ToLower(), ct);
        // Same message for "no user" and "wrong password", so attackers can't enumerate usernames.
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            throw new UnauthorizedException("Invalid username or password.");
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.RefreshToken == refreshToken, ct);
        if (user is null || user.RefreshTokenExpiresOn < DateTime.UtcNow)
            throw new UnauthorizedException("Refresh token is invalid or expired.");
        return await IssueAsync(user, ct);   // rotation: the old refresh token stops working
    }

    private async Task<AuthResponse> IssueAsync(AppUser user, CancellationToken ct)
    {
        var (access, expires) = tokens.CreateAccessToken(user);
        user.RefreshToken = tokens.CreateRefreshToken();
        user.RefreshTokenExpiresOn = DateTime.UtcNow.AddDays(options.Value.RefreshTokenDays);
        await db.SaveChangesAsync(ct);
        return new AuthResponse(access, expires, user.RefreshToken, user.UserName, user.Role);
    }
}
