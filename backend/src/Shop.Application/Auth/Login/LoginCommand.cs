using MediatR;

namespace Shop.Application.Auth.Login;

/// <summary>08-api-contract.md: POST /auth/login. Returns null when the credentials are wrong.</summary>
public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResponse?>;
