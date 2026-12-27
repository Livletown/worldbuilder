// CartographyOwnDrawingsTests.cs
//
// WHAT: the free pen, the medieval symbols, the user's own pictures as
// symbols (drawn, saved, opened again, exported), the legend on old paper,
// and a file sent by the system (a double-click on a Mac).

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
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
using Xunit;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.Tests.CartographyTests;

public sealed class CartographyOwnDrawingsTests
{
    [AvaloniaFact]
    public void The_pen_draws_a_line_a_dot_and_a_filled_shape()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        EditingSession session = window.Session!;
        panel.Pick(CartographyAction.Pen);
        CartographyWindowTests.Drag(window, (500, 400), (600, 420), (650, 500));
        DrawnLine line = Assert.IsType<DrawnLine>(Assert.Single(session.Editor.Cartography.Drawings));
        Assert.Equal(("pen", "ink", false), (line.Kind, line.Colour, line.Filled));

        CartographyWindowTests.Drag(window, (700, 400));
        Assert.Equal(2, Assert.IsType<DrawnLine>(session.Editor.Cartography.Drawings[1]).Points.Count);  // a dot

        panel.PenColours.Single(tile => tile.KindId == "red").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        panel.PenFilled.IsChecked = true;
        panel.PenFilled.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        CartographyWindowTests.Drag(window, (500, 550), (600, 550), (600, 620), (500, 620));
        DrawnLine shape = Assert.IsType<DrawnLine>(session.Editor.Cartography.Drawings[2]);
        Assert.Equal(("red", true), (shape.Colour, shape.Filled));
        session.Undo();
        Assert.Equal(2, session.Editor.Cartography.Drawings.Count);
        window.Close();
    }

    [AvaloniaFact]
    public void The_medieval_style_gives_its_symbols_to_the_mouse_and_to_decorate_all()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        EditingSession session = window.Session!;
        panel.PickStyle(SymbolStyle.Medieval);
        CartographyWindowTests.Drag(window, (800, 500));
        Assert.Equal("old-mountain", Assert.IsType<DrawnSymbol>(Assert.Single(session.Editor.Cartography.Drawings)).Kind);
        session.Cartographer.DecorateLand();
        session.Cartographer.DecorateSea();
        Assert.True(session.Editor.Cartography.Drawings.Count > 10);
        Assert.All(session.Editor.Cartography.Drawings, drawing => Assert.StartsWith("old-", ((DrawnSymbol)drawing).Kind, StringComparison.Ordinal));
        window.Close();
    }

    [AvaloniaFact]
    public void Without_a_picture_My_own_draws_nothing_and_says_why()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        panel.PickStyle(SymbolStyle.Own);
        foreach (CartographyAction action in new[] { CartographyAction.Stamp, CartographyAction.Brush, CartographyAction.Fill })
        {
            panel.Pick(action);
            CartographyWindowTests.Drag(window, (800, 500), (900, 500));
        }

        Assert.Empty(window.Session!.Editor.Cartography.Drawings);
        Assert.False(panel.AddOwnPicture("notes.png", new byte[] { 1, 2, 3 }));
        Assert.False(panel.AddOwnPicture("moving.gif", Picture(20, 20)));
        Assert.Empty(panel.SymbolTiles);
        window.Close();
    }

    [AvaloniaFact]
    public void An_own_picture_is_drawn_saved_with_the_map_and_exported()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = new MainWindow(files, null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        window.StartEmptyMap();  // the demo map has its own drawings
        Dispatcher.UIThread.RunJobs();
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        panel.PickStyle(SymbolStyle.Own);
        Assert.True(panel.AddOwnPicture("Oracle.PNG", Picture(40, 60)));
        EditingSession session = window.Session!;
        session.Cartographer.Pressed(new Position(300, 300), false);
        session.Cartographer.Released(new Position(300, 300));
        DrawnSymbol drawn = Assert.IsType<DrawnSymbol>(Assert.Single(session.Editor.Cartography.Drawings));
        Assert.Equal(OwnPicture.KindId, drawn.Kind);
        Assert.Equal(1.5, drawn.PictureHeight);

        Run(window.SaveToFileAsync("/maps/a.worldmap"));
        Assert.Equal(drawn.PictureFile, Assert.Single(files.Saved["/maps/a.worldmap"].PictureBytes).Key);
        window.StartEmptyMap();
        Assert.Empty(panel.SymbolTiles);
        Run(window.OpenFileAsync("/maps/a.worldmap"));
        Assert.Equal(0, window.Session!.CountMissingPictures());
        window.PickTool(ToolChoice.Cartography);
        panel.PickStyle(SymbolStyle.Own);
        Assert.Equal(drawn.PictureFile, Assert.Single(panel.SymbolTiles).KindId);

        ExportScene scene = SceneOf(window.Session);
        string svg = Encoding.UTF8.GetString(SvgMapWriter.Export(scene, ExportSettings.Default, null));
        Assert.Contains("data:image/png;base64," + Convert.ToBase64String(Picture(40, 60)), svg);
        Assert.Contains("#wb-own-0", svg);
        using RenderTargetBitmap with = PngMapPainter.Paint(scene, ExportSettings.Default, null);
        using RenderTargetBitmap without = PngMapPainter.Paint(SceneOf(window.Session, false), ExportSettings.Default, null);
        Assert.NotEqual(BytesOf(without), BytesOf(with));
        window.Close();
    }

    [AvaloniaFact]
    public void The_exported_legend_is_a_card_on_a_modern_map_and_paper_on_an_old_one()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        EditingSession session = window.Session!;
        string modern = Encoding.UTF8.GetString(SvgMapWriter.Export(SceneOf(session), ExportSettings.Default, null));
        Assert.Contains("fill=\"#FFFFFF\" fill-opacity=\"0.9\"", modern, StringComparison.OrdinalIgnoreCase);

        session.Editor.SetCartographyLook(session.Editor.Cartography.Look with { Shown = true, Frame = FrameChoice.Ornate });
        ExportScene scene = SceneOf(session);
        string old = Encoding.UTF8.GetString(SvgMapWriter.Export(scene, ExportSettings.Default, null));
        Assert.DoesNotContain("fill-opacity=\"0.9\"", old);
        Assert.Contains("<g class=\"wb-legend\" font-family=\"'IM FELL English'", old);
        Assert.Contains("@font-face", old);

        // Inside the frame, not over it.
        var sheet = scene.CartographyAt(ExportSettings.Default, null)!;
        ExportLayout layout = ExportLayout.For(scene, ExportSettings.Default, sheet);
        Rect room = LegendStyle.RoomIn(layout, sheet.Inner);
        LegendLayout legend = LegendLayout.For(scene.LegendAt(null), "", room, LegendStyle.For(sheet.Look));
        Position corner = layout.Viewport.ToScreen(new Position(sheet.Inner!.Value.MinX, sheet.Inner.Value.MaxY));
        Assert.True(legend.BoxX > corner.X);
        Assert.True(legend.BoxY + legend.BoxHeight < corner.Y);
        window.Close();
    }

    [AvaloniaFact]
    public void A_file_sent_by_the_system_opens_after_the_question_about_changes()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = new MainWindow(files, null);
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        window.StartEmptyMap();
        Run(window.SaveToFileAsync("/maps/empty.worldmap"));
        MapEditor changed = window.Session!.Editor;
        changed.Execute(new ChangeDrawingsCommand("Draw", new Drawing[] { new DrawnSymbol("a", "tree", new Position(5, 5), 20, 0, false, ExtraFields.None) }));

        int questions = 0;
        TaskCompletionSource<UnsavedChoice> answer = new TaskCompletionSource<UnsavedChoice>();
        window.AskToSaveChanges = name =>
        {
            questions++;
            return answer.Task;
        };
        Task<bool> first = window.OpenFromSystemAsync("/maps/empty.worldmap");
        Task<bool> second = window.OpenFromSystemAsync("/maps/empty.worldmap");
        Dispatcher.UIThread.RunJobs();
        Assert.Same(changed, window.Session.Editor);
        answer.SetResult(UnsavedChoice.DontSave);
        Run(first);
        Run(second);
        Assert.Equal(1, questions);
        Assert.NotSame(changed, window.Session!.Editor);
        Assert.Empty(window.Session.Editor.Cartography.Drawings);
        window.Close();
    }

    [AvaloniaFact]
    public void A_file_sent_before_the_window_is_shown_opens_instead_of_the_usual_map()
    {
        PretendFiles files = new PretendFiles();
        files.Saved["/maps/empty.worldmap"] = new MapWithImage(MapDocument.CreateEmpty(), null);
        MainWindow window = new MainWindow(files, null);
        Run(window.OpenFromSystemAsync("/maps/empty.worldmap"));
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        Assert.Equal(0, window.Session!.Editor.Map.ProvinceCount);
        window.Close();
    }

    [AvaloniaFact]
    public void A_file_sent_while_a_question_is_open_is_refused_with_a_message()
    {
        PretendFiles files = new PretendFiles();
        files.Saved["/maps/empty.worldmap"] = new MapWithImage(MapDocument.CreateEmpty(), null);
        MainWindow window = new MainWindow(files, null);
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        MapEditor shown = window.Session!.Editor;
        Task question = ChoiceDialog.AskAsync(window, "Title", "Question?", "Yes", "No");
        Dispatcher.UIThread.RunJobs();
        Task<bool> sent = window.OpenFromSystemAsync("/maps/empty.worldmap");
        Run(sent);
        Assert.False(sent.Result);
        Assert.Same(shown, window.Session.Editor);
        Assert.Contains("empty.worldmap was not opened", window.FindControl<TextBlock>("MessageText")!.Text);
        window.OwnedWindows[0].Close();
        Run(question);
        window.Close();
    }

    [AvaloniaFact]
    public void A_filled_shape_is_selected_by_clicking_inside_but_a_road_across_it_first()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        EditingSession session = window.Session!;
        Position[] shore = { new Position(500, 400), new Position(900, 400), new Position(900, 600), new Position(500, 600) };
        session.Editor.Execute(new ChangeDrawingsCommand("Draw", new Drawing[]
        {
            new DrawnLine("road", "road", new[] { new Position(480, 450), new Position(920, 450) }, 25, ExtraFields.None),
            new DrawnLine("lake", "pen", shore, 25, ExtraFields.None) { Colour = "blue", Filled = true },
        }));
        panel.Pick(CartographyAction.Select);
        CartographyWindowTests.Drag(window, (600, 550));
        Assert.Equal("lake", Assert.Single(session.Cartographer.Selected()).Id);
        CartographyWindowTests.Drag(window, (700, 450));
        Assert.Equal("road", Assert.Single(session.Cartographer.Selected()).Id);
        window.Close();
    }

    private static ExportScene SceneOf(EditingSession session, bool pictures = true)
    {
        MapEditor editor = session.Editor;
        return new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, null, null)
        {
            Cartography = editor.Cartography,
            OwnPictures = pictures ? session.OwnPictures : null,
        };
    }

    private static byte[] Picture(int width, int height)
    {
        using RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(width, height));
        using (DrawingContext context = picture.CreateDrawingContext())
        {
            context.FillRectangle(Brushes.Magenta, new Rect(0, 0, width, height));
        }

        return BytesOf(picture);
    }

    private static byte[] BytesOf(Bitmap picture)
    {
        using MemoryStream bytes = new MemoryStream();
        picture.Save(bytes, new PngBitmapEncoderOptions());
        return bytes.ToArray();
    }

    private static void Run(Task task)
    {
        while (!task.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
        }

        task.GetAwaiter().GetResult();
    }
}
