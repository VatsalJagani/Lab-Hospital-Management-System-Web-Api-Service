namespace Hms.Api.Security;

public static class SecurityHeaders
{
    /// <summary>The API only ever returns JSON, so nothing may be framed, scripted or cached.</summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var h = context.Response.Headers;
                h.XContentTypeOptions = "nosniff";
                h.XFrameOptions = "DENY";
                h.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
                h["Referrer-Policy"] = "no-referrer";
                h["Cross-Origin-Resource-Policy"] = "same-origin";
                h.CacheControl = "no-store";
                return Task.CompletedTask;
            });
            await next();
        });
}
