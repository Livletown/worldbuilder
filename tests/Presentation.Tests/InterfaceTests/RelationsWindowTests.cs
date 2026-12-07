// RelationsWindowTests.cs
//
// WHAT: relations between states in the real windows (format 1.19): the
// States window makes a kind, adds a relation with another state, creates
// a league, refuses a second stay at once and lets the state leave (each
// one undo step); the relations map mode, opened by the window's button,
// colours the chosen state and its partner, and a click on another
// province chooses that province's state. Window-free: the names written
// on the map and the export's colours and legend.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class RelationsWindowTests
{
    private static readonly MapColour Blue = new MapColour(30, 136, 229);
    private static readonly Position East = new Position(900, 500);
    private static readonly Position West = new Position(300, 500);

    private static AttributeDefinition TwoStates()
    {
        return AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0], new[]
        {
            new PoliticalState("st-a", "Runios", new MapColour(1, 2, 3), null, null),
            new PoliticalState("st-b", "Westmarch", new MapColour(4, 5, 6), null, null),
        });
    }

    [AvaloniaFact]
    public void The_states_window_makes_kinds_relations_and_leagues()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            Assert.True(editor.Execute(new CreateAttributeCommand(TwoStates())).WasDone);
            _ = StatesWindow.ShowAsync(window, session, "at-s", new List<string>(), "st-a", message => { });
            Dispatcher.UIThread.RunJobs();
            Window states = Assert.Single(window.OwnedWindows);
            Assert.Contains(CharactersWindowTests.Texts(states), text => text.StartsWith("No kind of relation yet."));

            // A kind.
            CharactersWindowTests.FindBox(states, "Name, for example Alliance").Text = "Alliance";
            CharactersWindowTests.Press(states, "Add kind");
            RelationKind kind = Assert.Single(editor.Characters.RelationKinds);
            Assert.Equal("Alliance", kind.Name);

            // A relation with Westmarch from 1200; a wrong number first.
            ComboBox partner = FindCombo(states, "(choose a state)");
            partner.SelectedIndex = 0;
            CharactersWindowTests.FindBox(states, "from (empty: unknown)").Text = "soon";
            CharactersWindowTests.Press(states, "Add relation");
            Assert.Contains(CharactersWindowTests.Texts(states), text => text.StartsWith("'soon' in \"from\" is not a number"));
            Assert.Empty(editor.Characters.Relations);
            partner = FindCombo(states, "(choose a state)");
            partner.SelectedIndex = 0;
            CharactersWindowTests.FindBox(states, "from (empty: unknown)").Text = "1200";
            CharactersWindowTests.Press(states, "Add relation");
            StateRelation relation = Assert.Single(editor.Characters.Relations);
            Assert.Equal("st-b", relation.PartnerOf("st-a"));
            Assert.Contains("Alliance with Westmarch, from 1200", CharactersWindowTests.Texts(states));

            // A league with Runios as first member; joining again at once is refused; leaving in 1300.
            CharactersWindowTests.FindBox(states, "New league's name").Text = "Rhone";
            CharactersWindowTests.Press(states, "Create league");
            League league = Assert.Single(editor.Characters.Leagues);
            Assert.Equal("Rhone", league.Name);
            Assert.Equal("st-a", Assert.Single(league.Members).StateId);
            Assert.DoesNotContain("Join", StatesPanelTestsAccess.ButtonTexts(states));  // still a member: nothing to join
            CharactersWindowTests.FindBox(states, "leaves at").Text = "1300";
            CharactersWindowTests.Press(states, "Leave");
            Assert.Equal(1300, Assert.Single(editor.Characters.Leagues[0].Members).Span.End);

            // Joining again from 1250 overlaps the first stay: refused; from 1300 it is a second stay.
            FindCombo(states, "(choose a league)").SelectedIndex = 0;
            CharactersWindowTests.FindBox(states, "joins at (empty: unknown)").Text = "1250";
            CharactersWindowTests.Press(states, "Join");
            Assert.Contains(CharactersWindowTests.Texts(states), text => text.Contains("is a member twice at once"));
            FindCombo(states, "(choose a league)").SelectedIndex = 0;
            CharactersWindowTests.FindBox(states, "joins at (empty: unknown)").Text = "1300";
            CharactersWindowTests.Press(states, "Join");
            Assert.Equal(2, editor.Characters.Leagues[0].Members.Count);
            Assert.Equal("Join league", editor.Undo());
            Assert.Equal("Leave league", editor.Undo());
            Assert.Null(editor.Characters.Leagues[0].Members[0].Span.End);
            states.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_relations_map_mode_colours_the_chosen_state_and_its_partner()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            MapView view = window.FindControl<MapView>("MapArea")!;
            ProvincePicker picker = new ProvincePicker(new ProvinceShapes(editor.Map));
            string east = picker.FindAt(East)!;
            string west = picker.FindAt(West)!;
            Assert.True(editor.Execute(new CreateAttributeCommand(TwoStates())).WasDone);
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { east }, AttributeValue.FromState("st-a"))).WasDone);
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { west }, AttributeValue.FromState("st-b"))).WasDone);
            Assert.True(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-ally", "Alliance", Blue))).WasDone);
            Assert.True(editor.Execute(new AddStateRelationCommand(new StateRelation("rl-1", "rk-ally", "st-a", "st-b"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(window.MapModes, mode => mode.LevelId == "relations" && mode.Name == "Realms: relations (click a state)");

            // The States window's button chooses Runios.
            session.ShowRelationsOf("at-s", "st-a");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("relations", window.ShownLevelId);
            Assert.Equal("relations:st-a", window.ShownModeKey);
            MapColour focus = FunctionMapModes.FocusColour;
            Assert.True(MapImages.Near(Color.FromRgb(focus.Red, focus.Green, focus.Blue), GroupPanelTests.PixelAt(window, view, East)));
            Assert.True(MapImages.Near(Color.FromRgb(Blue.Red, Blue.Green, Blue.Blue), GroupPanelTests.PixelAt(window, view, West)));

            // Selecting the western province chooses Westmarch.
            session.Selection.Pressed(view.Viewport.ToScreen(West), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("st-b", window.RelationsFocusStateId);
            Assert.True(MapImages.Near(Color.FromRgb(focus.Red, focus.Green, focus.Blue), GroupPanelTests.PixelAt(window, view, West)));
            Assert.True(MapImages.Near(Color.FromRgb(Blue.Red, Blue.Green, Blue.Blue), GroupPanelTests.PixelAt(window, view, East)));

            // A chosen state that no longer exists counts as nobody chosen.
            session.ShowRelationsOf("at-s", "st-gone");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("relations", window.ShownModeKey);
            Assert.True(MapImages.Near(AttributeColouring.NoValueColour, GroupPanelTests.PixelAt(window, view, East)));

            // Removing the only relation: the mode goes, another is shown.
            Assert.True(editor.Execute(new RemoveStateRelationCommand("rl-1")).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(window.MapModes, mode => mode.LevelId == "relations");
            Assert.NotEqual("relations", window.ShownLevelId);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Regions_and_the_export_name_the_partners()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new[] { new Position(0, 0), new Position(100, 0), new Position(100, 100), new Position(0, 100), new Position(0, 0) }, 2));
        string provinceId = editor.Map.Provinces[0].Id;
        Assert.True(editor.Execute(new CreateAttributeCommand(TwoStates())).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { provinceId }, AttributeValue.FromState("st-b"))).WasDone);
        Assert.True(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-ally", "Alliance", Blue))).WasDone);
        Assert.True(editor.Execute(new AddStateRelationCommand(new StateRelation("rl-1", "rk-ally", "st-a", "st-b"))).WasDone);
        Assert.True(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-union", "Personal union", new MapColour(0, 0, 0)))).WasDone);
        Assert.True(editor.Execute(new AddStateRelationCommand(new StateRelation("rl-2", "rk-union", "st-a", "st-b"))).WasDone);

        // Two ties: stripes, but the region is named once after the partner.
        FunctionColouring colouring = new FunctionColouring(() => editor.Attributes, () => editor.Characters, () => null, "at-s", "relations:st-a");
        Assert.Equal("Westmarch", colouring.NameOfRegion(colouring.RegionKeyOf(provinceId)!, editor.Map));
        Assert.Equal(2, colouring.StripesOf(editor.Map.Provinces[0])!.Count);
        Assert.Equal(new FunctionColouring(() => editor.Attributes, () => editor.Characters, () => null, "at-s", "relations").ModeKey, colouring.ModeKey);

        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-s", "relations:st-a")
        {
            Characters = editor.Characters,
        };
        Assert.Equal(Color.FromRgb(Blue.Red, Blue.Green, Blue.Blue), scene.ColouringAt(null).ColourOf(editor.Map.Provinces[0]));
        MapLegend legend = scene.LegendAt(null);
        Assert.Equal("Realms: relations of Runios", legend.Title);
        Assert.Equal("Westmarch: Alliance", legend.Entries[0].Label);
        Assert.Equal("Westmarch: Personal union", legend.Entries[1].Label);
    }

    // The first list whose items start with this text.
    private static ComboBox FindCombo(Control root, string firstItemOrPlaceholder)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is ComboBox box && (box.PlaceholderText == firstItemOrPlaceholder
                || (box.ItemsSource is List<string> items && items.Count > 0 && items[0] == firstItemOrPlaceholder)))
            {
                return box;
            }
        }

        throw new Xunit.Sdk.XunitException("No list '" + firstItemOrPlaceholder + "'.");
    }
}
