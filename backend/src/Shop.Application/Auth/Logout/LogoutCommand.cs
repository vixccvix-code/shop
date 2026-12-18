using MediatR;

namespace Shop.Application.Auth.Logout;

/// <summary>08-api-contract.md: POST /auth/logout. Revokes the refresh token.</summary>
public sealed record LogoutCommand(string? RefreshToken) : IRequest;
