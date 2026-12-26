// StatePanelTests.cs
//
// WHAT: the state panel in the real main window (0.39.0, format 1.22):
// a hint without a selection; the selected province's state with its flag,
// its ruler (life, lineage, spouse) and the chosen attributes; the state
// above it on a "top states" map mode; a click on the state above shows it;
// the "⚙" window's ticks change the map's look at once; the ruler's
// buttons open the Characters window; "×" and View > "Show the state
// panel" hide and show it (an unsaved change, not an undo step); a map
// without a States attribute shows no panel.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.LookTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class StatePanelTests
{
    private static readonly Position East = new Position(900, 500);

    // The Kingdom of Runios (west) and the Duchy of Westmarch (east), a substate drawn in Runios's colour.
    private static AttributeDefinition Realms()
    {
        return AttributeDefinition.MakeStates("at-s", "Realms", new[] { new LinkKind("lk-sub", "Substate", true) }, new[]
        {
            new PoliticalState("st-runios", "Kingdom of Runios", new MapColour(120, 170, 120), null, null),
            new PoliticalState("st-west", "Duchy of Westmarch", new MapColour(170, 140, 200), "st-runios", "lk-sub"),
        });
    }

    // Duke Aldric of House Westmarch, married to Edith; a political system and a faith.
    private static void FillWorld(MapEditor editor)
    {
        Assert.True(editor.Execute(new CreateAttributeCommand(Realms())).WasDone);
        Assert.True(editor.Execute(new AddLineageCommand(new Lineage("ln-west", "Westmarch", new MapColour(200, 60, 40)) { Label = "House" })).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-aldric", "Aldric the Old") { LineageId = "ln-west" })).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-edith", "Edith"))).WasDone);
        Assert.True(editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-aldric", "ch-edith"))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-duke", "st-west", "Duke of Westmarch") { IsHeadOfState = true })).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-aldric", "fn-duke"))).WasDone);
        AttributeDefinition system = AttributeDefinition.MakeCategory("at-system", "Political system", new[]
        {
            new CategoryChoice("cs-feudal", "Feudal monarchy", new MapColour(140, 40, 170)),
        });
        Assert.True(editor.Execute(new AddStateAttributeCommand(system)).WasDone);
        Assert.True(editor.Execute(new SetStateValueCommand("st-west", "at-system", null, AttributeValue.FromChoice("cs-feudal"))).WasDone);
        Assert.True(editor.Execute(new AddCharacterAttributeCommand(AttributeDefinition.MakeText("at-epithet", "Epithet"))).WasDone);
        Assert.True(editor.Execute(new SetCharacterValueCommand("ch-aldric", "at-epithet", null, AttributeValue.FromText("the Old"))).WasDone);
    }

    [AvaloniaFact]
    public void The_panel_shows_the_selected_provinces_state_ruler_and_chosen_attributes()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            MapView view = window.FindControl<MapView>("MapArea")!;
            StatePanel panel = window.FindControl<StatePanel>("MapStatePanel")!;

            // No States attribute yet: no panel.
            window.MakeStatePanel();
            Assert.False(panel.IsVisible);

            FillWorld(editor);
            ProvincePicker picker = new ProvincePicker(new ProvinceShapes(editor.Map));
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { picker.FindAt(East)! }, AttributeValue.FromState("st-west"))).WasDone);
            string flag = session.ImportFlag(FlagsWindowTests.CrossFlag, ".svg")!;
            Assert.True(editor.Execute(new SetStateFlagCommand("st-west", null, flag)).WasDone);
            window.ShowMapModeAt(0);  // plain provinces
            Dispatcher.UIThread.RunJobs();

            // Nothing selected: no empty card over the map.
            window.MakeStatePanel();
            Assert.False(panel.IsVisible);

            // The eastern province: Westmarch, its flag, Duke Aldric.
            session.Selection.Pressed(view.Viewport.ToScreen(East), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("st-west", panel.ShownStateId);

            // The Cartography tool takes the card off the map; the next tool brings it back.
            window.PickTool(ToolChoice.Cartography);
            window.MakeStatePanel();
            Assert.False(panel.IsVisible);
            window.PickTool(ToolChoice.Select);
            window.MakeStatePanel();
            Assert.True(panel.IsVisible);
            List<string> texts = CharactersWindowTests.Texts(panel);
            Assert.Contains("Duchy of Westmarch", texts);
            Assert.Contains("Substate of ", texts);
            Assert.Contains("RULER · DUKE OF WESTMARCH", texts);
            Assert.Contains("Aldric the Old", texts);
            Assert.Contains("House Westmarch", texts);
            Assert.Contains("married to Edith", texts);
            Assert.Contains("AO", texts);  // the badge's initials
            Assert.DoesNotContain("Political system", texts);  // not chosen yet
            Assert.Single(FlagImages(panel));

            // The "⚙" window: tick the political system and the epithet; the panel follows at once.
            Click(panel, "Settings");
            StatePanelChoicesWindow choices = Assert.IsType<StatePanelChoicesWindow>(Assert.Single(window.OwnedWindows));
            Assert.Equal(2, choices.Boxes.Count);
            long changes = editor.ChangeCount;
            choices.Boxes[0].IsChecked = true;
            choices.Boxes[1].IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "at-system", "at-epithet" }, editor.Look.StatePanelAttributes);
            Assert.True(editor.ChangeCount > changes);
            texts = CharactersWindowTests.Texts(panel);
            Assert.Contains("Political system", texts);
            Assert.Contains("Feudal monarchy", texts);
            Assert.Contains("Epithet", texts);
            Assert.Contains("the Old", texts);
            choices.Close();
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(window.CaptureRenderedFrame()!, "state-panel-0.39.0.png");

            // "Substate of Kingdom of Runios": a click on the name shows the kingdom, which has no head of state.
            Click(panel, "Kingdom of Runios");
            Assert.Equal("st-runios", panel.ShownStateId);
            Assert.Contains(CharactersWindowTests.Texts(panel), text => text.StartsWith("No head of state"));
            Assert.Contains("Top state", CharactersWindowTests.Texts(panel));
            Assert.Contains("1 state under it", CharactersWindowTests.Texts(panel));

            // A new selection forgets it (a click outside the provinces, then on the east again).
            session.Selection.Pressed(view.Viewport.ToScreen(new Position(1500, 500)), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(panel.ShownStateId);
            session.Selection.Pressed(view.Viewport.ToScreen(East), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("st-west", panel.ShownStateId);

            // The top states' map mode: the province is drawn in Runios, so the panel shows Runios.
            int top = new List<MapModeEntry>(window.MapModes).FindIndex(mode => mode.AttributeId == "at-s");
            window.ShowMapModeAt(top);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("st-runios", panel.ShownStateId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_panel_is_hidden_and_shown_again_and_opens_the_characters_window()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            MapView view = window.FindControl<MapView>("MapArea")!;
            StatePanel panel = window.FindControl<StatePanel>("MapStatePanel")!;
            FillWorld(editor);
            ProvincePicker picker = new ProvincePicker(new ProvinceShapes(editor.Map));
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { picker.FindAt(East)! }, AttributeValue.FromState("st-west"))).WasDone);
            session.Selection.Pressed(view.Viewport.ToScreen(East), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("st-west", panel.ShownStateId);

            // The western province has no state.
            session.Selection.Pressed(view.Viewport.ToScreen(new Position(300, 500)), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(panel.ShownStateId);
            Assert.Contains("In no state of Realms.", CharactersWindowTests.Texts(panel));
            session.Selection.Pressed(view.Viewport.ToScreen(East), false);
            Dispatcher.UIThread.RunJobs();

            // "Character" opens the Characters window on Aldric.
            Click(panel, "Character");
            Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows)).Close();
            Dispatcher.UIThread.RunJobs();

            // "×" hides it: saved in the look, an unsaved change.
            long changes = editor.ChangeCount;
            Click(panel, "Close");
            Assert.False(panel.IsVisible);
            Assert.False(editor.Look.ShowStatePanel);
            Assert.True(editor.ChangeCount > changes);
            Assert.False(window.FindControl<CheckBox>("StatePanelMenuCheck")!.IsChecked);

            // View > Show the state panel brings it back.
            window.FindControl<MenuItem>("StatePanelMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.True(panel.IsVisible);
            Assert.True(editor.Look.ShowStatePanel);
            Assert.Equal("st-west", panel.ShownStateId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Initials_skip_small_words()
    {
        Assert.Equal("PB", StatePanel.InitialsOf("Philip the Bold"));
        Assert.Equal("A", StatePanel.InitialsOf("Aldric"));
        Assert.Equal("E", StatePanel.InitialsOf("edith"));
        Assert.Equal("?", StatePanel.InitialsOf("(no name)"));
        Assert.Equal("?", StatePanel.InitialsOf("  "));
    }

    // Clicks the first button of the panel whose content is that text, then lets the window catch up.
    private static void Click(Control root, string text)
    {
        foreach (ILogical item in root.GetLogicalDescendants())
        {
            if (item is Button button && ButtonWords.Of(button) == text)
            {
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                return;
            }
        }

        Assert.Fail("No button '" + text + "'.");
    }

    // Every picture control showing an SVG flag.
    private static List<Image> FlagImages(Control root)
    {
        List<Image> found = new List<Image>();
        foreach (ILogical item in root.GetLogicalDescendants())
        {
            if (item is Image image && image.Source is Avalonia.Media.DrawingImage)
            {
                found.Add(image);
            }
        }

        return found;
    }
}
