// SplashWindowTests.cs
//
// WHAT: the splash window shown at start (0.35.0): it shows the icon, the
// name, the motto and the version (picture for people:
// artifacts/visual-tests/splash-screen-0.35.0.png); the start-up order
// shows the main window only after the waiting time, then closes the
// splash; a key press skips the wait; the main window is built only once;
// closing the splash early brings the main window instead of quitting; an
// error while building the main window closes the splash and is shown.
// The tests wait a fraction of a second, not the app's 3 seconds.

using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SplashWindowTests
{
    [AvaloniaFact]
    public void The_splash_shows_the_icon_the_name_and_the_version()
    {
        SplashWindow splash = new SplashWindow();
        splash.Card.Transitions = null;   // no fade-in: the picture is taken at once
        splash.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.True(splash.ShowsIcon, "the icon picture is built into the app");
            Assert.Equal(WindowDecorations.None, splash.WindowDecorations);

            string[] texts = splash.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text ?? "").ToArray();
            Assert.Contains("Worldbuilder", texts);
            Assert.Contains(SplashWindow.Motto, texts);
            Assert.Contains(SplashWindow.VersionLine(), texts);
            Assert.StartsWith("Version ", SplashWindow.VersionLine());

            using Bitmap picture = splash.CaptureRenderedFrame()!;
            MapImages.Save(picture, "splash-screen-0.35.0.png");

            // The icon's red banner is drawn in the upper middle of the card.
            // Red pixels are counted over the icon's area rather than one
            // pixel read, because fonts differ slightly between computers
            // and can move the icon up or down by a few pixels.
            int redPixels = 0;
            for (int y = 20; y < 260; y += 4)
            {
                for (int x = 180; x < 380; x += 4)
                {
                    Color colour = MapImages.PixelAt(picture, x, y);
                    if (colour.R > 140 && colour.G < 80 && colour.B < 80)
                    {
                        redPixels++;
                    }
                }
            }

            Assert.True(redPixels > 100, $"the red banner of the icon is drawn (red points found: {redPixels})");
        }
        finally
        {
            splash.Close();
        }
    }

    [AvaloniaFact]
    public void The_main_window_comes_after_the_waiting_time_and_the_splash_closes()
    {
        SplashWindow splash = new SplashWindow();
        int built = 0;
        Window? reported = null;
        StartupSplash startup = new StartupSplash(
            splash,
            () =>
            {
                built++;
                return new Window { Title = "Main" };
            },
            window => reported = window,
            TimeSpan.FromSeconds(2));
        startup.Start();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.True(splash.IsVisible);
            Assert.False(startup.IsFinished, "the splash stays during the waiting time");
            Assert.Null(reported);

            WaitUntil(() => startup.IsFinished);
            Assert.Equal(1, built);
            Assert.NotNull(reported);
            Assert.Same(startup.MainWindow, reported);
            Assert.True(reported!.IsVisible, "the main window is shown");
            Assert.False(splash.IsVisible, "the splash is closed");
        }
        finally
        {
            startup.MainWindow?.Close();
            splash.Close();
        }
    }

    [AvaloniaFact]
    public void A_key_press_skips_the_wait()
    {
        SplashWindow splash = new SplashWindow();
        int built = 0;
        StartupSplash startup = new StartupSplash(
            splash,
            () =>
            {
                built++;
                return new Window { Title = "Main" };
            },
            window => { },
            TimeSpan.FromMinutes(10));
        startup.Start();
        try
        {
            Dispatcher.UIThread.RunJobs();
            splash.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Assert.True(startup.IsFinished, "a key opens the main window at once");
            Assert.True(startup.MainWindow!.IsVisible);
            Assert.False(splash.IsVisible);
            Assert.Equal(1, built);
        }
        finally
        {
            startup.MainWindow?.Close();
            splash.Close();
        }
    }

    [AvaloniaFact]
    public void Closing_the_splash_early_opens_the_main_window_instead_of_quitting()
    {
        SplashWindow splash = new SplashWindow();
        StartupSplash startup = new StartupSplash(splash, () => new Window { Title = "Main" }, window => { }, TimeSpan.FromMinutes(10));
        startup.Start();
        try
        {
            Dispatcher.UIThread.RunJobs();
            splash.Close();   // as "Close window" in the Windows taskbar would
            Dispatcher.UIThread.RunJobs();
            Assert.True(startup.IsFinished);
            Assert.True(startup.MainWindow!.IsVisible, "the main window is shown, so the app does not quit");
            Assert.False(splash.IsVisible);
        }
        finally
        {
            startup.MainWindow?.Close();
            splash.Close();
        }
    }

    [AvaloniaFact]
    public void An_error_building_the_main_window_closes_the_splash()
    {
        SplashWindow splash = new SplashWindow();
        StartupSplash startup = new StartupSplash(
            splash,
            () => throw new InvalidOperationException("broken"),
            window => { },
            TimeSpan.FromMinutes(10));
        startup.Start();
        Dispatcher.UIThread.RunJobs();

        // The key press skips the wait; the error is thrown again on the
        // window's thread (while the test lets it run its jobs), so it is seen.
        InvalidOperationException thrown = Assert.Throws<InvalidOperationException>(
            () => splash.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None));
        Assert.Equal("broken", thrown.InnerException!.Message);
        Assert.False(startup.IsFinished);
        Assert.False(splash.IsVisible, "no window without a title bar is left stuck on screen");
    }

    // Lets Avalonia run its timers until the condition is true (at most 15 s).
    private static void WaitUntil(Func<bool> condition)
    {
        Stopwatch clock = Stopwatch.StartNew();
        while (!condition() && clock.Elapsed < TimeSpan.FromSeconds(15))
        {
            Thread.Sleep(20);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.True(condition(), "timed out");
    }
}
