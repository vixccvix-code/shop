namespace Shop.Application.Auth;

public sealed record AuthenticatedUser(
    Guid UserId,
    string Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);
