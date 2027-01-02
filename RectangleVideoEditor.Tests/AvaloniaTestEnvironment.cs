using Avalonia;
using Avalonia.Headless;

namespace RectangleVideoEditor.Tests;

public sealed class AvaloniaTestEnvironment
{
    private static readonly object Sync = new();
    private static bool _initialized;

    public AvaloniaTestEnvironment()
    {
        lock (Sync)
        {
            if (_initialized)
                return;

            AppBuilder.Configure<TestApplication>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                .SetupWithoutStarting();

            _initialized = true;
        }
    }

    private sealed class TestApplication : Application
    {
    }
}