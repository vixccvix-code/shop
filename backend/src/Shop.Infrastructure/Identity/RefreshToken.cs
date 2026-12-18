namespace Shop.Infrastructure.Identity;

/// <summary>
/// specs/07-data-model.sql: refresh_tokens (append-only record of issued refresh tokens,
/// revoked_at replaces updated_at because a token is never edited, only revoked).
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    /// <summary>SHA-256 of the token: the raw value is never stored.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
