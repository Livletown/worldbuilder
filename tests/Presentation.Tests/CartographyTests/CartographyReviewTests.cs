// CartographyReviewTests.cs
//
// WHAT: faults found by the independent review of the Cartography layer, so
// that they never come back: settings overwritten by the panel, shortcuts
// that reached the provinces, another map changed by opening it, and slow
// movements with many symbols.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.Tests.CartographyTests;

public sealed class CartographyReviewTests
{
    [AvaloniaFact]
    public void Another_map_opened_while_the_tool_is_in_use_is_not_changed()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyWindowTests.StartDrawing(window);
        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        Assert.False(window.Session!.ShowsCartography);
        Assert.False(window.Session.Editor.Cartography.Look.Shown);
        Assert.Equal(ToolChoice.Select, window.Session.CurrentTool);
        Assert.False(window.FindControl<CartographyPanel>("CartographySidePanel")!.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void Another_setting_never_changes_the_size_nor_the_strength()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        MapEditor editor = window.Session!.Editor;
        editor.SetCartographyLook(editor.Cartography.Look with { UnitSize = 900, MapStrength = 43 });  // beyond the slider
        Dispatcher.UIThread.RunJobs();
        panel.PaperBox.SelectedIndex = 1;
        Assert.Equal(PaperChoice.White, editor.Cartography.Look.Paper);
        Assert.Equal(900, editor.Cartography.Look.UnitSize);
        Assert.Equal(43, editor.Cartography.Look.MapStrength);
        window.Close();
    }

    [AvaloniaFact]
    public void A_text_keeps_what_the_sliders_cannot_show_and_gives_nothing_to_the_next_text()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        EditingSession session = window.Session!;
        session.Editor.Execute(new ChangeDrawingsCommand("Draw", new Drawing[]
        {
            new DrawnText("t", "OLD SEA", LetterStyle.Gothic, new Position(800, 500), 500, 170, 0.4, 3, ExtraFields.None),
        }));
        panel.Pick(CartographyAction.Select);
        session.Cartographer.Select(new[] { "t" });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("OLD SEA", panel.WordsBox.Text);
        panel.BendRow.MoveTo(-0.5);
        DrawnText changed = Assert.IsType<DrawnText>(session.Editor.Cartography.Find("t"));
        Assert.Equal(-0.5, changed.Bend, 6);
        Assert.Equal((500, 170, 3), (changed.Size, changed.Angle, changed.Spacing));

        panel.Pick(CartographyAction.Text);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("", session.Cartographer.Options.Text);
        Assert.Equal(LetterStyle.Roman, session.Cartographer.Options.Style);
        Assert.Equal(0, session.Cartographer.Options.Bend);
        window.Close();
    }

    [AvaloniaFact]
    public void Copy_cut_paste_and_select_all_act_on_drawings_never_on_provinces()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        EditingSession session = window.Session!;
        session.SelectAll();  // the province is selected with the Select tool
        CartographyPanel panel = CartographyWindowTests.StartDrawing(window);
        session.Editor.Execute(new ChangeDrawingsCommand("Draw", new Drawing[]
        {
            new DrawnSymbol("a", "tree", new Position(500, 500), 20, 0, false, ExtraFields.None),
            new DrawnSymbol("b", "tree", new Position(600, 500), 20, 0, false, ExtraFields.None),
        }));
        panel.Pick(CartographyAction.Select);
        window.FindControl<MapView>("MapArea")!.Focus();
        Press(window, Key.A);
        Assert.Equal(2, session.Cartographer.Selected().Count);
        Press(window, Key.X);
        Assert.Empty(session.Editor.Cartography.Drawings);
        Assert.Equal(1, session.Editor.Map.ProvinceCount);
        session.Paste(new Position(1000, 600));
        IReadOnlyList<Drawing> pasted = session.Editor.Cartography.Drawings;
        Assert.Equal(2, pasted.Count);
        Assert.Equal(100, Math.Abs(((DrawnSymbol)pasted[0]).Place.X - ((DrawnSymbol)pasted[1]).Place.X), 6);
        Assert.Equal(1000, pasted.Average(drawing => ((DrawnSymbol)drawing).Place.X), 6);
        Press(window, Key.M);
        Press(window, Key.V);
        Assert.Equal(4, session.Editor.Cartography.Drawings.Count);
        Assert.Equal(1, session.Editor.Map.ProvinceCount);
        window.Close();
    }

    [AvaloniaFact]
    public void With_many_symbols_a_movement_slides_the_picture_and_draws_again_at_the_end()
    {
        MainWindow window = CartographyWindowTests.OpenWindow();
        CartographyWindowTests.StartDrawing(window);
        List<Drawing> trees = new List<Drawing>();
        for (int i = 0; i < 400; i++)
        {
            trees.Add(new DrawnSymbol("t" + i, "tree", new Position(420 + (i % 40 * 19), 330 + (i / 40 * 35)), 20, i, false, ExtraFields.None));
        }

        window.Session!.Editor.Execute(new ChangeDrawingsCommand("Draw", trees));
        window.CaptureRenderedFrame()?.Dispose();
        MapView view = window.FindControl<MapView>("MapArea")!;
        Assert.True(view.CartographyPainter.LastSymbolCount >= 400);

        // Long, because a slow computer can take more than the usual 0.12 s
        // to handle the wheel, and would then have drawn again already.
        view.CartographyStillFor = TimeSpan.FromMinutes(10);
        Position screen = view.Viewport.ToScreen(new Position(800, 500));
        Point middle = view.TranslatePoint(new Point(screen.X, screen.Y), window)!.Value;
        window.MouseWheel(middle, new Vector(0, 1));
        Dispatcher.UIThread.RunJobs();
        Assert.True(view.CartographyIsSliding);
        view.RedrawMap();
        Assert.False(view.CartographyIsSliding);
        window.Close();
    }

    private static void Press(MainWindow window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.Control, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }
}
