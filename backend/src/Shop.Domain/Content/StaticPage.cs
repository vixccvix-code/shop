namespace Shop.Domain.Content;

/// <summary>
/// 07 line 289. The entity arrived with T206 because the product page's shipping and returns tab reads
/// these two pages (04 §2.6, 08 line 20); the admin screen that edits them is T504 and stays there.
/// </summary>
public sealed class StaticPage
{
    public Guid Id { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string TitleAr { get; set; } = string.Empty;

    public string? TitleEn { get; set; }

    public string? ContentAr { get; set; }

    public string? ContentEn { get; set; }

    public bool IsPublished { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
