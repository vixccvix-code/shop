using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Auth.Register;

public sealed class RegisterCommandHandler(IIdentityService identityService)
    : IRequestHandler<RegisterCommand, AuthResponse?>
{
    public async Task<AuthResponse?> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return null;
        }

        var user = await identityService.RegisterAsync(request.Name?.Trim() ?? request.Email, request.Email.Trim(), request.Password, cancellationToken);

        if (user is null)
        {
            return null;
        }

        // Registering signs the customer in: the same tokens a login would have issued.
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
