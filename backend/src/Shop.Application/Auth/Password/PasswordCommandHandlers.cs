using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Auth.Password;

public sealed class ForgotPasswordCommandHandler(IIdentityService identity, IAccountNotifier notifier)
    : IRequestHandler<ForgotPasswordCommand, bool>
{
    public async Task<bool> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return true;
        }

        var token = await identity.CreatePasswordResetTokenAsync(request.Email.Trim(), cancellationToken);

        // No account, no message — and the caller is told the same thing either way.
        if (token is not null)
        {
            await notifier.SendPasswordResetAsync(request.Email.Trim(), token, cancellationToken);
        }

        return true;
    }
}

public sealed class ResetPasswordCommandHandler(IIdentityService identity)
    : IRequestHandler<ResetPasswordCommand, bool>
{
    public async Task<bool> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Token) || request.NewPassword.Length < 8)
        {
            return false;
        }

        return await identity.ResetPasswordAsync(request.Email.Trim(), request.Token, request.NewPassword, cancellationToken);
    }
}
