namespace StripeMetadataManager.E2E;

internal static class E2ETestConfig
{
    private static readonly Lazy<bool> Initialized = new(LoadDotEnv);

    public static string? StripeTestKey
    {
        get
        {
            _ = Initialized.Value;
            return Environment.GetEnvironmentVariable("STRIPE_TEST_KEY");
        }
    }

    public static string? BaseUrl
    {
        get
        {
            _ = Initialized.Value;
            return Environment.GetEnvironmentVariable("BASE_URL")?.TrimEnd('/');
        }
    }

    public static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(StripeTestKey) && !string.IsNullOrWhiteSpace(BaseUrl);

    public static bool HasBaseUrl => !string.IsNullOrWhiteSpace(BaseUrl);

    private static bool LoadDotEnv()
    {
        var envPath = FindDotEnvPath();
        if (envPath is null || !File.Exists(envPath))
            return true;

        foreach (var line in File.ReadAllLines(envPath))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                continue;

            var separator = trimmed.IndexOf('=');
            if (separator <= 0)
                continue;

            var key = trimmed[..separator].Trim();
            var value = trimmed[(separator + 1)..].Trim().Trim('"');
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                Environment.SetEnvironmentVariable(key, value);
        }

        return true;
    }

    private static string? FindDotEnvPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, ".env");
            if (File.Exists(candidate))
                return candidate;

            if (Directory.GetFiles(directory.FullName, "*.slnx").Length > 0
                || Directory.GetFiles(directory.FullName, "*.sln").Length > 0)
            {
                return Path.Combine(directory.FullName, ".env");
            }

            directory = directory.Parent;
        }

        return null;
    }
}
