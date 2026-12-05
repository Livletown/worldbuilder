// MainWindowTests.cs
//
// WHAT: checks that the main window opens, has the right title and shows the version.
// WHY: this is step 0's whole visible result; if it breaks, nothing else can be tried.

using System.Diagnostics;
using Avalonia.Controls;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests;

/// <summary>Tests of the main window.</summary>
public sealed class MainWindowTests
{
    [AvaloniaFact]
    public void Main_window_opens_with_title_and_version()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            Assert.Equal("Untitled map - Worldbuilder", window.Title);
            TextBlock? versionText = window.FindControl<TextBlock>("VersionText");
            Assert.NotNull(versionText);
            Assert.StartsWith("Version ", versionText!.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Main_window_shows_the_demo_map()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            // The demo map is built in the background; let the window's
            // thread run until it is shown (at most 60 seconds).
            Stopwatch watch = Stopwatch.StartNew();
            while (!window.DemoMapShown.IsCompleted && watch.Elapsed.TotalSeconds < 60)
            {
                Dispatcher.UIThread.RunJobs();
            }

            Dispatcher.UIThread.RunJobs();
            MapView? mapView = window.FindControl<MapView>("MapArea");
            Assert.NotNull(mapView);
            Assert.NotNull(mapView!.Shapes);
            Assert.Equal(MainWindow.DemoColumns * MainWindow.DemoRows, mapView.Shapes!.Count);
            TextBlock? status = window.FindControl<TextBlock>("StatusText");
            Assert.StartsWith("Demo map: ", status!.Text);

            // The map really appears in the window (both drawing sheets work):
            // the middle of the map area shows a province, not the background.
            Dispatcher.UIThread.RunJobs();
            Avalonia.Media.Imaging.WriteableBitmap? frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            RenderingTests.MapImages.Save(frame!, "main-window.png");
            Avalonia.Point middle = mapView.TranslatePoint(new Avalonia.Point(mapView.Bounds.Width / 2, mapView.Bounds.Height / 2), window)!.Value;
            Avalonia.Media.Color seen = RenderingTests.MapImages.PixelAt(frame!, (int)middle.X, (int)middle.Y);
            Assert.False(RenderingTests.MapImages.Near(MapPainter.BackgroundColour, seen), $"saw {seen}");
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Version_has_no_build_suffix()
    {
        // "0.0.1+abc123" must be shown as "0.0.1". (While testing, the version
        // read is the test program's; every project shares the same number.)
        string version = MainWindow.DescribeVersion();
        Assert.DoesNotContain("+", version);
        Assert.NotEqual("", version);
    }
}
