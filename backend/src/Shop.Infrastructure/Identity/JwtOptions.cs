namespace Shop.Infrastructure.Identity;

/// <summary>01 §2: JWT access token 15 minutes, refresh token in an httpOnly cookie.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "shop-api";

    public string Audience { get; set; } = "shop-clients";

    /// <summary>Never committed: comes from configuration/env (JWT_SIGNING_KEY).</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 30;
}
