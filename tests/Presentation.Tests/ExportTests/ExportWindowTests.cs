// ExportWindowTests.cs
//
// WHAT: checks the window side of the export (step 11): the Export window
// gives back the choices its boxes show, the SVG settings are greyed out
// for PNG, and the main window hands the exporter the map mode and date
// it shows, then reports success or the problem in its message line.
// WHY: the pictures themselves are tested in SvgExportTests and
// PngExportTests; here the question is "does the button export what is on
// screen?". A pretend exporter records the request instead of writing.

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

/// <summary>Tests of ExportDialog and MainWindow.ExportToFileAsync.</summary>
public sealed class ExportWindowTests
{
    [AvaloniaFact]
    public void The_export_window_gives_back_its_choices()
    {
        ExportChoices start = new ExportChoices(true, 2500, true, false, true, false, true, false, true);
        ExportDialog dialog = new ExportDialog(start, "Map mode: Culture.");
        Assert.Equal(start with { Width = ExportChoices.Default.Width }, dialog.ReadChoices());  // an SVG has the usual width, its box is hidden
        dialog.ShowChoices(start with { Svg = false });
        Assert.Equal(start with { Svg = false }, dialog.ReadChoices());
        dialog.ShowChoices(ExportChoices.Default);
        Assert.Equal(ExportChoices.Default, dialog.ReadChoices());
        ExportChoices old = ExportChoices.Default with { CartographerStyle = true, Title = "Armorica", SeaDecorations = false };
        dialog.ShowChoices(old);
        Assert.Equal(old, dialog.ReadChoices());

        // A picture of the window, to look at (artifacts/visual-tests/export-window.png).
        dialog.ShowChoices(start);
        dialog.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Avalonia.Media.Imaging.WriteableBitmap? frame = Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(dialog);
            Assert.NotNull(frame);
            RenderingTests.MapImages.Save(frame!, "export-window.png");
        }
        finally
        {
            dialog.Close();
        }
    }

    [AvaloniaFact]
    public async Task The_window_exports_the_shown_mode_and_date()
    {
        PretendExporter exporter = new PretendExporter();
        MainWindow window = new MainWindow(null, null, exporter);
        window.Show();
        try
        {
            WaitForMap(window);
            Assert.True(window.FindControl<MenuItem>("ExportButton")!.IsEnabled);
            ExportTestMap test = new ExportTestMap();
            window.Session!.Editor.Execute(new Worldbuilder.Model.MapDocument.CreateAttributeCommand(test.Culture));
            window.Session.Editor.Execute(new Worldbuilder.Model.MapDocument.AddDateCommand(new Worldbuilder.Model.Time.HistoryDate("dt-1", "Year 1", 1)));
            window.ShowMapMode(test.Culture.Id);
            window.Session.Editor.ShowDate("dt-1");
            Dispatcher.UIThread.RunJobs();

            Assert.True(await window.ExportToFileAsync(ExportChoices.Default, "/somewhere/picture.png"));
            Assert.False(exporter.Request!.Choices.CartographerStyle);  // as on screen, unless asked otherwise
            Assert.Equal("/somewhere/picture.png", exporter.Path);
            Assert.Equal(test.Culture.Id, exporter.Request!.AttributeId);
            Assert.Equal("dt-1", exporter.Request.DateId);
            Assert.Same(window.Session.Editor.Map, exporter.Request.Map);
            Assert.Equal("Exported picture.png.", window.FindControl<TextBlock>("MessageText")!.Text);

            exporter.Problem = "The disk is full.";
            Assert.False(await window.ExportToFileAsync(ExportChoices.Default, "/somewhere/picture.png"));
            Assert.Contains("The disk is full.", window.FindControl<TextBlock>("MessageText")!.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Without_an_exporter_the_button_is_off()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            WaitForMap(window);
            Assert.False(window.FindControl<MenuItem>("ExportButton")!.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    private static void WaitForMap(MainWindow window)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!window.DemoMapShown.IsCompleted && watch.Elapsed.TotalSeconds < 60)
        {
            Dispatcher.UIThread.RunJobs();
        }

        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(window.Session);
    }

    private sealed class PretendExporter : IMapExport
    {
        public MapExportRequest? Request { get; private set; }

        public string? Path { get; private set; }

        public string? Problem { get; set; }

        public Task ExportAsync(MapExportRequest request, string path)
        {
            if (Problem != null)
            {
                throw new InvalidOperationException(Problem);
            }

            Request = request;
            Path = path;
            return Task.CompletedTask;
        }
    }
}
