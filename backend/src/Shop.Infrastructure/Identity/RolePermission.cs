namespace Shop.Infrastructure.Identity;

/// <summary>
/// One permission granted to a role (specs/07-data-model.sql: role_permissions).
/// Permission strings are the ones the API contract names, e.g. products.write.
/// </summary>
public sealed class RolePermission
{
    public Guid RoleId { get; set; }

    public string Permission { get; set; } = string.Empty;
}
