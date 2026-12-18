namespace Shop.Infrastructure.Identity;

/// <summary>
/// A password reset token, stored the way refresh tokens are: a hash, an expiry and the moment it was used.
/// Identity's own token provider lives in the ASP.NET shared framework, which a class library does not
/// reference; keeping the token here makes the rule visible instead of implied — single use, short-lived,
/// and never stored in clear.
/// </summary>
public sealed class PasswordResetToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? UsedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
