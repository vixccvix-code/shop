using Microsoft.AspNetCore.Identity;

namespace Shop.Infrastructure.Identity;

/// <summary>Identity user with explicit Guid keys (BR-7).</summary>
public sealed class AppUser : IdentityUser<Guid>
{
    // 01 §4 rule 6: entity tables carry created_at and updated_at.
    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
