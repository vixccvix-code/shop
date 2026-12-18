using Shop.Application.Account;
using Shop.Domain.Customers;

namespace Shop.Application.Common.Interfaces;

public interface IAccountRepository
{
    Task<AccountUser?> FindUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Writes the contact details on the account row itself. The user was read with no tracking, so there is
    /// no entity to save and this is a targeted update rather than a SaveChanges that would do nothing.
    /// </summary>
    Task UpdateContactAsync(Guid userId, string? email, string? phone, CancellationToken cancellationToken);

    /// <summary>True when another account already holds this phone number.</summary>
    Task<bool> PhoneBelongsToAnotherAsync(Guid userId, string phone, CancellationToken cancellationToken);

    Task<IReadOnlyList<CustomerAddress>> AddressesAsync(Guid userId, CancellationToken cancellationToken);

    Task<CustomerAddress?> FindAddressAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    Task AddAddressAsync(CustomerAddress address, CancellationToken cancellationToken);

    Task SaveAddressAsync(CustomerAddress address, CancellationToken cancellationToken);

    Task RemoveAddressAsync(CustomerAddress address, CancellationToken cancellationToken);

    /// <summary>Clears the default flag on the account's other addresses, so only one can be the default.</summary>
    Task ClearDefaultAsync(Guid userId, Guid exceptId, CancellationToken cancellationToken);

    Task<IReadOnlyList<WishlistEntry>> WishlistAsync(Guid userId, CancellationToken cancellationToken);

    Task<bool> InWishlistAsync(Guid userId, Guid productId, CancellationToken cancellationToken);

    Task AddWishlistAsync(WishlistEntry entry, CancellationToken cancellationToken);

    Task RemoveWishlistAsync(Guid userId, Guid productId, CancellationToken cancellationToken);
}
