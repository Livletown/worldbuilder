// StateAttributesTests.cs
//
// WHAT: state attributes in the real windows (format 1.18): the States
// window sets a dated value from its "Set a value" row, marks the value in
// force at the date shown, and "Remove" takes it away (one undo step
// each); a wrong start number is refused with a message. The state
// attribute's map mode appears and colours a province in its state's
// value. Window-free: the map mode list (hidden attributes, the tag
// filter), the region's name and the export's legend.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class StateAttributesTests
{
    private const string SystemMode = "state-value:at-system";
    private static readonly MapColour Monarchy = new MapColour(140, 40, 170);
    private static readonly Position East = new Position(900, 500);
    private static readonly Position West = new Position(300, 500);

    private static AttributeDefinition PoliticalSystem()
    {
        return AttributeDefinition.MakeCategory("at-system", "Political system", new[]
        {
            new CategoryChoice("cs-monarchy", "Monarchy", Monarchy),
            new CategoryChoice("cs-republic", "Republic", new MapColour(60, 160, 70)),
        }).WithLabels(new[] { "laws" }, false);
    }

    private static AttributeDefinition OneState()
    {
        return AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Runios", new MapColour(1, 2, 3), null, null) });
    }

    [AvaloniaFact]
    public void The_states_window_sets_and_removes_dated_values()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1400", "Year 1400", 1400)));
            editor.ShowDate("dt-1400");
            Assert.True(editor.Execute(new CreateAttributeCommand(OneState())).WasDone);
            _ = StatesWindow.ShowAsync(window, session, "at-s", new List<string>(), "st-a", message => { });
            Dispatcher.UIThread.RunJobs();
            Window states = Assert.Single(window.OwnedWindows);
            Assert.Contains("New state attribute...", StatesPanelTestsAccess.ButtonTexts(states));
            Assert.DoesNotContain("Set value", StatesPanelTestsAccess.ButtonTexts(states));

            // An attribute made (the dialog is a window of its own: its command is used here), then the window reopened.
            Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
            states.Close();
            Dispatcher.UIThread.RunJobs();
            _ = StatesWindow.ShowAsync(window, session, "at-s", new List<string>(), "st-a", message => { });
            Dispatcher.UIThread.RunJobs();
            states = Assert.Single(window.OwnedWindows);
            Assert.Contains("Remove 'Political system'", StatesPanelTestsAccess.ButtonTexts(states));
            Assert.Contains("Change 'Political system'...", StatesPanelTestsAccess.ButtonTexts(states));

            // A wrong start is refused; "1300" with the first choice (Monarchy) is set.
            TextBox from = CharactersWindowTests.FindBox(states, "from (empty: start)");
            from.Text = "soon";
            CharactersWindowTests.Press(states, "Set value");
            Assert.Contains(CharactersWindowTests.Texts(states), text => text.StartsWith("'soon' is not a number"));
            Assert.Empty(editor.Characters.StateValues);
            from = CharactersWindowTests.FindBox(states, "from (empty: start)");
            from.Text = "1300";
            CharactersWindowTests.Press(states, "Set value");
            Assert.Equal("cs-monarchy", editor.Characters.StateValueAt("st-a", "at-system", 1300)!.ChoiceId);
            Assert.Contains("Political system from 1300: Monarchy (at the date shown)", CharactersWindowTests.Texts(states));

            // "Remove" takes it away; the editor's undo brings it back.
            CharactersWindowTests.Press(states, "Remove");
            Assert.Empty(editor.Characters.StateValues);
            Assert.Equal("Clear state value", editor.Undo());
            Assert.Single(editor.Characters.StateValues);
            states.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_state_attribute_map_mode_colours_a_province()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            MapView view = window.FindControl<MapView>("MapArea")!;
            string east = new ProvincePicker(new ProvinceShapes(editor.Map)).FindAt(East)!;
            Assert.True(editor.Execute(new CreateAttributeCommand(OneState())).WasDone);
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { east }, AttributeValue.FromState("st-a"))).WasDone);
            Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
            Assert.True(editor.Execute(new SetStateValueCommand("st-a", "at-system", null, AttributeValue.FromChoice("cs-monarchy"))).WasDone);
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(window.MapModes, mode => mode.LevelId == SystemMode && mode.Name == "Realms: Political system (top states)");
            window.ShowMapMode("at-s", SystemMode);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(Color.FromRgb(Monarchy.Red, Monarchy.Green, Monarchy.Blue), GroupPanelTests.PixelAt(window, view, East)));
            Assert.True(MapImages.Near(AttributeColouring.NoValueColour, GroupPanelTests.PixelAt(window, view, West)));

            // Removing the attribute: the mode goes.
            Assert.True(editor.Execute(new RemoveStateAttributeCommand("at-system")).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(window.MapModes, mode => mode.LevelId == SystemMode);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void The_map_mode_list_follows_hidden_and_tags()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(OneState());
        CharacterBook people = CharacterBook.Empty.WithStateAttribute(PoliticalSystem())
            .WithStateAttribute(AttributeDefinition.MakeText("at-motto", "Motto").WithLabels(new string[0], true));
        Assert.Equal(new[] { "Provinces", "Realms: top states", "Realms: Political system (top states)" },
            MapModeList.Build(book, false, null, null, people).ConvertAll(mode => mode.Name));
        Assert.Contains("Realms: Motto (top states)", MapModeList.Build(book, true, null, null, people).ConvertAll(mode => mode.Name));

        // The tag "laws": Realms has no tag, but its Political system does.
        Assert.Equal(new[] { "Provinces", "Realms: Political system (top states)" }, MapModeList.Build(book, true, "laws", null, people).ConvertAll(mode => mode.Name));
    }

    [Fact]
    public void Nested_states_give_one_mode_per_level_and_a_lost_level_falls_back_to_the_top()
    {
        AttributeDefinition nested = AttributeDefinition.MakeStates("at-s", "Realms", new[] { new LinkKind("lk-sub", "Substate", true) },
            new[]
            {
                new PoliticalState("st-a", "Runios", new MapColour(1, 2, 3), null, null),
                new PoliticalState("st-b", "Duchy", new MapColour(4, 5, 6), "st-a", "lk-sub"),
            });
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(nested);
        CharacterBook people = CharacterBook.Empty.WithStateAttribute(PoliticalSystem());
        List<MapModeEntry> modes = MapModeList.Build(book, true, null, null, people);
        Assert.Equal(new[] { "Provinces", "Realms: top states", "Realms: 1 level down", "Realms: Political system (top states)",
            "Realms: Political system (1 level down)" }, modes.ConvertAll(mode => mode.Name));
        Assert.Equal(new[] { "Provinces", "Realms: Political system (top states)", "Realms: Political system (2 levels down)" },
            MapModeList.Build(book, true, "laws", id => 2, people).ConvertAll(mode => mode.Name).FindAll(name => name != "Realms: Political system (1 level down)"));

        // A saved level that is gone (here level 3) falls back to the attribute's top-level mode.
        Assert.Equal(4, MapModeList.PositionOf(modes, "at-s", "state-value:1:at-system"));
        Assert.Equal(3, MapModeList.PositionOf(modes, "at-s", "state-value:3:at-system"));
        Assert.Equal(1, MapModeList.PositionOf(modes, "at-s", "depth-7"));
    }

    [Fact]
    public void Regions_and_the_export_name_the_value()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new[] { new Position(0, 0), new Position(100, 0), new Position(100, 100), new Position(0, 100), new Position(0, 0) }, 2));
        string provinceId = editor.Map.Provinces[0].Id;
        Assert.True(editor.Execute(new CreateAttributeCommand(OneState())).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { provinceId }, AttributeValue.FromState("st-a"))).WasDone);
        Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
        Assert.True(editor.Execute(new SetStateValueCommand("st-a", "at-system", null, AttributeValue.FromChoice("cs-monarchy"))).WasDone);

        FunctionColouring colouring = new FunctionColouring(() => editor.Attributes, () => editor.Characters, () => null, "at-s", SystemMode);
        Assert.Equal("Monarchy", colouring.NameOfRegion(colouring.RegionKeyOf(provinceId)!, editor.Map));

        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-s", SystemMode)
        {
            Characters = editor.Characters,
        };
        Assert.Equal(Color.FromRgb(Monarchy.Red, Monarchy.Green, Monarchy.Blue), scene.ColouringAt(null).ColourOf(editor.Map.Provinces[0]));
        MapLegend legend = scene.LegendAt(null);
        Assert.Equal("Realms: Political system (top states)", legend.Title);
        Assert.Equal("Monarchy", legend.Entries[0].Label);
    }
}
