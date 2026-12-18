using MediatR;

namespace Shop.Application.Auth.Password;

/// <summary>
/// 08's /auth/forgot-password. It answers the same way whether or not the account exists: a different answer
/// for an unknown email is a way to ask the shop which of its customers have accounts.
/// </summary>
public sealed record ForgotPasswordCommand(string Email) : IRequest<bool>;

public sealed record ResetPasswordCommand(string Email, string Token, string NewPassword) : IRequest<bool>;
