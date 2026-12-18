using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.System;

namespace Shop.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Id).UseIdentityAlwaysColumn();
        builder.Property(log => log.Action).HasMaxLength(60).IsRequired();
        builder.Property(log => log.Entity).HasMaxLength(60).IsRequired();
        builder.Property(log => log.EntityId).HasMaxLength(60);
        builder.Property(log => log.Changes).HasColumnType("jsonb");
        builder.Property(log => log.Ip).HasMaxLength(60);
        builder.Property(log => log.CreatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(log => new { log.Entity, log.EntityId }).HasDatabaseName("ix_audit_entity");
    }
}
