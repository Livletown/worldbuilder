// SplitToolTests.cs
//
// WHAT: tests of the Split tool (step 10d, subset 3.2) and its row in the
// main window (3.3): a click chooses the province and shows a preview;
// clicks inside pin centres (Shift-click removes one); Re-roll changes the
// preview; Apply splits in one undo step; the window's row sets the
// number, and a picture of the preview is saved for people
// (artifacts/visual-tests/split-tool-step-10d.png).
//
// WHY: the planner and the command are tested in the model (subset 1.6);
// these tests check the clicks and buttons a user will really use.

using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using Avalonia.Headless;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

using Window = Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class SplitToolTests
{
    [AvaloniaFact]
    public void A_click_chooses_the_province_pins_centres_and_Apply_splits_in_one_step()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        Assert.True(editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(700, 100), new Position(700, 500), new Position(100, 500), new Position(100, 100),
        }, 1)).WasDone);
        SplitTool tool = new SplitTool(view, editor) { Settings = new SplitSettings { Number = 6 } };

        tool.Pressed(new Position(300, 300), false);
        Assert.NotNull(tool.ProvinceId);
        Assert.Equal(6, tool.Plan!.ProvinceCount);
        Assert.Empty(tool.Pins);

        // Two clicks inside pin two centres; Shift-click on the first removes it.
        tool.Pressed(new Position(200, 200), false);
        tool.Pressed(new Position(600, 400), false);
        Assert.Equal(2, tool.Pins.Count);
        Assert.Equal(1, tool.SelectedPin);
        tool.SetSelectedPinStyle(StyleRegistry.FindNewest("smooth"));
        Assert.NotNull(tool.Pins[1].OwnStyle);
        tool.Pressed(new Position(201, 201), true);
        Assert.Single(tool.Pins);
        Assert.Equal(new Position(600, 400), tool.Pins[0].Where);

        // Re-roll: another draw, another plan.
        SplitPlan before = tool.Plan!;
        tool.Reroll();
        Assert.NotSame(before, tool.Plan);

        int steps = editor.History.UndoCount;
        Assert.True(tool.Apply());
        Assert.Equal(6, editor.Map.ProvinceCount);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("Split province", editor.History.NextUndoName);
        Assert.Null(tool.ProvinceId);
        Assert.Empty(tool.Pins);
        editor.Undo();
        Assert.Equal(1, editor.Map.ProvinceCount);
    }

    [AvaloniaFact]
    public void The_window_row_sets_the_number_and_Apply_splits_the_island()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.FindControl<RadioButton>("SplitToolButton")!.IsChecked = true;
            window.FindControl<RadioButton>("SplitToolButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(ToolChoice.Split, session.CurrentTool);
            Assert.True(window.FindControl<WrapPanel>("SplitRow")!.IsVisible);
            Dispatcher.UIThread.RunJobs(); // the row moved the map down: let the layout follow before clicking

            Window.Click(window, new Position(800, 500));
            Assert.True(session.Splitter.Plan != null, window.FindControl<TextBlock>("MessageText")!.Text);
            window.FindControl<NumericUpDown>("SplitNumberBox")!.Value = 12;
            WaitFor(() => session.Splitter.Plan?.ProvinceCount == 12);

            // Pin a centre and give its province rough steps.
            Window.Click(window, new Position(500, 400));
            ComboBox pinStyle = window.FindControl<ComboBox>("SplitPinStyleBox")!;
            Assert.True(pinStyle.IsEnabled);
            pinStyle.SelectedIndex = new List<TerrainStyle>(window.ListedStyles).FindIndex(style => style.Name == "noisy-fractured") + 1;
            Assert.NotNull(session.Splitter.Pins[0].OwnStyle);
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "split-tool-step-10d.png");
            Assert.StartsWith("12 provinces", window.FindControl<TextBlock>("SplitHint")!.Text);

            window.FindControl<Button>("SplitApplyButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitFor(() => session.Editor.Map.ProvinceCount == 12); // the split runs once "Splitting..." is shown
            Assert.Equal("Split province", session.Editor.History.NextUndoName);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_method_list_offers_Curved_cuts_between_Grow_and_Straight()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.FindControl<RadioButton>("SplitToolButton")!.IsChecked = true;
            window.FindControl<RadioButton>("SplitToolButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Window.Click(window, new Position(800, 500));
            ComboBox method = window.FindControl<ComboBox>("SplitMethodBox")!;
            Assert.Equal(new[] { "Grow from centres", "Curved cuts", "Straight cuts" }, method.Items.Cast<string>());

            window.FindControl<NumericUpDown>("SplitNumberBox")!.Value = 10;
            method.SelectedIndex = 1;
            WaitFor(() => session.Splitter.Plan?.ProvinceCount == 10 && session.Splitter.Settings.Method == SplitMethod.CurvedCuts);
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "curved-cuts.png");
        }
        finally
        {
            window.Close();
        }
    }

    // Runs the window's jobs (the row waits a quarter of a second before planning) until a condition holds.
    private static void WaitFor(System.Func<bool> condition)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!condition() && watch.Elapsed.TotalSeconds < 20)
        {
            Dispatcher.UIThread.RunJobs();
            System.Threading.Thread.Sleep(20);
        }

        Assert.True(condition(), "The condition did not become true in 20 seconds.");
    }
}
