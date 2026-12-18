namespace Shop.Domain.Inventory;

public enum StockReason
{
    Order,
    OrderCancel,
    Manual,
    Import,
    Correction,
    Return
}
