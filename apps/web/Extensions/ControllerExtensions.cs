using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Wowthing.Web.Misc;
using Wowthing.Web.Models;

namespace Wowthing.Web.Extensions;

public static class ControllerExtensions
{
    public static IActionResult SafeRedirect(this Controller controller, string url, string fallback = "/")
    {
        if (controller.Url.IsLocalUrl(url))
        {
            return controller.Redirect(url);
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
            string.IsNullOrEmpty(uri.UserInfo))
        {
            var options = controller.HttpContext.RequestServices
                .GetRequiredService<IOptions<WowthingWebOptions>>().Value;
            string configuredHost = (options.Hostname ?? string.Empty).Split(':')[0];

            // Host equality is a CodeQL sanitizer for unvalidated redirects.
            if (uri.Host == configuredHost)
            {
                return controller.Redirect(uri.AbsoluteUri);
            }

            if (uri.Host == "localhost")
            {
                return controller.Redirect(uri.AbsoluteUri);
            }

            if (TryGetAllowedSubdomainHost(uri.Host, configuredHost, out var allowedHost) &&
                uri.Host == allowedHost)
            {
                return controller.Redirect(uri.AbsoluteUri);
            }

            if (TryGetAllowedSubdomainHost(uri.Host, "localhost", out var allowedLocalHost) &&
                uri.Host == allowedLocalHost)
            {
                return controller.Redirect(uri.AbsoluteUri);
            }
        }

        return controller.Redirect(controller.Url.IsLocalUrl(fallback) ? fallback : "/");
    }

    public static bool IsAllowedBrowserOrigin(this Controller controller, string origin)
    {
        if (string.IsNullOrWhiteSpace(origin) ||
            !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        var options = controller.HttpContext.RequestServices
            .GetRequiredService<IOptions<WowthingWebOptions>>().Value;
        string configuredHost = (options.Hostname ?? string.Empty).Split(':')[0];

        if (uri.Host == configuredHost || uri.Host == "localhost")
        {
            return true;
        }

        return (TryGetAllowedSubdomainHost(uri.Host, configuredHost, out var allowedHost) &&
                uri.Host == allowedHost) ||
               (TryGetAllowedSubdomainHost(uri.Host, "localhost", out var allowedLocalHost) &&
                uri.Host == allowedLocalHost);
    }

    private static bool TryGetAllowedSubdomainHost(string host, string parentHost, out string allowedHost)
    {
        allowedHost = null;
        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(parentHost))
        {
            return false;
        }

        string suffix = "." + parentHost;
        if (!host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) || host.Length <= suffix.Length)
        {
            return false;
        }

        string subdomain = host[..^suffix.Length];
        if (subdomain.Contains('.') || !UsernameRouteConstraint.Regex.IsMatch(subdomain))
        {
            return false;
        }

        allowedHost = subdomain + suffix;
        return host.Equals(allowedHost, StringComparison.OrdinalIgnoreCase);
    }
}
