namespace Wowthing.Web.Misc;

public static class LogSanitizer
{
    public static string Sanitize(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value ?? string.Empty;
        }

        return value
            .Replace("\r", string.Empty)
            .Replace("\n", string.Empty)
            .Replace("\u0085", string.Empty)
            .Replace("\u2028", string.Empty)
            .Replace("\u2029", string.Empty);
    }

    public static string Sanitize(object value)
    {
        return Sanitize(value?.ToString());
    }
}
