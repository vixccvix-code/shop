using MediatR;

namespace Shop.Application.Account;

/** What the account handlers need from a user row, without the Application layer knowing Identity. */
public sealed record AccountUser(Guid Id, string UserName, string? Email, string? Phone, bool EmailConfirmed, DateTimeOffset CreatedAt);

public sealed record ProfileView(Guid Id, string UserName, string? Email, string? Phone, bool EmailConfirmed, DateTimeOffset CreatedAt);

public sealed record UpdateProfileCommand(string? Email, string? Phone) : IRequest<ProfileUpdateResult>;

/// <summary>
/// The profile save can refuse for a reason the caller has to tell the customer about, so the handler answers
/// with a reason rather than a bare null.
/// </summary>
public sealed record ProfileUpdateResult(ProfileView? Profile, string? ErrorCode)
{
    public static ProfileUpdateResult Ok(ProfileView profile) => new(profile, null);

    public static ProfileUpdateResult Failed(string code) => new(null, code);
}

public sealed record AddressView(Guid Id, string? Label, string FullName, string Phone, string City, string? Area, string AddressLine, bool IsDefault);

public sealed record AddressInput(string? Label, string FullName, string Phone, string City, string? Area, string AddressLine, bool IsDefault);

public sealed record MyAddressesQuery : IRequest<IReadOnlyList<AddressView>>;

public sealed record CreateAddressCommand(AddressInput Address) : IRequest<AddressView?>;

public sealed record UpdateAddressCommand(Guid Id, AddressInput Address) : IRequest<AddressView?>;

public sealed record DeleteAddressCommand(Guid Id) : IRequest<bool>;

public sealed record WishlistItemView(Guid ProductId, string Slug, string NameAr, string? ImageUrl, decimal Price, decimal SalePrice, bool InStock);

public sealed record MyWishlistQuery : IRequest<IReadOnlyList<WishlistItemView>>;

public sealed record AddWishlistCommand(Guid ProductId) : IRequest<bool>;

public sealed record RemoveWishlistCommand(Guid ProductId) : IRequest<bool>;

public sealed record MyOrdersQuery : IRequest<IReadOnlyList<MyOrderView>>;

public sealed record MyOrderView(string OrderNumber, string Status, decimal Total, string Currency, DateTimeOffset CreatedAt, int ItemCount);

public sealed record MyOrderQuery(string OrderNumber) : IRequest<Shop.Application.Orders.TrackedOrder?>;
