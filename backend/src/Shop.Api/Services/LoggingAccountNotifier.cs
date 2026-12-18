using Shop.Application.Common.Interfaces;

namespace Shop.Api.Services;

/// <summary>
/// The default account notifier: it records that a reset was requested and does nothing else. The token is
/// deliberately not logged — it is a credential, and a log file is not the place for one.
/// </summary>
public sealed class LoggingAccountNotifier(ILogger<LoggingAccountNotifier> logger) : IAccountNotifier
{
    public Task SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken)
    {
        logger.LogInformation("A password reset was requested for {Email}. A provider would send the link here.", Mask(email));

        return Task.CompletedTask;
    }

    private static string Mask(string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);

        return at <= 1 ? "***" : $"{email[0]}***{email[at..]}";
    }
}
