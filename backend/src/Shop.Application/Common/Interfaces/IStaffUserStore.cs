namespace Shop.Application.Common.Interfaces;

/// <summary>T505: the staff accounts and the permissions their roles carry.</summary>
public interface IStaffUserStore
{
    Task<IReadOnlyList<StaffUserRow>> UsersAsync(CancellationToken cancellationToken);

    Task<StaffUserRow?> CreateAsync(string name, string email, string password, Guid roleId, CancellationToken cancellationToken);

    Task<StaffUserRow?> UpdateAsync(Guid id, string name, Guid roleId, bool isActive, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleRow>> RolesAsync(CancellationToken cancellationToken);

    Task<RoleRow?> SetPermissionsAsync(Guid roleId, IReadOnlyCollection<string> permissions, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> AllPermissionsAsync(CancellationToken cancellationToken);
}

public sealed record StaffUserRow(Guid Id, string Name, string Email, Guid RoleId, string Role, bool IsActive, DateTimeOffset CreatedAt);

public sealed record RoleRow(Guid Id, string Name, IReadOnlyList<string> Permissions);
