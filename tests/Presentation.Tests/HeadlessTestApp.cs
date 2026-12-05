// HeadlessTestApp.cs
//
// WHAT: tells Avalonia's test helper how to start our App without a screen.
// WHY: [AvaloniaFact] tests need a running Avalonia app; "headless" mode runs
// it entirely in memory, which works on build machines that have no display.
// Skia (the same drawing engine as the real app) is switched on, instead of
// the headless "draw nothing" engine, so the map tests can look at real
// pixels and time real drawing.

using Avalonia;
using Avalonia.Headless;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests;

[assembly: AvaloniaTestApplication(typeof(HeadlessTestApp))]

namespace Worldbuilder.Presentation.Tests;

/// <summary>Builds the app in headless (no screen) mode for tests.</summary>
public static class HeadlessTestApp
{
    /// <summary>Called by Avalonia.Headless.XUnit before the first test.</summary>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
