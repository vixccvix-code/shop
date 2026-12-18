using Microsoft.EntityFrameworkCore;
using Shop.Application.Account;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Customers;
using Shop.Infrastructure.Identity;

namespace Shop.Infrastructure.Persistence;

public sealed class AccountRepository(ShopDbContext database) : IAccountRepository
{
    public async Task<AccountUser?> FindUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await database.Users.AsNoTracking().FirstOrDefaultAsync(entry => entry.Id == userId, cancellationToken);

        return user is null
            ? null
            : new AccountUser(user.Id, user.UserName ?? string.Empty, user.Email, user.PhoneNumber, user.EmailConfirmed, user.CreatedAt);
    }

    public async Task<bool> PhoneBelongsToAnotherAsync(Guid userId, string phone, CancellationToken cancellationToken) =>
        await database.Users.AnyAsync(
            user => user.Id != userId && user.PhoneNumber == phone,
            cancellationToken);

    public Task UpdateContactAsync(Guid userId, string? email, string? phone, CancellationToken cancellationToken) =>
        database.Users
            .Where(user => user.Id == userId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(user => user.Email, email)
                    .SetProperty(user => user.NormalizedEmail, email == null ? null : email.ToUpperInvariant())
                    .SetProperty(user => user.PhoneNumber, phone)
                    .SetProperty(user => user.UpdatedAt, DateTimeOffset.UtcNow),
                cancellationToken);

    public async Task<IReadOnlyList<CustomerAddress>> AddressesAsync(Guid userId, CancellationToken cancellationToken) =>
        await database.CustomerAddresses.AsNoTracking()
            .Where(address => address.UserId == userId)
            .OrderByDescending(address => address.IsDefault)
            .ThenBy(address => address.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<CustomerAddress?> FindAddressAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        database.CustomerAddresses.FirstOrDefaultAsync(address => address.UserId == userId && address.Id == id, cancellationToken);

    public async Task AddAddressAsync(CustomerAddress address, CancellationToken cancellationToken) =>
        await database.CustomerAddresses.AddAsync(address, cancellationToken);

    public async Task SaveAddressAsync(CustomerAddress address, CancellationToken cancellationToken)
    {
        address.UpdatedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAddressAsync(CustomerAddress address, CancellationToken cancellationToken)
    {
        database.CustomerAddresses.Remove(address);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Only one address can be the default: setting one clears the rest in the same save.</summary>
    public Task ClearDefaultAsync(Guid userId, Guid exceptId, CancellationToken cancellationToken) =>
        database.CustomerAddresses
            .Where(address => address.UserId == userId && address.Id != exceptId && address.IsDefault)
            .ExecuteUpdateAsync(setters => setters.SetProperty(address => address.IsDefault, false), cancellationToken);

    public async Task<IReadOnlyList<WishlistEntry>> WishlistAsync(Guid userId, CancellationToken cancellationToken) =>
        await database.Wishlist.AsNoTracking()
            .Where(entry => entry.UserId == userId)
            .OrderByDescending(entry => entry.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<bool> InWishlistAsync(Guid userId, Guid productId, CancellationToken cancellationToken) =>
        database.Wishlist.AnyAsync(entry => entry.UserId == userId && entry.ProductId == productId, cancellationToken);

    public async Task AddWishlistAsync(WishlistEntry entry, CancellationToken cancellationToken)
    {
        await database.Wishlist.AddAsync(entry, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public Task RemoveWishlistAsync(Guid userId, Guid productId, CancellationToken cancellationToken) =>
        database.Wishlist
            .Where(entry => entry.UserId == userId && entry.ProductId == productId)
            .ExecuteDeleteAsync(cancellationToken);
}
