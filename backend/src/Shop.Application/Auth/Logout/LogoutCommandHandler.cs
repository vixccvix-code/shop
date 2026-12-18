using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Auth.Logout;

public sealed class LogoutCommandHandler(IIdentityService identityService)
    : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return;
        }

        await identityService.RevokeRefreshTokenAsync(request.RefreshToken, cancellationToken);
    }
}
