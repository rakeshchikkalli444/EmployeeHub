using EmployeeHub.Domain.Entities;
using FluentValidation;

namespace EmployeeHub.Application.Auth;

public record LoginRequest(string UserName, string Password);
public record RefreshRequest(string RefreshToken);
public record AuthResponse(string AccessToken, DateTime ExpiresOn, string RefreshToken, string UserName, string Role);

public interface ITokenService
{
    (string Token, DateTime ExpiresOn) CreateAccessToken(AppUser user);
    string CreateRefreshToken();
}

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct);
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(100);
    }
}
