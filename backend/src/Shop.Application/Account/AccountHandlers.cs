using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;
using Shop.Domain.Customers;

namespace Shop.Application.Account;

/// <summary>Every handler here works from the signed-in account's own id, never from a body or a query.</summary>
public sealed class ProfileQueryHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<ProfileQuery, ProfileView?>
{
    public async Task<ProfileView?> Handle(ProfileQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return null;
        }

        var user = await accounts.FindUserAsync(userId, cancellationToken);

        return user is null ? null : new ProfileView(user.Id, user.UserName, user.Email, user.Phone, user.EmailConfirmed, user.CreatedAt);
    }
}

public sealed record ProfileQuery : IRequest<ProfileView?>;

public sealed class UpdateProfileCommandHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<UpdateProfileCommand, ProfileUpdateResult>
{
    public async Task<ProfileUpdateResult> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProfileUpdateResult.Failed("profile.unauthenticated");
        }

        var user = await accounts.FindUserAsync(userId, cancellationToken);

        if (user is null)
        {
            return ProfileUpdateResult.Failed("profile.not_found");
        }

        var email = request.Email?.Trim() ?? user.Email;
        var phone = request.Phone?.Trim() ?? user.Phone;

        // One phone, one customer: an order is found by a number, so two accounts sharing one would make that
        // lookup answer with somebody else's order.
        if (!string.IsNullOrWhiteSpace(phone) && phone != user.Phone && await accounts.PhoneBelongsToAnotherAsync(userId, phone, cancellationToken))
        {
            return ProfileUpdateResult.Failed("profile.phone_taken");
        }

        await accounts.UpdateContactAsync(userId, email, phone, cancellationToken);

        return ProfileUpdateResult.Ok(new ProfileView(user.Id, user.UserName, email, phone, user.EmailConfirmed, user.CreatedAt));
    }
}

public sealed class MyAddressesQueryHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<MyAddressesQuery, IReadOnlyList<AddressView>>
{
    public async Task<IReadOnlyList<AddressView>> Handle(MyAddressesQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return [];
        }

        return (await accounts.AddressesAsync(userId, cancellationToken)).Select(ToView).ToList();
    }

    internal static AddressView ToView(CustomerAddress address) =>
        new(address.Id, address.Label, address.FullName, address.Phone, address.City, address.Area, address.AddressLine, address.IsDefault);
}

public sealed class CreateAddressCommandHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<CreateAddressCommand, AddressView?>
{
    public async Task<AddressView?> Handle(CreateAddressCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId || !Valid(request.Address))
        {
            return null;
        }

        var address = new CustomerAddress
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Label = request.Address.Label?.Trim(),
            FullName = request.Address.FullName.Trim(),
            Phone = request.Address.Phone.Trim(),
            City = request.Address.City.Trim(),
            Area = request.Address.Area?.Trim(),
            AddressLine = request.Address.AddressLine.Trim(),
            IsDefault = request.Address.IsDefault,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await accounts.AddAddressAsync(address, cancellationToken);
        await accounts.SaveAddressAsync(address, cancellationToken);

        if (address.IsDefault)
        {
            await accounts.ClearDefaultAsync(userId, address.Id, cancellationToken);
        }

        return MyAddressesQueryHandler.ToView(address);
    }

    internal static bool Valid(AddressInput input) =>
        !string.IsNullOrWhiteSpace(input.FullName) && !string.IsNullOrWhiteSpace(input.Phone)
        && !string.IsNullOrWhiteSpace(input.City) && !string.IsNullOrWhiteSpace(input.AddressLine);
}

public sealed class UpdateAddressCommandHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<UpdateAddressCommand, AddressView?>
{
    public async Task<AddressView?> Handle(UpdateAddressCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId || !CreateAddressCommandHandler.Valid(request.Address))
        {
            return null;
        }

        var address = await accounts.FindAddressAsync(userId, request.Id, cancellationToken);

        if (address is null)
        {
            return null;
        }

        address.Label = request.Address.Label?.Trim();
        address.FullName = request.Address.FullName.Trim();
        address.Phone = request.Address.Phone.Trim();
        address.City = request.Address.City.Trim();
        address.Area = request.Address.Area?.Trim();
        address.AddressLine = request.Address.AddressLine.Trim();
        address.IsDefault = request.Address.IsDefault;

