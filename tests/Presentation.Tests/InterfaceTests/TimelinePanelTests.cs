// TimelinePanelTests.cs
//
// WHAT: the timeline panel under the map in the real main window (0.47.0):
// hidden at start, shown by F5 (or the View menu and the button), hidden
// by "×"; it shows the map's periods and events; dragging an event moves
// it as ONE undo step; dragging a period's right edge changes only its
// end; a click on the axis shows the map at the nearest date; the rulers
// list makes a rulers row; Delete removes the selected event and never
// erases provinces. A picture is saved for people
// (artifacts/visual-tests/timeline-panel.png).

using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class TimelinePanelTests
{
    private static MainWindow OpenWindow(bool emptyMap = true)
    {
        MainWindow window = new MainWindow(new PretendFiles(), null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);  // closing at the end
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        if (emptyMap)
        {
            window.StartEmptyMap();
        }

        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // Shows the panel and the years 1000 to 1100 (10 pixels per year from the left edge).
    private static TimelinePanel ShowPanel(MainWindow window)
    {
        window.KeyPressQwerty(PhysicalKey.F5, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        TimelinePanel panel = window.FindControl<TimelinePanel>("TimelinePane")!;
        panel.Canvas.ShowYears(new TimelineView(1000, 10));
        Dispatcher.UIThread.RunJobs();
        window.CaptureRenderedFrame();  // draws once, so the layout is known
        return panel;
    }

    private static Point InWindow(MainWindow window, TimelinePanel panel, Point inCanvas)
    {
        return panel.Canvas.TranslatePoint(inCanvas, window)!.Value;
    }

    private static void Drag(MainWindow window, TimelinePanel panel, Point from, Point to)
    {
        window.MouseDown(InWindow(window, panel, from), MouseButton.Left);
        window.MouseMove(InWindow(window, panel, new Point((from.X + to.X) / 2, from.Y)), RawInputModifiers.LeftMouseButton);
        window.MouseMove(InWindow(window, panel, to), RawInputModifiers.LeftMouseButton);
        window.MouseUp(InWindow(window, panel, to), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_panel_starts_hidden_and_F5_shows_it()
    {
        MainWindow window = OpenWindow();
        try
        {
            Assert.False(window.TimelinePanelShown);
            window.KeyPressQwerty(PhysicalKey.F5, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.TimelinePanelShown);
            Assert.True(window.FindControl<CheckBox>("TimelinePanelMenuCheck")!.IsChecked);
            Assert.True(window.FindControl<TimelinePanel>("TimelinePane")!.Bounds.Height > 100);
            window.ShowTimelinePanel(false);
            Assert.False(window.TimelinePanelShown);
            Assert.False(window.FindControl<ToggleButton>("TimelinePanelButton")!.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Delete_after_reading_the_i_removes_the_event_and_no_province()
    {
        MainWindow window = OpenWindow(emptyMap: false);
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new PutEventCommand(new TimelineEvent("te-1", "Battle", new TimelineDate(1020))));
            TimelinePanel panel = ShowPanel(window);
            window.Session.Selection.SelectAll();
            int provinces = editor.ToDocument().Provinces.Count;
            Assert.True(provinces > 0);
            TimelineBox box = panel.Canvas.Layout!.Boxes.Single(found => found.Id == "te-1");
            Drag(window, panel, box.Area.Center, box.Area.Center);  // a click selects it
            Assert.Equal("te-1", panel.Canvas.SelectedId);
            InfoButton info = panel.GetVisualDescendants().OfType<InfoButton>().Single();
            Point middle = info.TranslatePoint(new Point(9, 9), window)!.Value;
            window.MouseDown(middle, MouseButton.Left);
            window.MouseUp(middle, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.True(info.IsOpen);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.False(info.IsOpen);
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(editor.TimelineBook.FindEvent("te-1"));
            Assert.Equal(provinces, editor.ToDocument().Provinces.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Dragging_an_event_moves_it_as_one_undo_step()
    {
        MainWindow window = OpenWindow();
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new PutEventCommand(new TimelineEvent("te-1", "Battle", new TimelineDate(1020))));
            TimelinePanel panel = ShowPanel(window);
            TimelineBox box = panel.Canvas.Layout!.Boxes.Single(found => found.Id == "te-1");
            long changes = editor.ChangeCount;

            Drag(window, panel, box.Area.Center, box.Area.Center + new Point(100, 0));  // 10 years later
            Assert.Equal(new TimelineDate(1030), editor.TimelineBook.FindEvent("te-1")!.At);
            Assert.Equal(changes + 1, editor.ChangeCount);
            Assert.Equal("te-1", panel.Canvas.SelectedId);

            panel.Canvas.Focus();
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(editor.TimelineBook.FindEvent("te-1"));
            Assert.Equal("Remove event", editor.Undo());
            Assert.Equal("Move event", editor.Undo());
            Assert.Equal(new TimelineDate(1020), editor.TimelineBook.FindEvent("te-1")!.At);

            // A date with a day keeps its day when moved by whole years (the panel shows years only).
            editor.Execute(new PutEventCommand(new TimelineEvent("te-2", "Crossing", new TimelineDate(1050, 10, 14))));
            Dispatcher.UIThread.RunJobs();
            window.CaptureRenderedFrame();
            TimelineBox crossing = panel.Canvas.Layout!.Boxes.Single(found => found.Id == "te-2");
            Drag(window, panel, crossing.Area.Center, crossing.Area.Center + new Point(-50, 0));  // 5 years earlier
            Assert.Equal(new TimelineDate(1045, 10, 14), editor.TimelineBook.FindEvent("te-2")!.At);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Dragging_a_period_edge_changes_only_that_date()
    {
        MainWindow window = OpenWindow();
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-1", "Old reign", new TimelineDate(1010), new TimelineDate(1050))));
            TimelinePanel panel = ShowPanel(window);
            TimelineBox band = panel.Canvas.Layout!.Boxes.Single(found => found.Id == "tp-1");
            Point edge = new Point(band.Area.Right - 2, band.Area.Center.Y);

            Drag(window, panel, edge, edge + new Point(200, 0));
            TimelinePeriod changed = editor.TimelineBook.FindPeriod("tp-1")!;
            Assert.Equal(new TimelineDate(1010), changed.Start);
            Assert.Equal(new TimelineDate(1070), changed.End);
            Assert.Equal("Change period dates", editor.Undo());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_click_on_the_axis_shows_the_nearest_map_date_and_the_rulers_list_adds_a_row()
    {
        MainWindow window = OpenWindow();
        try
        {
            MapEditor editor = window.Session!.Editor;
            Assert.True(window.AddDate("Year 1020", 1020).WasDone);
            Assert.True(window.AddDate("Year 1080", 1080).WasDone);
            editor.ShowDate(null);
            TimelinePanel panel = ShowPanel(window);
            Point onAxis = InWindow(window, panel, new Point(700, panel.Canvas.Layout!.AxisY));
            window.MouseDown(onAxis, MouseButton.Left);
            window.MouseUp(onAxis, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Year 1080", editor.Timed.Timeline.Find(editor.ShownDateId)!.Label);

            Assert.Equal(1, panel.RulersBox.ItemCount);  // only "(none)": no state has a ruler yet
            Assert.Null(panel.Canvas.Layout!.RulersTop);
            editor.Execute(new SetRulersRowCommand("st-gone"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, panel.RulersBox.ItemCount);  // the state is kept, named as having no ruler
            Assert.True(panel.Canvas.ShowsRulersRow);
            panel.RulersBox.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            Assert.Null(editor.TimelineBook.RulersStateId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_picture_of_the_timeline_is_saved_for_people()
    {
        MainWindow window = OpenWindow();
        try
        {
            MapEditor editor = window.Session!.Editor;
            window.AddDate("Year 1066", 1066);
            editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-1", "The two kingdoms", new TimelineDate(1000), new TimelineDate(1066))
            { Text = "Westmarch and Estval share the island." }));
            editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-2", "Eastmarch rule", new TimelineDate(1066), new TimelineDate(1204))
            { Colour = new Worldbuilder.Model.Attributes.MapColour(230, 160, 120) }));
            editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-3", "River war", new TimelineDate(1100, 3), new TimelineDate(1110))
            { Row = 1, Colour = new Worldbuilder.Model.Attributes.MapColour(200, 120, 200) }));
            editor.Execute(new PutEventCommand(new TimelineEvent("te-1", "The Crossing", new TimelineDate(1066, 10, 14))));
            editor.Execute(new PutEventCommand(new TimelineEvent("te-2", "Fleet burned", new TimelineDate(1068))));
            editor.Execute(new PutEventCommand(new TimelineEvent("te-3", "Revolt in the north", new TimelineDate(1120), new TimelineDate(1124, 6))));
            TimelinePanel panel = ShowPanel(window);
            panel.FitAll();
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "timeline-panel.png");
            Assert.Equal(6, panel.Canvas.Layout!.Boxes.Count);
        }
        finally
        {
            window.Close();
        }
    }
}
