using Shop.Domain.Common;

namespace Shop.Domain.Customers;

/// <summary>07's customer_addresses: a saved delivery address belonging to an account.</summary>
public sealed class CustomerAddress : AuditableEntity
{
    public Guid UserId { get; set; }

    public string? Label { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string? Area { get; set; }

    public string AddressLine { get; set; } = string.Empty;

    public bool IsDefault { get; set; }
}

/// <summary>07's wishlists: one row per product an account saved, keyed by the pair.</summary>
public sealed class WishlistEntry
{
    public Guid UserId { get; set; }

    public Guid ProductId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
