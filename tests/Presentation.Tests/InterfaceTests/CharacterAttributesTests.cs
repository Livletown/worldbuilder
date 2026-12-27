// CharacterAttributesTests.cs
//
// WHAT: character attributes in the real windows (format 1.16): the
// Characters window sets a dated value from its "Set a value" row, marks
// the value in force at the date shown, and "Remove" takes it away (one
// undo step each); a wrong start number is refused with a message. The
// "Rulers' <attribute>" map mode appears and colours a state in its
// ruler's value. Window-free: the map mode list (hidden attributes, the
// tag filter), the region's name and the export's legend.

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

public sealed class CharacterAttributesTests
{
    private const string FaithMode = "ruler-value:at-faith";
    private static readonly MapColour Pagan = new MapColour(120, 80, 40);
    private static readonly Position East = new Position(900, 500);
    private static readonly Position West = new Position(300, 500);

    private static AttributeDefinition Faith()
    {
        return AttributeDefinition.MakeCategory("at-faith", "Faith", new[]
        {
            new CategoryChoice("cf-pagan", "Pagan", Pagan),
            new CategoryChoice("cf-sun", "Sun Church", new MapColour(250, 200, 40)),
        }).WithLabels(new[] { "religion" }, false);
    }

    [AvaloniaFact]
    public void The_characters_window_sets_and_removes_dated_values()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1100", "Year 1100", 1100)));
            editor.ShowDate("dt-1100");
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            _ = CharactersWindow.ShowAsync(window, session, "ch-robert", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            Assert.Contains("New attribute...", StatesPanelTestsAccess.ButtonTexts(characters));
            Assert.DoesNotContain("Set", StatesPanelTestsAccess.ButtonTexts(characters));

            // An attribute made (the dialog is a window of its own: its command is used here), then the window reopened.
            Assert.True(editor.Execute(new AddCharacterAttributeCommand(Faith())).WasDone);
            characters.Close();
            Dispatcher.UIThread.RunJobs();
            _ = CharactersWindow.ShowAsync(window, session, "ch-robert", message => { });
            Dispatcher.UIThread.RunJobs();
            characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            Assert.Contains("Remove 'Faith'", StatesPanelTestsAccess.ButtonTexts(characters));
            Assert.Contains("Change 'Faith'...", StatesPanelTestsAccess.ButtonTexts(characters));

            // A wrong start is refused; "1080" with the first choice (Pagan) is set.
            TextBox from = CharactersWindowTests.FindBoxBeside(characters, "from", "Set");
            from.Text = "soon";
            CharactersWindowTests.Press(characters, "Set");
            Assert.Contains(CharactersWindowTests.Texts(characters), text => text.StartsWith("'soon' is not a number"));
            Assert.Empty(editor.Characters.Find("ch-robert")!.Values);
            from = CharactersWindowTests.FindBoxBeside(characters, "from", "Set");
            from.Text = "1080";
            CharactersWindowTests.Press(characters, "Set");
            Assert.Equal("cf-pagan", editor.Characters.Find("ch-robert")!.ValueAt("at-faith", 1080)!.ChoiceId);
            Assert.Contains("Faith from 1080: Pagan (at the date shown)", CharactersWindowTests.Texts(characters));

            // "Remove" takes it away; Ctrl+Z (here: the editor's undo) brings it back.
            CharactersWindowTests.Press(characters, "Remove");
            Assert.Empty(editor.Characters.Find("ch-robert")!.Values);
            Assert.Equal("Clear character value", editor.Undo());
            Assert.Single(editor.Characters.Find("ch-robert")!.Values);
            characters.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_rulers_faith_map_mode_colours_a_state()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            MapView view = window.FindControl<MapView>("MapArea")!;
            string east = new ProvincePicker(new ProvinceShapes(editor.Map)).FindAt(East)!;
            Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
                new[] { new PoliticalState("st-a", "A", new MapColour(1, 2, 3), null, null) }))).WasDone);
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { east }, AttributeValue.FromState("st-a"))).WasDone);
            Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-1", "Ann"))).WasDone);
            Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-1", "st-a", "Queen") { IsHeadOfState = true })).WasDone);
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-1", "fn-1"))).WasDone);
            Assert.True(editor.Execute(new AddCharacterAttributeCommand(Faith())).WasDone);
            Assert.True(editor.Execute(new SetCharacterValueCommand("ch-1", "at-faith", null, AttributeValue.FromChoice("cf-pagan"))).WasDone);
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(window.MapModes, mode => mode.LevelId == FaithMode && mode.Name == "States: rulers' Faith");
            window.ShowMapMode("at-s", FaithMode);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(Color.FromRgb(Pagan.Red, Pagan.Green, Pagan.Blue), GroupPanelTests.PixelAt(window, view, East)));
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, GroupPanelTests.PixelAt(window, view, West)));

            // Removing the attribute: the mode goes.
            Assert.True(editor.Execute(new RemoveCharacterAttributeCommand("at-faith")).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(window.MapModes, mode => mode.LevelId == FaithMode);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void The_map_mode_list_follows_hidden_and_tags()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0],
            new[] { new PoliticalState("st-a", "A", new MapColour(1, 2, 3), null, null) }));
        CharacterBook people = CharacterBook.Empty.WithFunction(new StateFunction("fn-1", "st-a", "King") { IsHeadOfState = true })
            .WithCharacterAttribute(Faith())
            .WithCharacterAttribute(AttributeDefinition.MakeText("at-motto", "Motto").WithLabels(new string[0], true));
        Assert.Equal(new[] { "Provinces", "Realms: top states", "Realms: rulers", "Realms: rulers' dynasties", "Realms: rulers' Faith" },
            MapModeList.Build(book, false, null, null, people).ConvertAll(mode => mode.Name));
        Assert.Contains("Realms: rulers' Motto", MapModeList.Build(book, true, null, null, people).ConvertAll(mode => mode.Name));

        // The tag "religion": Realms has no tag, but its rulers' Faith does.
        Assert.Equal(new[] { "Provinces", "Realms: rulers' Faith" }, MapModeList.Build(book, true, "religion", null, people).ConvertAll(mode => mode.Name));
    }

    [Fact]
    public void Regions_and_the_export_name_the_value()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new[] { new Position(0, 0), new Position(100, 0), new Position(100, 100), new Position(0, 100), new Position(0, 0) }, 2));
        string provinceId = editor.Map.Provinces[0].Id;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "A", new MapColour(1, 2, 3), null, null) }))).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { provinceId }, AttributeValue.FromState("st-a"))).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-1", "Ann"))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-1", "st-a", "Queen") { IsHeadOfState = true })).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-1", "fn-1"))).WasDone);
        Assert.True(editor.Execute(new AddCharacterAttributeCommand(Faith())).WasDone);
        Assert.True(editor.Execute(new SetCharacterValueCommand("ch-1", "at-faith", null, AttributeValue.FromChoice("cf-pagan"))).WasDone);

        FunctionColouring colouring = new FunctionColouring(() => editor.Attributes, () => editor.Characters, () => null, "at-s", FaithMode);
        Assert.Equal("Pagan", colouring.NameOfRegion(colouring.RegionKeyOf(provinceId)!, editor.Map, StateNameStyle.Default));

        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-s", FaithMode)
        {
            Characters = editor.Characters,
        };
        Assert.Equal(Color.FromRgb(Pagan.Red, Pagan.Green, Pagan.Blue), scene.ColouringAt(null).ColourOf(editor.Map.Provinces[0]));
        MapLegend legend = scene.LegendAt(null);
        Assert.Equal("States: rulers' Faith", legend.Title);
        Assert.Equal("Pagan", legend.Entries[0].Label);
    }
}
