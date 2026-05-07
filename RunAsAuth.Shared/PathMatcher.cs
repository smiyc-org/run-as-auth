namespace RunAsAuth.Shared;

public static class PathMatcher
{
    /// <summary>
    /// Returns true if <paramref name="actualPath"/> matches <paramref name="pattern"/>.
    /// Supports a single '*' wildcard that matches exactly one directory segment.
    /// Comparison is case-insensitive (Windows paths).
    /// </summary>
    public static bool Matches(string pattern, string actualPath)
    {
        if (string.IsNullOrEmpty(pattern) || string.IsNullOrEmpty(actualPath))
            return false;

        var patternSegments = Normalize(pattern).Split('\\');
        var actualSegments = Normalize(actualPath).Split('\\');

        if (patternSegments.Length != actualSegments.Length)
            return false;

        for (int i = 0; i < patternSegments.Length; i++)
        {
            if (patternSegments[i] == "*")
                continue;

            if (!string.Equals(patternSegments[i], actualSegments[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    private static string Normalize(string path)
    {
        // Resolve environment variables and normalise separators
        path = Environment.ExpandEnvironmentVariables(path);
        path = path.Replace('/', '\\').TrimEnd('\\');

        try
        {
            // GetFullPath resolves . and .. but cannot handle * in path
            if (!path.Contains('*'))
                path = Path.GetFullPath(path);
        }
        catch
        {
            // Leave as-is if GetFullPath fails (e.g. path contains wildcard)
        }

        return path;
    }
}
