using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Shop.Infrastructure.Identity;

/// <summary>
/// The account is where a customer's phone lives. 07 also described a customer_profiles table with a unique
/// index on phone; it was never built and nothing read it, and a second table would have given the shop two
/// places the same phone could be. The rule the spec was protecting — one phone, one customer, so an order can
/// be found by a number — is enforced here instead. See docs/decisions/0001-phone-lives-on-the-account.md.
/// </summary>
public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        // Filtered: most accounts have no phone, and a unique index that counts every null would refuse the
        // second customer who has not given one yet.
        builder
            .HasIndex(user => user.PhoneNumber)
            .IsUnique()
            .HasFilter("phone_number IS NOT NULL")
            .HasDatabaseName("ux_users_phone");
    }
}
