// HeadlessTestApp.cs
//
// WHAT: tells Avalonia's test helper how to start our App without a screen.
// WHY: [AvaloniaFact] tests need a running Avalonia app; "headless" mode runs
// it entirely in memory, which works on build machines that have no display.

using Avalonia;
using Avalonia.Headless;
using FantasyMap.Presentation.Interface;
using FantasyMap.Presentation.Tests;

[assembly: AvaloniaTestApplication(typeof(HeadlessTestApp))]

namespace FantasyMap.Presentation.Tests;

/// <summary>Builds the app in headless (no screen) mode for tests.</summary>
public static class HeadlessTestApp
{
    /// <summary>Called by Avalonia.Headless.XUnit before the first test.</summary>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}
