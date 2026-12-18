using Shop.Domain.Common;

namespace Shop.Domain.Content;

/// <summary>07 line 277: the header and footer menus, edited as a whole tree from the admin.</summary>
public sealed class MenuItem : AuditableEntity
{
    /// <summary>header, footer_1, footer_2 — the three menus 07 names.</summary>
    public string MenuCode { get; set; } = "header";

    public Guid? ParentId { get; set; }

    public MenuItem? Parent { get; set; }

    public ICollection<MenuItem> Children { get; set; } = new List<MenuItem>();

    public string LabelAr { get; set; } = string.Empty;

    public string? LabelEn { get; set; }

    public LinkType LinkType { get; set; } = LinkType.Url;

    public string? LinkTarget { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
