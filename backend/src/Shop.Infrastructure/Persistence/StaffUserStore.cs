using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Shop.Infrastructure.Persistence;

public sealed class StaffUserStore(ShopDbContext database, IPasswordHasher<AppUser> hasher) : IStaffUserStore
{
    public async Task<IReadOnlyList<StaffUserRow>> UsersAsync(CancellationToken cancellationToken) =>
        // An inner join on purpose: this is the staff screen, so an account with no role at all (a customer
        // who registered, a seed account) is not staff and does not belong in the list.
        await (
            from user in database.Users.AsNoTracking()
            join userRole in database.UserRoles on user.Id equals userRole.UserId
            join role in database.Roles on userRole.RoleId equals role.Id
            where role.NormalizedName != SeedData.Customer.ToUpperInvariant()
            orderby user.CreatedAt descending
            select new StaffUserRow(
                user.Id,
                user.UserName ?? string.Empty,
                user.Email ?? string.Empty,
                userRole.RoleId,
                role.Name!,
                user.LockoutEnd == null || user.LockoutEnd < DateTimeOffset.UtcNow,
                user.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<StaffUserRow?> CreateAsync(string name, string email, string password, Guid roleId, CancellationToken cancellationToken)
    {
        var normalized = email.ToUpperInvariant();

        if (await database.Users.AnyAsync(user => user.NormalizedEmail == normalized, cancellationToken))
        {
            return null;
        }

        var role = await database.Roles.FirstOrDefaultAsync(entry => entry.Id == roleId, cancellationToken);

        if (role is null)
        {
            return null;
        }

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = normalized,
            Email = email,
            NormalizedEmail = normalized,
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        user.PasswordHash = hasher.HashPassword(user, password);

        await database.Users.AddAsync(user, cancellationToken);
        await database.UserRoles.AddAsync(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId }, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);

        return new StaffUserRow(user.Id, user.UserName ?? email, email, roleId, role.Name!, true, user.CreatedAt);
    }

    public async Task<StaffUserRow?> UpdateAsync(Guid id, string name, Guid roleId, bool isActive, CancellationToken cancellationToken)
    {
        var user = await database.Users.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var role = await database.Roles.FirstOrDefaultAsync(entry => entry.Id == roleId, cancellationToken);

        if (role is null)
        {
            return null;
        }

        user.UpdatedAt = DateTimeOffset.UtcNow;
        // A deactivated account is locked until the end of time rather than deleted: the orders it handled
        // still point at it.
        user.LockoutEnd = isActive ? null : DateTimeOffset.MaxValue;
        user.LockoutEnabled = !isActive;

        var current = await database.UserRoles.Where(entry => entry.UserId == id).ToListAsync(cancellationToken);
        database.UserRoles.RemoveRange(current);
        await database.UserRoles.AddAsync(new IdentityUserRole<Guid> { UserId = id, RoleId = roleId }, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);

        return new StaffUserRow(user.Id, user.UserName ?? string.Empty, user.Email ?? string.Empty, roleId, role.Name!, isActive, user.CreatedAt);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await database.Users.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

        if (user is null)
        {
            return false;
        }

        var roles = await database.UserRoles.Where(entry => entry.UserId == id).ToListAsync(cancellationToken);
        database.UserRoles.RemoveRange(roles);
        database.Users.Remove(user);
        await database.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<RoleRow>> RolesAsync(CancellationToken cancellationToken)
    {
        var roles = await database.Roles.AsNoTracking().OrderBy(role => role.Name).ToListAsync(cancellationToken);
        var permissions = await database.RolePermissions.AsNoTracking().ToListAsync(cancellationToken);

        return roles
            .Select(role => new RoleRow(
                role.Id,
                role.Name ?? string.Empty,
                permissions.Where(entry => entry.RoleId == role.Id).Select(entry => entry.Permission).OrderBy(name => name).ToList()))
            .ToList();
    }

    public async Task<RoleRow?> SetPermissionsAsync(Guid roleId, IReadOnlyCollection<string> permissions, CancellationToken cancellationToken)
    {
        var role = await database.Roles.FirstOrDefaultAsync(entry => entry.Id == roleId, cancellationToken);

        if (role is null)
        {
            return null;
        }

        var known = await AllPermissionsAsync(cancellationToken);
        var wanted = permissions.Where(known.Contains).Distinct().ToList();

        var existing = await database.RolePermissions.Where(entry => entry.RoleId == roleId).ToListAsync(cancellationToken);
        database.RolePermissions.RemoveRange(existing.Where(entry => !wanted.Contains(entry.Permission)));
        await database.RolePermissions.AddRangeAsync(
            wanted
                .Where(permission => existing.All(entry => entry.Permission != permission))
                .Select(permission => new RolePermission { RoleId = roleId, Permission = permission }),
            cancellationToken);

        await database.SaveChangesAsync(cancellationToken);

        return new RoleRow(role.Id, role.Name ?? string.Empty, wanted.OrderBy(name => name).ToList());
    }

    public Task<IReadOnlyList<string>> AllPermissionsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>(SeedData.AdminPermissions.Concat(SeedData.StaffPermissions).Distinct().OrderBy(name => name).ToList());
}
