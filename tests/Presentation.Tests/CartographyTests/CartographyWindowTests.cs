// CartographyWindowTests.cs
//
// WHAT: the Cartography tool in the real main window: drawing with the
// mouse, the panel, decorating, selecting, erasing, undo, Shift+C, view
// mode, and the exported pictures.
// WHY: the project owner's demands: another layer, which does not disturb
// the map and costs nothing when switched off.

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.Tests.CartographyTests;

public sealed class CartographyWindowTests
{
    private static readonly Position[] Square =
    {
        new Position(400, 300), new Position(1200, 300), new Position(1200, 700), new Position(400, 700), new Position(400, 300),
    };

    [AvaloniaFact]
    public void The_layer_is_off_and_never_worked_out_until_the_tool_is_picked()
    {
        MainWindow window = OpenWindow();
        MapView view = window.FindControl<MapView>("MapArea")!;
        object coastsOfDemoMap = view.CartographyPainter.Sheet.Coastlines;  // the demo map shows the layer
        view.FitWholeMap();
        window.CaptureRenderedFrame()?.Dispose();
        Assert.False(view.ShowsCartography);
        Assert.Same(coastsOfDemoMap, view.CartographyPainter.Sheet.Coastlines);  // not worked out again

        window.PickTool(ToolChoice.Cartography);
        window.CaptureRenderedFrame()?.Dispose();
        Assert.True(view.ShowsCartography);
        Assert.Single(view.CartographyPainter.Sheet.Coastlines);
        Assert.True(window.FindControl<CartographyPanel>("CartographySidePanel")!.IsVisible);

        // Shift+C switches it off: the tool, which would draw on nothing, is put down.
        window.KeyPress(Key.C, RawInputModifiers.Shift, PhysicalKey.C, "C");
        Dispatcher.UIThread.RunJobs();
        Assert.False(view.ShowsCartography);
        Assert.NotEqual(ToolChoice.Cartography, window.Session!.CurrentTool);
        window.Close();
    }

    [AvaloniaFact]
    public void Stamp_brush_fill_line_and_text_draw_with_the_mouse_and_undo()
    {
        MainWindow window = OpenWindow();
        CartographyPanel panel = StartDrawing(window);
        EditingSession session = window.Session!;

        Drag(window, (800, 500));
        Assert.Equal("old-mountain", Assert.IsType<DrawnSymbol>(Assert.Single(session.Editor.Cartography.Drawings)).Kind);

        panel.Pick(CartographyAction.Brush);
        Drag(window, (450, 350), (600, 350), (700, 380), (1190, 320), (1400, 320));
        int brushed = session.Editor.Cartography.Drawings.Count - 1;
        Assert.True(brushed > 5, brushed + " symbols");
        Assert.All(session.Editor.Cartography.Drawings, drawing => Assert.True(((DrawnSymbol)drawing).Place.X <= 1201));  // land stays on land
        session.Undo();
        Assert.Single(session.Editor.Cartography.Drawings);  // one stroke, one step

        panel.Pick(CartographyAction.Fill);
        Drag(window, (500, 400));
        Assert.True(session.Editor.Cartography.Drawings.Count > 50);
        session.Undo();

        panel.Pick(CartographyAction.Line);
        Drag(window, (450, 600), (600, 620), (900, 600));
        Assert.Contains(session.Editor.Cartography.Drawings, drawing => drawing is DrawnLine { Kind: "road" });

        panel.Pick(CartographyAction.Text);
        panel.WordsBox.Text = "Valmeria";
        Drag(window, (800, 450));
        Assert.Contains(session.Editor.Cartography.Drawings, drawing => drawing is DrawnText { Text: "Valmeria" });
        Assert.Equal(1, session.Editor.Map.ProvinceCount);  // the map itself never changed
        window.Close();
    }

    [AvaloniaFact]
    public void Drawings_are_selected_moved_and_erased_with_the_mouse()
    {
        MainWindow window = OpenWindow();
        CartographyPanel panel = StartDrawing(window);
        EditingSession session = window.Session!;
        session.Editor.Execute(new ChangeDrawingsCommand("Draw", new Drawing[]
        {
            new DrawnSymbol("tower", "tower", new Position(600, 500), 40, 0, false, ExtraFields.None),
            new DrawnText("name", "BENT NAME", LetterStyle.Roman, new Position(900, 500), 30, 0, 0.6, 0.3, ExtraFields.None),
        }));

        panel.Pick(CartographyAction.Select);
        Drag(window, (600, 485), (650, 520), (700, 545));
        Position moved = Assert.IsType<DrawnSymbol>(session.Editor.Cartography.Find("tower")).Place;
        Assert.Equal(700, moved.X, 0);
        Assert.Equal(560, moved.Y, 0);

        // A bent text is hit on its letters, not in the hollow under them.
        Drag(window, (900, 500));
        Assert.Equal("name", Assert.Single(session.Cartographer.Selected()).Id);
        Drag(window, (900, 545));
        Assert.Empty(session.Cartographer.Selected());

        panel.Pick(CartographyAction.Erase);
        Drag(window, (700, 550));
        Assert.Null(session.Editor.Cartography.Find("tower"));
        Assert.NotNull(session.Editor.Cartography.Find("name"));
        window.Close();
    }

