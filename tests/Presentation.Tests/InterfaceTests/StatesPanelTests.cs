// StatesPanelTests.cs
//
// WHAT: states in the real main window (format 1.12): creating a States
// attribute shows its "top states" map mode; the side panel puts selected
// provinces in a new state; linking one state under another adds the map
// mode "1 level down" and colours the map by the state above, unless the
// kind of link keeps the lower state's own colour (a vassal). Also the
// window-free parts: the map mode list, the side panel's words, the link
// history, and the attribute window's draft for States; the States window
// opens on a state and removes it; hidden states stay out of the Paint list.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.LookTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class StatesPanelTests
{
    private static readonly Position West = new Position(300, 500);
    private static readonly Position East = new Position(900, 500);
    private static readonly Color FirstPalette = Color.FromRgb(0x3A, 0x7B, 0xD5);
    private static readonly Color SecondPalette = Color.FromRgb(0xD5, 0x53, 0x3A);

    [AvaloniaFact]
    public void Provinces_go_in_new_states_and_links_colour_the_map_by_level()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "States", Kind = AttributeKind.States };
            LinkKindDraft substate = draft.AddLinkKind();
            substate.Name = "Substate";
            LinkKindDraft vassal = draft.AddLinkKind();
            vassal.Name = "Vassal";
            vassal.Colouring = LinkColouring.OwnColour;

            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.Equal(StateLevels.KeyOf(0), window.ShownLevelId);
            Assert.Null(window.ShownGroupLevelId);

            // West in a new state Burgundy, East in a new state France.
            Click(session, view, West);
            Assert.True(panel.PlaceSelectionInNewState(draft.Id, "Burgundy")!.WasDone);
            Click(session, view, East);
            Assert.True(panel.PlaceSelectionInNewState(draft.Id, "France")!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(FirstPalette, GroupPanelTests.PixelAt(window, view, West)));
            Assert.True(MapImages.Near(SecondPalette, GroupPanelTests.PixelAt(window, view, East)));
            AttributeDefinition states = session.Editor.Attributes.Find(draft.Id)!;
            string burgundy = states.States[0].Id;
            string france = states.States[1].Id;

            // Burgundy a substate of France: the top level shows France on both
            // sides, and a mode "1 level down" appears, showing Burgundy.
            Assert.True(session.Editor.Execute(new SetStateLinkCommand(draft.Id, burgundy, france, substate.Id, null)).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(window.MapModes, mode => mode.LevelId == StateLevels.KeyOf(1) && mode.Name == "States: 1 level down");
            Assert.True(MapImages.Near(SecondPalette, GroupPanelTests.PixelAt(window, view, West)));
            window.ShowMapMode(draft.Id, StateLevels.KeyOf(1));
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(FirstPalette, GroupPanelTests.PixelAt(window, view, West)));

            // A vassal keeps its own colour on the top level.
            window.ShowMapMode(draft.Id, StateLevels.KeyOf(0));
            Assert.True(session.Editor.Execute(new SetStateLinkCommand(draft.Id, burgundy, france, vassal.Id, null)).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(FirstPalette, GroupPanelTests.PixelAt(window, view, West)));

            // The attribute window's two choices about vassals (format 1.33):
            // a shade of France's colour, and France in its name.
            AttributeDraft edited = AttributeDraft.From(session.Editor.Attributes.Find(draft.Id)!);
            Assert.Equal(LinkColouring.OwnColour, edited.LinkKinds[1].Colouring);
            edited.LinkKinds[1].Colouring = LinkColouring.UpperShade;
            edited.LinkKinds[1].NamedWithUpper = true;
            Assert.True(session.Editor.Execute(new ChangeAttributeCommand(edited.Build(session.Editor.Attributes.Find(draft.Id)))).WasDone);
            Dispatcher.UIThread.RunJobs();
            MapColour shade = StateColours.Shade(new MapColour(SecondPalette.R, SecondPalette.G, SecondPalette.B), 0);
            Assert.True(MapImages.Near(Color.FromRgb(shade.Red, shade.Green, shade.Blue), GroupPanelTests.PixelAt(window, view, West)));
            Assert.True(AttributeDraft.From(session.Editor.Attributes.Find(draft.Id)!).LinkKinds[1].NamedWithUpper);

            // The panel says where West's state lies.
            Click(session, view, West);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("Burgundy, a vassal of France", PanelTexts(panel));

            // The States window opens on Burgundy, with its links through history;
            // "Remove state" there removes it (one undo step).
            _ = StatesWindow.ShowAsync(window, session, draft.Id, burgundy, message => { });
            Dispatcher.UIThread.RunJobs();
            Window statesWindow = Assert.Single(window.OwnedWindows);
            Assert.Contains("At the start: vassal of France", PanelTexts(statesWindow));
            Assert.Contains("Put the selected provinces in it (1)", ButtonTexts(statesWindow));
            Press(statesWindow, "Remove state");
            Assert.Null(session.Editor.Attributes.Find(draft.Id)!.FindState(burgundy));
            Assert.Equal(france, session.Editor.Attributes.ValueOf(draft.Id, session.Editor.Map.FindProvinceAt(West)!)!.ChoiceId);
            statesWindow.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void The_map_mode_list_has_one_mode_per_level_of_any_date()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Realms());
        List<MapModeEntry> modes = MapModeList.Build(book);
        Assert.Equal(new[] { "Provinces", "States: top states", "States: 1 level down" }, modes.ConvertAll(mode => mode.Name));

        // A later date reaching deeper adds a mode, whatever the date shown.
        List<MapModeEntry> deeper = MapModeList.Build(book, true, null, id => 3);
        Assert.Equal(5, deeper.Count);
        Assert.Equal("States: 3 levels down", deeper[4].Name);
        Assert.Equal(1, MapModeList.PositionOf(modes, "at-states", StateLevels.KeyOf(7)));
    }

    [Fact]
    public void The_lists_say_where_a_state_lies_and_its_links_through_history()
    {
        AttributeDefinition realms = Realms();
        Assert.Equal("Burgundy, a vassal of France", StateListing.PlaceInWords(realms, "st-burgundy"));
        Assert.Equal("France", StateListing.PlaceInWords(realms, "st-france"));
        List<GroupRow> rows = StateListing.RowsOf(realms);
        Assert.Equal("France (Vassal)", rows.Find(row => row.Id == "st-burgundy")!.LargerName);
        Assert.Equal(3, StateListing.ShortList(realms, null, false).Count);

        PoliticalState burgundy = realms.FindState("st-burgundy")!.WithLinkChanges(new[]
        {
            new StateLinkChange("dt-1600", null, null), new StateLinkChange("dt-1477", "st-france", "lk-sub"),
        });
        AttributeDefinition dated = realms.WithStates(realms.LinkKinds, new[] { realms.States[0], burgundy, realms.States[2] });
        Timeline timeline = Timeline.From(new[] { new HistoryDate("dt-1477", "Year 1477", 1477), new HistoryDate("dt-1600", "Year 1600", 1600) });
        List<StateLinkLine> lines = StateListing.LinkHistory(dated, timeline, "st-burgundy");
        Assert.Equal(new[]
        {
            "At the start: vassal of France",
            "From Year 1477: substate of France",
            "From Year 1600: under no state (independent)",
        }, lines.ConvertAll(line => line.Text));
        Assert.Null(lines[0].DateId);
        Assert.Equal("dt-1477", lines[1].DateId);
    }

    [Fact]
    public void The_attribute_window_keeps_the_states_and_drops_links_of_removed_kinds()
    {
        AttributeDraft draft = AttributeDraft.From(Realms());
        Assert.Equal(2, draft.LinkKinds.Count);
        draft.LinkKinds[1].Name = " ";
        Assert.Contains("kind of link 2", draft.FindProblem());

        // Removing "Vassal": Burgundy then lies under no state; the states stay.
        draft.LinkKinds.RemoveAt(1);
        AttributeDefinition built = draft.Build(Realms());
        Assert.Equal(3, built.States.Count);
        Assert.Null(built.FindState("st-burgundy")!.UpperId);
        Assert.Single(built.LinkKinds);
    }

    // France (top); Burgundy, a vassal of France; Savoy (top).
    private static AttributeDefinition Realms()
    {
        return AttributeDefinition.MakeStates("at-states", "States",
            new[] { new LinkKind("lk-sub", "Substate", true), new LinkKind("lk-vassal", "Vassal", false) },
            new[]
            {
                new PoliticalState("st-france", "France", new MapColour(0, 0, 200), null, null),
                new PoliticalState("st-burgundy", "Burgundy", new MapColour(200, 0, 0), "st-france", "lk-vassal"),
                new PoliticalState("st-savoy", "Savoy", new MapColour(0, 150, 0), null, null),
            });
    }

    private static void Click(EditingSession session, MapView view, Position mapPoint)
    {
        session.Selection.Pressed(view.Viewport.ToScreen(mapPoint), false);
        Dispatcher.UIThread.RunJobs();
    }

    private static List<string> ButtonTexts(Control root)
    {
        List<string> texts = new List<string>();
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is Button button && ButtonWords.Of(button) is string text)
            {
                texts.Add(text);
            }
        }

        return texts;
    }

    private static void Press(Control root, string buttonText)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is Button button && ButtonWords.Of(button) == buttonText)
            {
                button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                return;
            }
        }

        throw new Xunit.Sdk.XunitException("No button '" + buttonText + "'.");
    }

    private static List<string> PanelTexts(Control panel)
    {
        List<string> texts = new List<string>();
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(panel))
        {
            if (item is TextBlock block && block.Text != null)
            {
                texts.Add(block.Text);
            }
        }

        return texts;
    }

    [Fact]
    public void Hidden_states_are_left_out_of_picked_lists_unless_in_use()
    {
        AttributeDefinition realms = AttributeDefinition.MakeStates("at-s", "States", new[] { new LinkKind("lk-sub", "Substate", true) },
            new[]
            {
                new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null),
                new PoliticalState("st-b", "Bern", new MapColour(4, 5, 6), null, null).WithLabels(new string[0], true),
            });
        Assert.Equal(3, ValueChoices.PickedValues(realms).Count);  // (none), Arles, Bern
        Assert.Equal(2, ValueChoices.PickedValues(realms, showHidden: false).Count);
        Assert.Equal(3, ValueChoices.PickedValues(realms, false, AttributeValue.FromState("st-b")).Count);
    }
}
