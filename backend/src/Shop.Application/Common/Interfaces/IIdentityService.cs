using Shop.Application.Auth;

namespace Shop.Application.Common.Interfaces;

/// <summary>
/// The Application layer's view of authentication. Implemented in Infrastructure over ASP.NET Identity,
/// so handlers stay thin and know nothing about UserManager or JWTs.
/// </summary>
public interface IIdentityService
{
    Task<AuthenticatedUser?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    Task<AuthTokens> IssueTokensAsync(AuthenticatedUser user, CancellationToken cancellationToken);

    Task<AuthenticatedUser?> ValidateRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);

    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
}
