using Avalonia;
using Avalonia.Headless;
using OrchestraSeating.Desktop;
using OrchestraSeating.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApp))]

namespace OrchestraSeating.Tests;

/// <summary>The real app, without a screen, for tests marked [AvaloniaFact].</summary>
public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

/// <summary>Tests that switch the app language, which is shared by the whole app, run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LanguageCollection
{
    public const string Name = "Language";
}
