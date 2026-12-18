namespace Shop.Domain;

/// <summary>
/// BR-1: the store trades in Egyptian pounds only. The currency is fixed in code,
/// recorded on each order at creation time (orders.currency) so old orders keep their meaning.
/// </summary>
public static class Currency
{
    public const string Egp = "EGP";

    /// <summary>Display symbol used by the UI formatter (see specs/03-design-system.md rule 9).</summary>
    public const string EgpSymbol = "ج.م";
}
