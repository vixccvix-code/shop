namespace Shop.Domain.Inventory;

/// <summary>
/// Append-only stock ledger (01 §4 rule 6: created_at only, no updated_at).
/// </summary>
public sealed class StockMovement
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public int Delta { get; set; }

    public int QtyAfter { get; set; }

    public StockReason Reason { get; set; }

    public Guid? RefOrderId { get; set; }

    public string? Note { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
