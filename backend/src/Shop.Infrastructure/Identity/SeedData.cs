namespace Shop.Infrastructure.Identity;

/// <summary>
/// Fixed identities for the roles and permissions the kit names, so migrations can seed them
/// deterministically (HasData needs constant values).
/// </summary>
public static class SeedData
{
    public static readonly Guid AdminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid StaffRoleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid CustomerRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly DateTimeOffset SeededAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string Customer = "Customer";

    /// <summary>
    /// Every permission the API contract annotates in specs/08-api-contract.md, plus the ones
    /// 02 §US-A9 names. Nothing invented: these strings come from the spec text.
    /// </summary>
    public static readonly string[] AdminPermissions =
    [
        "products.read",
        "products.write",
        "categories.write",
        "inventory.write",
        "banners.write",
        "homepage.write",
        "orders.read",
        "orders.manage",
        "settings.write",
        // 02 §1: the Admin row is the only one that names users, so this is the only role that gets it.
        "users.write"
    ];

    /// <summary>02 §1: Staff manage orders and products within their permissions.</summary>
    public static readonly string[] StaffPermissions =
    [
        "products.read",
        "products.write",
        "categories.write",
        "inventory.write",
        "orders.read",
        "orders.manage"
    ];

    public static AppRole[] Roles =>
    [
        new() { Id = AdminRoleId, Name = Admin, NormalizedName = Admin.ToUpperInvariant(), ConcurrencyStamp = "seed-admin-role", CreatedAt = SeededAt, UpdatedAt = SeededAt },
        new() { Id = StaffRoleId, Name = Staff, NormalizedName = Staff.ToUpperInvariant(), ConcurrencyStamp = "seed-staff-role", CreatedAt = SeededAt, UpdatedAt = SeededAt },
        new() { Id = CustomerRoleId, Name = Customer, NormalizedName = Customer.ToUpperInvariant(), ConcurrencyStamp = "seed-customer-role", CreatedAt = SeededAt, UpdatedAt = SeededAt }
    ];

    public static RolePermission[] RolePermissions =>
    [
        .. AdminPermissions.Select(p => new RolePermission { RoleId = AdminRoleId, Permission = p }),
        .. StaffPermissions.Select(p => new RolePermission { RoleId = StaffRoleId, Permission = p })
    ];
}
