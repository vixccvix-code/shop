using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Staff;

public sealed record StaffUsersQuery : IRequest<IReadOnlyList<StaffUserRow>>;

public sealed record CreateStaffUserCommand(string Name, string Email, string Password, Guid RoleId) : IRequest<StaffUserRow?>;

public sealed record UpdateStaffUserCommand(Guid Id, string Name, Guid RoleId, bool IsActive) : IRequest<StaffUserRow?>;

public sealed record DeleteStaffUserCommand(Guid Id) : IRequest<bool>;

public sealed record RolesQuery : IRequest<IReadOnlyList<RoleRow>>;

public sealed record SetRolePermissionsCommand(Guid RoleId, IReadOnlyCollection<string> Permissions) : IRequest<RoleRow?>;

public sealed record PermissionsQuery : IRequest<IReadOnlyList<string>>;

public sealed class StaffUsersQueryHandler(IStaffUserStore users) : IRequestHandler<StaffUsersQuery, IReadOnlyList<StaffUserRow>>
{
    public Task<IReadOnlyList<StaffUserRow>> Handle(StaffUsersQuery request, CancellationToken cancellationToken) => users.UsersAsync(cancellationToken);
}

public sealed class CreateStaffUserCommandHandler(IStaffUserStore users)
    : IRequestHandler<CreateStaffUserCommand, StaffUserRow?>
{
    public Task<StaffUserRow?> Handle(CreateStaffUserCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return Task.FromResult<StaffUserRow?>(null);
        }

        return users.CreateAsync(request.Name?.Trim() ?? request.Email.Trim(), request.Email.Trim(), request.Password, request.RoleId, cancellationToken);
    }
}

public sealed class UpdateStaffUserCommandHandler(IStaffUserStore users)
    : IRequestHandler<UpdateStaffUserCommand, StaffUserRow?>
{
    public Task<StaffUserRow?> Handle(UpdateStaffUserCommand request, CancellationToken cancellationToken) =>
        users.UpdateAsync(request.Id, request.Name?.Trim() ?? string.Empty, request.RoleId, request.IsActive, cancellationToken);
}

public sealed class DeleteStaffUserCommandHandler(IStaffUserStore users)
    : IRequestHandler<DeleteStaffUserCommand, bool>
{
    public Task<bool> Handle(DeleteStaffUserCommand request, CancellationToken cancellationToken) => users.DeleteAsync(request.Id, cancellationToken);
}

public sealed class RolesQueryHandler(IStaffUserStore users) : IRequestHandler<RolesQuery, IReadOnlyList<RoleRow>>
{
    public Task<IReadOnlyList<RoleRow>> Handle(RolesQuery request, CancellationToken cancellationToken) => users.RolesAsync(cancellationToken);
}

public sealed class SetRolePermissionsCommandHandler(IStaffUserStore users)
    : IRequestHandler<SetRolePermissionsCommand, RoleRow?>
{
    public Task<RoleRow?> Handle(SetRolePermissionsCommand request, CancellationToken cancellationToken) =>
        users.SetPermissionsAsync(request.RoleId, request.Permissions, cancellationToken);
}

public sealed class PermissionsQueryHandler(IStaffUserStore users) : IRequestHandler<PermissionsQuery, IReadOnlyList<string>>
{
    public Task<IReadOnlyList<string>> Handle(PermissionsQuery request, CancellationToken cancellationToken) => users.AllPermissionsAsync(cancellationToken);
}
