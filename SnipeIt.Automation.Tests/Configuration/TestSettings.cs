namespace SnipeIt.Automation.Tests.Configuration;

public sealed class TestSettings
{
    public const int DefaultTimeoutMs = 30_000;
    public const int NavigationTimeoutMs = 60_000;

    private TestSettings(string baseUrl, string username, string password)
    {
        BaseUrl = baseUrl.TrimEnd('/');
        Username = username;
        Password = password;
    }

    public string BaseUrl { get; }

    public string Username { get; }

    public string Password { get; }

    public static TestSettings Current { get; } = Create();

    private static TestSettings Create()
    {
        var demoEnv = DemoEnvFile.Load();

        return new TestSettings(
            ReadSetting("SNIPEIT_BASE_URL", demoEnv),
            ReadSetting("SNIPEIT_USERNAME", demoEnv),
            ReadSetting("SNIPEIT_PASSWORD", demoEnv));
    }

    private static string ReadSetting(string key, IReadOnlyDictionary<string, string> demoEnv)
    {
        var value = Environment.GetEnvironmentVariable(key);

        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        if (demoEnv.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        throw new InvalidOperationException(
            $"Missing required setting '{key}'. Add it to demo.env or set it as an environment variable.");
    }
}
