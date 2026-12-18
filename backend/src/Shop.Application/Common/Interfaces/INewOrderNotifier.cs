namespace Shop.Application.Common.Interfaces;

/// <summary>What a notification about a new order carries.</summary>
public sealed record NewOrderNotice(
    string OrderNumber,
    string CustomerName,
    string CustomerPhone,
    string City,
    decimal Total,
    string Currency,
    int ItemCount);

/// <summary>
/// T408: the new-order notification sits behind this so the order path depends on an interface rather than
/// on a mail or WhatsApp provider. The default implementation writes to the log; a real provider is a
/// second implementation and a configuration line, and nothing in the order code changes.
/// </summary>
public interface INewOrderNotifier
{
    Task NotifyAsync(NewOrderNotice notice, CancellationToken cancellationToken);
}
