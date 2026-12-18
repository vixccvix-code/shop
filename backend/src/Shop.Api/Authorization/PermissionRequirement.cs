using Microsoft.AspNetCore.Authorization;

namespace Shop.Api.Authorization;

/// <summary>
/// 01 §4 rule 3: every admin endpoint carries a permission policy. The permission strings are the
/// ones the API contract annotates, e.g. products.write.
/// </summary>
public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
