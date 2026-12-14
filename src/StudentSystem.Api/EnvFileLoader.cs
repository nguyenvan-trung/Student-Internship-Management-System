namespace StudentSystem.Api;

/// <summary>
/// Loads key=value pairs from a local .env file into process environment variables
/// before ASP.NET Core builds IConfiguration (without overriding existing OS variables).
/// </summary>
public static class EnvFileLoader
{
    public static void LoadFromRepoRootOrCurrentDir()
    {
        if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Testing", StringComparison.OrdinalIgnoreCase))
            return;

        var path = FindEnvFile(Directory.GetCurrentDirectory())
                   ?? FindEnvFile(AppContext.BaseDirectory);

        if (path is null || !File.Exists(path))
            return;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var sepIndex = line.IndexOf('=');
            if (sepIndex <= 0)
                continue;

            var key = line[..sepIndex].Trim();
            var value = line[(sepIndex + 1)..].Trim();

            if ((value.StartsWith('"') && value.EndsWith('"') && value.Length >= 2) ||
                (value.StartsWith('\'') && value.EndsWith('\'') && value.Length >= 2))
            {
                value = value[1..^1];
            }

            // Do not overwrite environment variables already provided by OS / Docker / Cloud
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    private static string? FindEnvFile(string startDir)
    {
        var dir = new DirectoryInfo(startDir);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate))
                return candidate;

            dir = dir.Parent;
        }

        return null;
    }
}
