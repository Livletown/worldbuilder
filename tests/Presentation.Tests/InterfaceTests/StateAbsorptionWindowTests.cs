// StateAbsorptionWindowTests.cs
//
// WHAT: absorbing and releasing states in the real States window: "Absorb"
// with no state chosen says so; with Burgundy chosen (the date shown,
// "ends") it puts the absorbed state's substate under the selected state;
// reopened on the absorbed state at a later date, the release part lists
// that substate, ticked, and "Release" puts it back (one undo step each).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class StateAbsorptionWindowTests
{
    // Arles alone; Dijon a substate of Burgundy.
    private static AttributeDefinition Realms()
    {
        return AttributeDefinition.MakeStates("at-s", "Realms", new[] { new LinkKind("lk-sub", "Substate", true) },
            new[]
            {
                new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null),
                new PoliticalState("st-b", "Burgundy", new MapColour(4, 5, 6), null, null),
                new PoliticalState("st-c", "Dijon", new MapColour(7, 8, 9), "st-b", "lk-sub"),
            });
    }

    private static Window Open(MainWindow window, string stateId)
    {
        _ = StatesWindow.ShowAsync(window, window.Session!, "at-s", new List<string>(), stateId, message => { });
        Dispatcher.UIThread.RunJobs();
        return Assert.Single(window.OwnedWindows);
    }

    private static string? UpperAt(MapEditor editor, string dateId, string stateId)
    {
        return editor.Timed.StateAt(dateId).Find("at-s")!.FindState(stateId)!.UpperId;
    }

    [AvaloniaFact]
    public void The_states_window_absorbs_and_releases()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1400", "Year 1400", 1400)));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1500", "Year 1500", 1500)));
            editor.ShowDate("dt-1400");
            Assert.True(editor.Execute(new CreateAttributeCommand(Realms())).WasDone);

            // Arles absorbs Burgundy in 1400: Dijon comes under Arles.
            Window states = Open(window, "st-a");
            Assert.Contains("Absorb and release:", CharactersWindowTests.Texts(states));
            CharactersWindowTests.Press(states, "Absorb");
            Assert.Contains("Choose the state to absorb.", CharactersWindowTests.Texts(states));
            Assert.Equal("st-b", UpperAt(editor, "dt-1400", "st-c"));
            ComboBox absorbed = FindCombo(states, "(choose a state)");
            absorbed.SelectedIndex = 1;  // Burgundy (the list is sorted by name, Arles itself left out)
            CharactersWindowTests.Press(states, "Absorb");
            Assert.Equal("st-a", UpperAt(editor, "dt-1400", "st-c"));
            Assert.Equal("st-b", editor.Timed.Starting.Find("at-s")!.FindState("st-c")!.UpperId);
            states.Close();
            Dispatcher.UIThread.RunJobs();

            // In 1500, Burgundy is released: Dijon is offered back, ticked.
            editor.ShowDate("dt-1500");
            states = Open(window, "st-b");
            CheckBox dijon = FindTick(states, "Dijon (now under Arles)");
            Assert.True(dijon.IsChecked);
            CharactersWindowTests.Press(states, "Release");
            Assert.Equal("st-b", UpperAt(editor, "dt-1500", "st-c"));
            Assert.Equal("st-a", UpperAt(editor, "dt-1400", "st-c"));

            Assert.Equal("Release state", editor.Undo());
            Assert.Equal("st-a", UpperAt(editor, "dt-1500", "st-c"));
            states.Close();
        }
        finally
        {
            window.Close();
        }
    }

    private static ComboBox FindCombo(Control root, string firstItem)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is ComboBox box && box.ItemsSource is List<string> items && items.Count > 0 && items[0] == firstItem)
            {
                return box;
            }
        }

        throw new Xunit.Sdk.XunitException("No list starting with '" + firstItem + "'.");
    }

    private static CheckBox FindTick(Control root, string text)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is CheckBox box && box.Content as string == text)
            {
                return box;
            }
        }

        throw new Xunit.Sdk.XunitException("No tick box '" + text + "'.");
    }
}
