namespace Shop.Api.Middleware;

/// <summary>
/// T601. The API answers JSON and never renders HTML, so its policy can be the strict one: nothing loads, no
/// frame may hold it, and no referrer leaves. The headers are set before the pipeline runs so they are on
/// error responses too — a 500 without them is the one an attacker would look for.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
        headers["Cross-Origin-Resource-Policy"] = "same-site";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

        // HSTS only where it means something: over plain http on a developer's machine it would pin a scheme
        // that cannot be served.
        if (!environment.IsDevelopment())
        {
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
        }

        // The API's answers carry prices and, behind a session, an account. A shared cache must not keep them.
        if (!headers.ContainsKey("Cache-Control"))
        {
            headers["Cache-Control"] = "no-store";
        }

        await next(context);
    }
}
