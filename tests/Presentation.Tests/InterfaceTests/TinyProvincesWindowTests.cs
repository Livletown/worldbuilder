// TinyProvincesWindowTests.cs
//
// WHAT: the window "Merge tiny provinces" (0.81.0) in the real main window:
// it selects what it finds, keeps what the user takes out of the selection,
// merges only on "Merge", follows an undo, and is locked in a read-only map.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class TinyProvincesWindowTests
{
    // Two large squares, with a sliver 2 wide cut off the first and one 4 wide cut off the second.
    private static MainWindow OpenWithSlivers()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        MapEditor editor = window.Session!.Editor;
        Assert.True(editor.Execute(new DrawLineCommand(new Position[] { new(498, 290), new(498, 710) }, 0.1)).WasDone);
        Assert.True(editor.Execute(new DrawLineCommand(new Position[] { new(704, 290), new(704, 710) }, 0.1)).WasDone);
        List<string> lone = editor.Map.FindLoneBorderIds();
        Assert.True(editor.Execute(new EraseBordersCommand(lone)).WasDone);  // the ends at sea
        Assert.Equal(4, editor.Map.ProvinceCount);
        return window;
    }

    private static TinyProvincesWindow OpenFromMenu(MainWindow window)
    {
        window.FindControl<MenuItem>("MergeTinyMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        return window.OwnedWindows.OfType<TinyProvincesWindow>().Single();
    }

    [AvaloniaFact]
    public void Only_the_provinces_left_selected_are_merged_and_undo_brings_them_back()
    {
        MainWindow window = OpenWithSlivers();
        EditingSession session = window.Session!;
        session.UseTool(ToolChoice.Draw);
        TinyProvincesWindow tiny = OpenFromMenu(window);
        Assert.Same(tiny, OpenFromMenu(window));  // one window only

        // Found and selected, nothing merged yet.
        Assert.Equal(ToolChoice.Select, session.CurrentTool);
        Assert.Equal("2 tiny provinces found, 2 selected on the map.", tiny.CountShown);
        Assert.Equal(2, session.Selection.Selected.Count);
        Assert.Equal(4, session.Editor.Map.ProvinceCount);

        // The user keeps the wider one.
        string kept = session.Editor.Map.FindProvinceAt(new Position(702, 500))!;
        string merged = session.Editor.Map.FindProvinceAt(new Position(499, 500))!;
        session.Selection.SelectOnly(new[] { merged });
        Assert.Equal("2 tiny provinces found, 1 selected on the map.", tiny.CountShown);
        tiny.Merge();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Merged 1 province into the neighbours.", tiny.ResultShown);
        Assert.Equal("1 tiny province found, 0 selected on the map.", tiny.CountShown);
        Assert.True(session.Editor.Map.HasProvince(kept));
        Assert.False(session.Editor.Map.HasProvince(merged));

        session.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.True(session.Editor.Map.HasProvince(merged));
        Assert.Equal("", tiny.ResultShown);
        Assert.Equal("2 tiny provinces found, 0 selected on the map.", tiny.CountShown);
        tiny.Merge();  // nothing selected: nothing happens
        Assert.Equal(4, session.Editor.Map.ProvinceCount);
        tiny.FindAndSelect();
        Assert.Equal("2 tiny provinces found, 2 selected on the map.", tiny.CountShown);
        window.Close();
    }

    [AvaloniaFact]
    public void Show_next_goes_on_after_a_province_taken_out_and_islets_are_explained()
    {
        MainWindow window = OpenWithSlivers();
        EditingSession session = window.Session!;
        // A third one, larger than the two slivers: an islet.
        Assert.True(session.Editor.Execute(new DrawLineCommand(new Position[] { new(1200, 300), new(1250, 300), new(1250, 350), new(1200, 350), new(1200, 300) }, 0.1)).WasDone);
        TinyProvincesWindow tiny = OpenFromMenu(window);
        Assert.Equal("3 tiny provinces found, 3 selected on the map.", tiny.CountShown);
        string first = session.Selection.Selected[0];
        string second = session.Selection.Selected[1];
        string islet = session.Selection.Selected[2];

        tiny.ShowNext();
        tiny.ShowNext();
        session.Selection.SelectOnly(new[] { first, islet });  // the second, just shown, is kept
        tiny.ShowNext();
        MapView view = window.FindControl<MapView>("MapArea")!;
        Assert.Equal(1225, view.Viewport.ToMap(new Position(view.Bounds.Width / 2, view.Bounds.Height / 2)).X, 3);

        tiny.Merge();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Merged 1 province into the neighbours. 1 province stayed: no neighbour to join.", tiny.ResultShown);
        Assert.True(session.Editor.Map.HasProvince(second));
        window.Close();
    }

    [AvaloniaFact]
    public void Show_next_goes_round_the_provinces_and_the_share_can_be_changed()
    {
        MainWindow window = OpenWithSlivers();
        TinyProvincesWindow tiny = OpenFromMenu(window);
        MapView view = window.FindControl<MapView>("MapArea")!;

        List<double> shownX = new List<double>();
        for (int i = 0; i < 3; i++)
        {
            tiny.ShowNext();
            shownX.Add(view.Viewport.ToMap(new Position(view.Bounds.Width / 2, view.Bounds.Height / 2)).X);
        }

        Assert.Equal(499, shownX[0], 3);  // the smallest first
        Assert.Equal(702, shownX[1], 3);
        Assert.Equal(499, shownX[2], 3);

        tiny.PercentBox.Value = 0.6m;
        Assert.Equal("1 tiny province found, 1 selected on the map.", tiny.CountShown);
        tiny.PercentBox.Value = 0.1m;
        Assert.Equal("No province is that small.", tiny.CountShown);
        tiny.PercentBox.Value = null;  // an emptied box: the usual share
        Assert.Equal("2 tiny provinces found, 2 selected on the map.", tiny.CountShown);

        // A read-only map: the menu entry is grey, and a window already open changes nothing.
        window.Session!.Editor.SetViewMode(true);
        Dispatcher.UIThread.RunJobs();
        Assert.False(window.FindControl<MenuItem>("MergeTinyMenuItem")!.IsEnabled);
        tiny.Merge();
        Dispatcher.UIThread.RunJobs();  // the refusal makes the window read the map again
        Assert.StartsWith("Not merged: ", tiny.ResultShown);
        Assert.Equal(4, window.Session.Editor.Map.ProvinceCount);

        window.StartEmptyMap();  // another map: the window goes
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(window.OwnedWindows.OfType<TinyProvincesWindow>());
        window.Close();
    }
}
