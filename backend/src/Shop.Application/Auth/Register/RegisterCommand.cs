using MediatR;
using Shop.Application.Auth.Login;

namespace Shop.Application.Auth.Register;

/// <summary>08's POST /auth/register: a customer account, created with an email and a password.</summary>
public sealed record RegisterCommand(string Name, string Email, string Password) : IRequest<AuthResponse?>;