        await accounts.SaveAddressAsync(address, cancellationToken);

        if (address.IsDefault)
        {
            await accounts.ClearDefaultAsync(userId, address.Id, cancellationToken);
        }

        return MyAddressesQueryHandler.ToView(address);
    }
}

public sealed class DeleteAddressCommandHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<DeleteAddressCommand, bool>
{
    public async Task<bool> Handle(DeleteAddressCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return false;
        }

        var address = await accounts.FindAddressAsync(userId, request.Id, cancellationToken);

        if (address is null)
        {
            return false;
        }

        await accounts.RemoveAddressAsync(address, cancellationToken);

        return true;
    }
}

public sealed class MyWishlistQueryHandler(IAccountRepository accounts, IProductRepository products, ICurrentUser currentUser)
    : IRequestHandler<MyWishlistQuery, IReadOnlyList<WishlistItemView>>
{
    public async Task<IReadOnlyList<WishlistItemView>> Handle(MyWishlistQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return [];
        }

        var entries = await accounts.WishlistAsync(userId, cancellationToken);
        var items = new List<WishlistItemView>();

        foreach (var entry in entries)
        {
            var product = await products.FindAsync(entry.ProductId, cancellationToken);

            // A product that has been deleted since it was saved simply drops out of the list.
            if (product is null || product.IsDeleted)
            {
                continue;
            }

            items.Add(new WishlistItemView(
                product.Id,
                product.Slug,
                product.NameAr,
                product.Images.OrderByDescending(image => image.IsMain).Select(image => image.ThumbUrl ?? image.Url).FirstOrDefault(),
                product.Price,
                product.SalePrice,
                product.StockQty > 0 && product.Status == ProductStatus.Published));
        }

        return items;
    }
}

public sealed class AddWishlistCommandHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<AddWishlistCommand, bool>
{
    public async Task<bool> Handle(AddWishlistCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return false;
        }

        // Saving the same product twice is not an error; it stays saved once.
        if (await accounts.InWishlistAsync(userId, request.ProductId, cancellationToken))
        {
            return true;
        }

        await accounts.AddWishlistAsync(new WishlistEntry { UserId = userId, ProductId = request.ProductId, CreatedAt = DateTimeOffset.UtcNow }, cancellationToken);

        return true;
    }
}

public sealed class RemoveWishlistCommandHandler(IAccountRepository accounts, ICurrentUser currentUser)
    : IRequestHandler<RemoveWishlistCommand, bool>
{
    public async Task<bool> Handle(RemoveWishlistCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return false;
        }

        await accounts.RemoveWishlistAsync(userId, request.ProductId, cancellationToken);

        return true;
    }
}

public sealed class MyOrdersQueryHandler(IOrderRepository orders, ICurrentUser currentUser)
    : IRequestHandler<MyOrdersQuery, IReadOnlyList<MyOrderView>>
{
    public async Task<IReadOnlyList<MyOrderView>> Handle(MyOrdersQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return [];
        }

        return (await orders.ByUserAsync(userId, cancellationToken))
            .Select(order => new MyOrderView(order.OrderNumber, Orders.TrackOrderQueryHandler.Wire(order.Status), order.Total, order.Currency, order.CreatedAt, order.Items.Count))
            .ToList();
    }
}

public sealed class MyOrderQueryHandler(IOrderRepository orders, ICurrentUser currentUser)
    : IRequestHandler<MyOrderQuery, Orders.TrackedOrder?>
{
    public async Task<Orders.TrackedOrder?> Handle(MyOrderQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return null;
        }

        var order = await orders.FindByNumberAsync(request.OrderNumber, cancellationToken);

        // The order must belong to the signed-in account: a number alone is not access.
        if (order is null || order.UserId != userId)
        {
            return null;
        }

        return new Orders.TrackedOrder(
            order.OrderNumber,
            Orders.TrackOrderQueryHandler.Wire(order.Status),
            order.Total,
            order.Currency,
            order.CreatedAt,
            order.City,
            order.Area,
            order.Items.Select(item => new Orders.TrackedOrderItem(item.NameAr, item.Quantity, item.LineTotal)).ToList(),
            order.History.OrderBy(entry => entry.CreatedAt).Select(entry => Orders.TrackOrderQueryHandler.Wire(entry.ToStatus)).ToList());
    }
}
