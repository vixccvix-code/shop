using Shop.Application.Auth;

namespace Shop.Application.Common.Interfaces;

/// <summary>
/// The Application layer's view of authentication. Implemented in Infrastructure over ASP.NET Identity,
/// so handlers stay thin and know nothing about UserManager or JWTs.
/// </summary>
public interface IIdentityService
{
    Task<AuthenticatedUser?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>Creates a customer account, or null when the email is already taken.</summary>
    Task<AuthenticatedUser?> RegisterAsync(string name, string email, string password, CancellationToken cancellationToken);

    /// <summary>A reset token for the account with this email, or null when no such account exists.</summary>
    Task<string?> CreatePasswordResetTokenAsync(string email, CancellationToken cancellationToken);

    /// <summary>True when the token was valid and the password is now changed.</summary>
    Task<bool> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken);

    Task<AuthTokens> IssueTokensAsync(AuthenticatedUser user, CancellationToken cancellationToken);

    Task<AuthenticatedUser?> ValidateRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);

    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
}
