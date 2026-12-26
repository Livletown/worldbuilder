// ViewModeWindowTests.cs
//
// WHAT: view mode in the real main window (0.48.0, format 1.27): File >
// View mode ticks it on; the "View mode" label shows and the title says
// so; only the Select and Pan tools can be picked (a key or menu asking
// for another tool gets Select); the menu items and buttons that change
// the map are greyed out and hidden (0.48.1) with the toolbox, tool bar,
// Edit and Tools menus and editing tabs; the history text is read-only; the map saved in view mode opens in view mode;
// a click on the label unticks it and everything works again.
// WHY: these are the things a friend opening a map in view mode sees.

using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class ViewModeWindowTests
{
    private static readonly Position[] Square =
    {
        new Position(400, 300), new Position(1200, 300), new Position(1200, 700), new Position(400, 700), new Position(400, 300),
    };

    [AvaloniaFact]
    public void View_mode_locks_the_editing_tools_and_is_saved_with_the_map()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            Assert.True(window.Session!.Editor.Execute(new DrawLineCommand(Square, 1)).WasDone);
            Click(window.FindControl<MenuItem>("ViewModeMenuItem")!);

            Assert.True(window.InViewMode);
            Assert.True(window.FindControl<CheckBox>("ViewModeMenuCheck")!.IsChecked);
            Assert.True(window.FindControl<Button>("ViewModeBadge")!.IsVisible);
            Assert.Contains("(read-only)", window.Title);
            Assert.False(window.FindControl<RadioButton>("DrawToolButton")!.IsEnabled);
            Assert.True(window.FindControl<RadioButton>("SelectToolButton")!.IsEnabled);
            Assert.False(window.FindControl<RadioButton>("PanToolButton")!.IsEnabled);  // 0.48.1: Select only
            Assert.False(window.FindControl<MenuItem>("UndoButton")!.IsEnabled);
            Assert.False(window.FindControl<MenuItem>("NewDateMenuItem")!.IsEnabled);
            Assert.False(window.FindControl<Button>("NewDateButton")!.IsEnabled);
            Assert.True(window.FindControl<MenuItem>("CharactersMenuItem")!.IsEnabled);  // looking is allowed
            Assert.True(window.FindControl<HistoryPanel>("HistoryPane")!.Box.Editor.IsReadOnly);  // read, not typed in
            // 0.48.1: the editing interface is hidden, the reading part stays.
            foreach (string name in new[] { "ToolboxBar", "ToolControlsBar", "EditMenu", "ToolsMenu", "AttributesTab", "UndoRedoGroup", "NewDateMenuItem", "LookMenuItem" })
            {
                Assert.False(window.FindControl<Control>(name)!.IsVisible, name + " is still shown in view mode");
            }

            Assert.True(window.FindControl<MenuItem>("CharactersMenuItem")!.IsVisible);
            Assert.True(window.FindControl<ComboBox>("MapModeBox")!.IsVisible);
            Assert.True(window.FindControl<ComboBox>("DateBox")!.IsVisible);
            Assert.True(window.FindControl<AttributePanel>("AttributeSidePanel")!.ShowsValuesToRead);

            // A key or the Tools menu asking for Draw gets the Select tool.
            window.PickTool(ToolChoice.Draw);
            Assert.True(window.FindControl<RadioButton>("SelectToolButton")!.IsChecked);
            Assert.False(window.FindControl<RadioButton>("DrawToolButton")!.IsChecked);

            // Ctrl+Z says why nothing happens; the square stays.
            window.Session.Undo();
            Assert.Contains("read-only", window.FindControl<TextBlock>("MessageText")!.Text);
            Assert.Equal(1, window.Session.Editor.Map.ProvinceCount);

            // Saved and opened again: still in view mode.
            Assert.True(Wait(window.SaveToFileAsync("/maps/Seen.map.json")));
            Assert.True(files.Saved["/maps/Seen.map.json"].Map.ViewMode);
            window.StartEmptyMap();
            Assert.False(window.InViewMode);
            Assert.True(window.FindControl<RadioButton>("DrawToolButton")!.IsEnabled);
            Assert.True(Wait(window.OpenFileAsync("/maps/Seen.map.json")));
            Assert.True(window.InViewMode);
            Assert.False(window.FindControl<RadioButton>("DrawToolButton")!.IsEnabled);
            Assert.False(window.HasUnsavedChanges);

            // A click on the label unticks it: changes are allowed again.
            Click(window.FindControl<Button>("ViewModeBadge")!);
            Assert.False(window.InViewMode);
            Assert.True(window.HasUnsavedChanges);
            Assert.False(window.FindControl<Button>("ViewModeBadge")!.IsVisible);
            Assert.True(window.FindControl<RadioButton>("DrawToolButton")!.IsEnabled);
            Assert.True(window.FindControl<Button>("NewDateButton")!.IsEnabled);
            Assert.False(window.FindControl<HistoryPanel>("HistoryPane")!.Box.Editor.IsReadOnly);
            Assert.True(window.FindControl<Control>("ToolboxBar")!.IsVisible);
            Assert.True(window.FindControl<Control>("EditMenu")!.IsVisible);
            Assert.False(window.FindControl<AttributePanel>("AttributeSidePanel")!.ShowsValuesToRead);
            foreach (string name in new[] { "CutMenuItem", "MakeStatesMenuItem", "ImportSharedMenuItem", "NamesMenuItem", "LookMenuItem" })
            {
                Assert.True(window.FindControl<MenuItem>(name)!.IsEnabled, name + " stayed grey after view mode");
            }
            window.PickTool(ToolChoice.Draw);
            Assert.True(window.FindControl<RadioButton>("DrawToolButton")!.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    // 0.48.1: in view mode the side panel shows the selection's values as
    // lines to read, with no list or box to change them.
    [AvaloniaFact]
    public void The_side_panel_shows_values_to_read_in_view_mode()
    {
        MainWindow window = AttributePanelTests.OpenWithOneSelectedProvince();
        try
        {
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            AttributeDraft draft = new AttributeDraft { Name = "Culture" };
            ChoiceDraft breton = draft.AddChoice();
            breton.Name = "Breton";
            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Assert.True(panel.SetValueForSelection(draft.Id, AttributeValue.FromChoice(breton.Id))!.WasDone);

            window.Session!.Editor.SetViewMode(true);
            Dispatcher.UIThread.RunJobs();
            List<string> texts = new List<string>();
            foreach (ILogical item in panel.GetLogicalDescendants())
            {
                bool visible = item.GetSelfAndLogicalAncestors().OfType<Control>().All(control => control.IsVisible);
                Assert.False(visible && (item is ComboBox || item is TextBox || item is ListBox),
                    item.GetType().Name + " shown in view mode");
                if (item is TextBlock block && block.Text != null)
                {
                    texts.Add(block.Text);
                }
            }

            Assert.Contains("Culture: Breton", texts);

            // A picture for people (artifacts/visual-tests/view-mode.png).
            window.Width = 1280;
            window.Height = 800;
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "view-mode.png");
        }
        finally
        {
            window.Close();
        }
    }

    private static void Click(Control control)
    {
        RoutedEvent clickEvent = control is MenuItem ? MenuItem.ClickEvent : Button.ClickEvent;
        control.RaiseEvent(new RoutedEventArgs(clickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static MainWindow OpenWindow(PretendFiles files)
    {
        MainWindow window = new MainWindow(files, null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);  // closing at the end
        window.Show();
        Wait(window.DemoMapShown);
        window.StartEmptyMap();
        return window;
    }

    private static void Wait(Task task)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed.TotalSeconds < 60)
        {
            Dispatcher.UIThread.RunJobs();
        }

        task.GetAwaiter().GetResult();
    }

    private static bool Wait(Task<bool> task)
    {
        Wait((Task)task);
        return task.Result;
    }
}
