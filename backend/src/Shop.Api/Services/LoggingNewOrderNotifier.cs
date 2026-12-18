using Shop.Application.Common.Interfaces;

namespace Shop.Api.Services;

/// <summary>
/// T408's default notifier: it records the order in the log and does nothing else. That is the honest
/// behaviour of an optional integration that has not been configured — no provider, no message sent, and
/// nothing for the order path to depend on.
/// </summary>
public sealed class LoggingNewOrderNotifier(ILogger<LoggingNewOrderNotifier> logger) : INewOrderNotifier
{
    public Task NotifyAsync(NewOrderNotice notice, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "New order {OrderNumber} for {Total} {Currency} from {City} with {ItemCount} item(s). A provider would notify here.",
            notice.OrderNumber,
            notice.Total,
            notice.Currency,
            notice.City,
            notice.ItemCount);

        return Task.CompletedTask;
    }
}
