namespace Shop.Application.Common.Interfaces;

/// <summary>
/// T407's missing half: the messages an account needs and cannot send itself. Like the new-order notifier,
/// this is an interface with a log-only default, so the API surface exists and works while the provider is
/// still a settings question. Nothing in the account code depends on an email being delivered.
/// </summary>
public interface IAccountNotifier
{
    Task SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken);
}
