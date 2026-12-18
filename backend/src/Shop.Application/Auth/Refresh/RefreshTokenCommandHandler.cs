using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Auth.Refresh;

public sealed class RefreshTokenCommandHandler(IIdentityService identityService)
    : IRequestHandler<RefreshTokenCommand, AuthResponse?>
{
    public async Task<AuthResponse?> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var user = await identityService.ValidateRefreshTokenAsync(request.RefreshToken, cancellationToken);
        if (user is null)
        {
            return null;
        }

        // Rotation: the presented token is revoked and a fresh pair is issued (06 §4).
        await identityService.RevokeRefreshTokenAsync(request.RefreshToken, cancellationToken);

        var tokens = await identityService.IssueTokensAsync(user, cancellationToken);

        return new AuthResponse(
            tokens.AccessToken,
            tokens.AccessTokenExpiresAt,
            user.UserId,
            user.Email,
            user.Roles,
            user.Permissions,
            tokens.RefreshToken,
            tokens.RefreshTokenExpiresAt);
    }
}
