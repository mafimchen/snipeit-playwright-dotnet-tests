using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework.Interfaces;
using SnipeIt.Automation.Tests.Configuration;

namespace SnipeIt.Automation.Tests.Tests;

public abstract class SnipeItTestBase : PageTest
{
    private bool _isTracing;

    protected TestSettings Settings => TestSettings.Current;

    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true,
            Locale = "en-US",
            TimezoneId = "Australia/Sydney",
            ViewportSize = new ViewportSize
            {
                Width = 1440,
                Height = 1000
            }
        };
    }

    [SetUp]
    public async Task ConfigureTestAsync()
    {
        _isTracing = false;

        Page.SetDefaultTimeout(TestSettings.DefaultTimeoutMs);
        Page.SetDefaultNavigationTimeout(TestSettings.NavigationTimeoutMs);

        await Context.Tracing.StartAsync(new()
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });
        _isTracing = true;
    }

    [TearDown]
    public async Task CaptureFailureArtifactsAsync()
    {
        var failed = TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed;

        if (!failed)
        {
            await StopTracingAsync();
            return;
        }

        var artifactDirectory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "playwright-artifacts");
        Directory.CreateDirectory(artifactDirectory);

        var testName = SanitizedTestName();
        var screenshotPath = Path.Combine(artifactDirectory, $"{testName}.png");
        var tracePath = Path.Combine(artifactDirectory, $"{testName}.trace.zip");

        try
        {
            await Page.ScreenshotAsync(new()
            {
                FullPage = true,
                Path = screenshotPath
            });
        }
        catch (Exception exception)
        {
            TestContext.WriteLine($"Failed to capture Playwright screenshot: {exception.Message}");
        }
        finally
        {
            await StopTracingAsync(tracePath);
        }
    }

    private async Task StopTracingAsync(string? tracePath = null)
    {
        if (!_isTracing)
        {
            return;
        }

        _isTracing = false;

        try
        {
            if (tracePath is null)
            {
                await Context.Tracing.StopAsync();
                return;
            }

            await Context.Tracing.StopAsync(new() { Path = tracePath });
        }
        catch (Exception exception)
        {
            TestContext.WriteLine($"Failed to stop Playwright tracing: {exception.Message}");
        }
    }

    private static string SanitizedTestName()
    {
        return string.Concat(
            TestContext.CurrentContext.Test.Name.Select(character =>
                Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
    }
}
