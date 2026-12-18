using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Auth.Login;

public sealed class LoginCommandHandler(IIdentityService identityService)
    : IRequestHandler<LoginCommand, AuthResponse?>
{
    public async Task<AuthResponse?> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await identityService.ValidateCredentialsAsync(request.Email, request.Password, cancellationToken);
        if (user is null)
        {
            return null;
        }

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