    [AvaloniaFact]
    public void Decorating_is_one_undo_step_and_the_picture_shows_paper_and_ink()
    {
        MainWindow window = OpenWindow();
        StartDrawing(window);
        EditingSession session = window.Session!;
        session.Cartographer.DecorateLand();
        int land = session.Editor.Cartography.Drawings.Count;
        Assert.True(land > 10);
        session.Undo();
        Assert.Empty(session.Editor.Cartography.Drawings);
        session.Redo();
        Assert.Equal(land, session.Editor.Cartography.Drawings.Count);

        // The sheet: a corner of the map view is paper, not the plain background.
        using (Bitmap picture = window.CaptureRenderedFrame()!)
        {
            Point corner = window.FindControl<MapView>("MapArea")!.TranslatePoint(new Point(20, 20), window)!.Value;
            Color seen = MapImages.PixelAt(picture, (int)corner.X, (int)corner.Y);
            Assert.True(seen.R > seen.B + 25, "not parchment: " + seen);
        }

        window.Close();
    }

    [AvaloniaFact]
    public void In_view_mode_a_reader_may_hide_the_layer_but_the_map_keeps_it()
    {
        MainWindow window = OpenWindow();
        StartDrawing(window);
        EditingSession session = window.Session!;
        session.Editor.SetViewMode(true);
        Dispatcher.UIThread.RunJobs();
        session.ShowCartography(false);
        Assert.False(session.ShowsCartography);
        Assert.True(session.Editor.Cartography.Look.Shown);
        session.ShowCartography(true);
        Assert.True(session.ShowsCartography);
        window.Close();
    }

    [AvaloniaFact]
    public void Exported_pictures_show_the_layer_only_when_it_is_on()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, 1));
        editor.Execute(new AddCityCommand(new City("ct-1", "Ostreval & Co", new Position(700, 500))));
        editor.Execute(new ChangeDrawingsCommand("Draw", new Drawing[]
        {
            new DrawnSymbol("s1", "castle", new Position(600, 500), 40, 3, false, ExtraFields.None),
            new DrawnSymbol("s2", "castle", new Position(800, 500), 40, 3, true, ExtraFields.None),
            new DrawnText("t", "Sea <of> Mist", LetterStyle.Gothic, new Position(800, 250), 30, 10, -0.3, 0.1, ExtraFields.None),
        }));
        ExportSettings settings = ExportSettings.Default with { Width = 900, ShowLegend = false };
        string off = SvgMapWriter.Write(SceneOf(editor), settings, null);
        Assert.DoesNotContain("wb-paper", off);

        editor.SetCartographyLook(editor.Cartography.Look with { Shown = true, Coast = CoastChoice.Ripples, Frame = FrameChoice.Ornate });
        string on = SvgMapWriter.Write(SceneOf(editor), settings, null);
        new XmlDocument().LoadXml(on);  // well-formed
        Assert.Equal(2, on.Split("<g id=\"wb-castle-3-").Length);  // written once...
        Assert.Equal(3, on.Split("xlink:href=\"#wb-castle-3-").Length);  // ...used twice
        Assert.Contains("Sea &lt;of&gt; Mist", on);
        Assert.Contains("@font-face", on);
        Assert.InRange(Encoding.UTF8.GetByteCount(on), 1000, 6_000_000);

        using (RenderTargetBitmap picture = PngMapPainter.Paint(SceneOf(editor), settings, null))
        {
            MapImages.Save(picture, "cartography-export.png");
            Color sea = MapImages.PixelAt(picture, 60, 60);
            Assert.True(sea.R > sea.B + 25, "not parchment: " + sea);
        }
    }

    private static ExportScene SceneOf(MapEditor editor)
    {
        return new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, null, null) { Cartography = editor.Cartography };
    }

    internal static MainWindow OpenWindow()
    {
        MainWindow window = new MainWindow(new PretendFiles(), null) { Width = 1400, Height = 900 };
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);  // closing at the end
        window.Show();
        Stopwatch watch = Stopwatch.StartNew();
        while (!window.DemoMapShown.IsCompleted && watch.Elapsed.TotalSeconds < 60)
        {
            Dispatcher.UIThread.RunJobs();
        }

        window.StartEmptyMap();
        Assert.True(window.Session!.Editor.Execute(new DrawLineCommand(Square, 1)).WasDone);
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    internal static CartographyPanel StartDrawing(MainWindow window)
    {
        window.PickTool(ToolChoice.Cartography);
        Dispatcher.UIThread.RunJobs();
        window.FindControl<MapView>("MapArea")!.FitArea(new BoundingBox(300, 200, 1500, 800));
        Dispatcher.UIThread.RunJobs();
        return window.FindControl<CartographyPanel>("CartographySidePanel")!;
    }

    // Presses at the first place of the map, passes by the others, and lets go.
    internal static void Drag(MainWindow window, params (double X, double Y)[] places)
    {
        MapView view = window.FindControl<MapView>("MapArea")!;
        List<Point> points = new List<Point>();
        foreach ((double x, double y) in places)
        {
            Position screen = view.Viewport.ToScreen(new Position(x, y));
            points.Add(view.TranslatePoint(new Point(screen.X, screen.Y), window)!.Value);
        }

        window.MouseMove(points[0]);
        window.MouseDown(points[0], MouseButton.Left);
        foreach (Point point in points)
        {
            window.MouseMove(point);
        }

        window.MouseUp(points.Last(), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
