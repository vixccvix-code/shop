using MediatR;

namespace Shop.Application.Auth.Refresh;

/// <summary>08-api-contract.md: POST /auth/refresh. Null when the refresh token is unknown or expired.</summary>
public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<AuthResponse?>;
