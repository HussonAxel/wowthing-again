using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;

namespace Wowthing.Web.Misc;

// Addon sync posts to /api/upload with a per-user API key in the JSON body.
// Cookie identity is ignored, so ValidateAntiForgeryToken still guards every
// other POST while this path stays usable by non-browser clients.
internal sealed class ApiUploadAntiforgery : IAntiforgery
{
    private readonly IAntiforgery _inner;

    public ApiUploadAntiforgery(IAntiforgery inner)
    {
        _inner = inner;
    }

    public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
    {
        return _inner.GetAndStoreTokens(httpContext);
    }

    public AntiforgeryTokenSet GetTokens(HttpContext httpContext)
    {
        return _inner.GetTokens(httpContext);
    }

    public Task<bool> IsRequestValidAsync(HttpContext httpContext)
    {
        if (IsApiKeyUpload(httpContext))
        {
            return Task.FromResult(true);
        }

        return _inner.IsRequestValidAsync(httpContext);
    }

    public void SetCookieTokenAndHeader(HttpContext httpContext)
    {
        _inner.SetCookieTokenAndHeader(httpContext);
    }

    public Task ValidateRequestAsync(HttpContext httpContext)
    {
        if (IsApiKeyUpload(httpContext))
        {
            return Task.CompletedTask;
        }

        return _inner.ValidateRequestAsync(httpContext);
    }

    private static bool IsApiKeyUpload(HttpContext httpContext)
    {
        return HttpMethods.IsPost(httpContext.Request.Method) &&
               httpContext.Request.Path.Equals("/api/upload", StringComparison.OrdinalIgnoreCase);
    }
}
