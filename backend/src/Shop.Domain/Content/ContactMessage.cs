namespace Shop.Domain.Content;

/// <summary>07 line 301: a message from the shop's contact form. Read once, then marked read.</summary>
public sealed class ContactMessage
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
