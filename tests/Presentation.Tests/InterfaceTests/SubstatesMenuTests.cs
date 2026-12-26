// SubstatesMenuTests.cs
//
// WHAT: View > Substates in the real main window (0.50.0, format 1.28):
// the ticks and Shift+K change the map's look (an unsaved change), only map
// modes of states name substates, a state attribute's line writes it under
// the names, and in view mode the saved choice shows but is locked.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SubstatesMenuTests
{
    private static MainWindow OpenWithStates()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        MapEditor editor = window.Session!.Editor;
        AttributeDefinition realms = AttributeDefinition.MakeStates("at-s", "Realms", new[] { new LinkKind("lk-v", "Vassal", true) }, new[]
        {
            new PoliticalState("st-top", "Runios", new MapColour(120, 170, 120), null, null),
            new PoliticalState("st-low", "Westmarch", new MapColour(170, 140, 200), "st-top", "lk-v"),
        });
        Assert.True(editor.Execute(new CreateAttributeCommand(realms)).WasDone);
        Assert.True(editor.Execute(new AddStateAttributeCommand(AttributeDefinition.MakeText("at-motto", "War_motto"))).WasDone);
        window.ShowMapMode("at-s", "depth-0");
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static MenuItem Item(MainWindow window, string name)
    {
        return window.FindControl<MenuItem>(name)!;
    }

    private static void Click(MenuItem item)
    {
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static MenuItem AttributeLine(MainWindow window)
    {
        ItemCollection items = Item(window, "SubstatesMenuItem").Items;
        return Assert.IsType<MenuItem>(items[items.Count - 1]);
    }

    [AvaloniaFact]
    public void The_menu_and_the_key_change_the_maps_look()
    {
        MainWindow window = OpenWithStates();
        try
        {
            MapEditor editor = window.Session!.Editor;
            MapPainter painter = window.FindControl<MapView>("MapArea")!.Painter;
            Assert.Null(painter.Substates);

            long changes = editor.ChangeCount;
            Click(Item(window, "SubstatesShownItem"));
            Assert.True(editor.Look.Substates.Shown);
            Assert.True(editor.ChangeCount > changes);
            Assert.True(window.FindControl<CheckBox>("SubstatesShownCheck")!.IsChecked);
            Assert.NotNull(painter.Substates);

            Click(Item(window, "SubstatesLowestItem"));
            Assert.Equal(SubstateDepth.Lowest, editor.Look.Substates.Depth);
            Assert.True(window.FindControl<CheckBox>("SubstatesLowestCheck")!.IsChecked);
            Assert.False(window.FindControl<CheckBox>("SubstatesNextCheck")!.IsChecked);

            // The attribute's line: its name is written whole ("_" is no shortcut mark), a click ticks it.
            Assert.Equal("Write War_motto", Assert.IsType<TextBlock>(AttributeLine(window).Header).Text);
            Click(AttributeLine(window));
            Assert.Equal(new[] { "at-motto" }, editor.Look.Substates.Attributes);
            Assert.True(Assert.IsType<CheckBox>(AttributeLine(window).Icon).IsChecked);

            // Plain provinces have no substates; the choice stays for the states' modes.
            window.ShowMapMode(null);
            Assert.Null(painter.Substates);
            window.ShowMapMode("at-s", "depth-0");
            Assert.NotNull(painter.Substates);

            window.FindControl<MapView>("MapArea")!.Focus();
            window.KeyPress(Key.U, RawInputModifiers.Shift, PhysicalKey.U, "U");
            Assert.False(editor.Look.Substates.Shown);
            Assert.False(editor.Look.ShowNames);  // Shift+N does that one
            Assert.Null(painter.Substates);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void In_view_mode_the_saved_choice_shows_and_is_locked()
    {
        MainWindow window = OpenWithStates();
        try
        {
            MapEditor editor = window.Session!.Editor;
            MapView view = window.FindControl<MapView>("MapArea")!;
            Click(Item(window, "SubstatesShownItem"));
            editor.SetViewMode(true);
            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(view.Painter.Substates);  // readers see what was chosen
            Assert.False(Item(window, "SubstatesMenuItem").IsVisible);
            Assert.False(Item(window, "SubstatesMenuItem").IsEnabled);

            view.Focus();
            window.KeyPress(Key.U, RawInputModifiers.Shift, PhysicalKey.U, "U");
            Assert.True(editor.Look.Substates.Shown);
            Assert.NotNull(view.Painter.Substates);
            Assert.Contains("read-only", window.FindControl<TextBlock>("MessageText")!.Text);

            editor.SetViewMode(false);
            Dispatcher.UIThread.RunJobs();
            Assert.True(Item(window, "SubstatesMenuItem").IsVisible);
            Click(Item(window, "SubstatesShownItem"));
            Assert.False(editor.Look.Substates.Shown);
            Assert.Null(view.Painter.Substates);
        }
        finally
        {
            window.Close();
        }
    }
}
