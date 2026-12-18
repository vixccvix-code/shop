using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Content;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.ToTable("contact_messages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Name).HasMaxLength(150).IsRequired();
        builder.Property(message => message.Phone).HasMaxLength(20);
        builder.Property(message => message.Email).HasMaxLength(200);
        builder.Property(message => message.Message).IsRequired();
        builder.Property(message => message.IsRead).HasDefaultValue(false);
        builder.Property(message => message.CreatedAt).HasDefaultValueSql("now()");
    }
}
