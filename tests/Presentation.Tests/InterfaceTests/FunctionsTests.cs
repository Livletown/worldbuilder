// FunctionsTests.cs
//
// WHAT: functions of states in the real windows (format 1.15): the States
// window adds a function (the first one is head of state) and sums it
// up; its "Functions..." button opens the Functions window with the
// holders; the "Rulers" map mode appears and colours a state in its
// ruler's colour, the other state stays grey; the side panel names the
// ruler. Window-free: co-rulers give stripes and one region named after
// both; the export colours and legend match the screen.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.LookTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FunctionsTests
{
    private static readonly Position West = new Position(300, 500);
    private static readonly Position East = new Position(900, 500);

    [AvaloniaFact]
    public void A_function_added_in_the_states_window_rules_its_state_on_the_rulers_map_mode()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "States", Kind = AttributeKind.States };
            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Click(session, view, West);
            Assert.True(panel.PlaceSelectionInNewState(draft.Id, "Burgundy")!.WasDone);
            Click(session, view, East);
            Assert.True(panel.PlaceSelectionInNewState(draft.Id, "France")!.WasDone);
            string france = editor.Attributes.Find(draft.Id)!.States[1].Id;
            Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(window.MapModes, mode => mode.LevelId == FunctionMapModes.RulersKey);

            // In the States window, on France: "King of France" becomes its head of state.
            _ = StatesWindow.ShowAsync(window, session, draft.Id, france, message => { });
            Dispatcher.UIThread.RunJobs();
            Window statesWindow = Assert.Single(window.OwnedWindows);
            TextBox newBox = CharactersWindowTests.FindBox(statesWindow, "New office: type a name, Enter");
            newBox.Text = "King of France";
            newBox.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            Dispatcher.UIThread.RunJobs();
            StateFunction king = Assert.Single(editor.Characters.FunctionsOf(france));
            Assert.True(king.IsHeadOfState);
            Assert.Equal("King of France", king.Name);

            // Robert holds it (the chooser is a dialog of its own: the command it runs is used here).
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-robert", king.Id))).WasDone);
            statesWindow.Close();
            Dispatcher.UIThread.RunJobs();
            _ = StatesWindow.ShowAsync(window, session, draft.Id, france, message => { });
            Dispatcher.UIThread.RunJobs();
            statesWindow = Assert.Single(window.OwnedWindows);
            Assert.Contains(StatesPanelTestsAccess.Texts(statesWindow), text => text.StartsWith("King of France (head of state), 1 holder"));

            // "Functions..." opens the Functions window beside it, with Robert in the table.
            CharactersWindowTests.Press(statesWindow, "Offices...");
            FunctionsWindow functionsWindow = Assert.IsType<FunctionsWindow>(Assert.Single(statesWindow.OwnedWindows));
            Assert.Contains("Add holders...", StatesPanelTestsAccess.ButtonTexts(functionsWindow));
            Assert.Contains(StatesPanelTestsAccess.Texts(functionsWindow), text => text.StartsWith("Robert"));
            functionsWindow.Close();
            statesWindow.Close();
            Dispatcher.UIThread.RunJobs();

            // The "Rulers" map mode: France in Robert's colour, Burgundy (no ruler) grey.
            Assert.Contains(window.MapModes, mode => mode.LevelId == FunctionMapModes.RulersKey && mode.Name == "States: rulers");
            window.ShowMapMode(draft.Id, FunctionMapModes.RulersKey);
            Dispatcher.UIThread.RunJobs();
            MapColour robert = CharacterColours.Of("ch-robert");
            Assert.True(MapImages.Near(Color.FromRgb(robert.Red, robert.Green, robert.Blue), GroupPanelTests.PixelAt(window, view, East)));
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, GroupPanelTests.PixelAt(window, view, West)));

            // The side panel names the ruler of the clicked province's state.
            Click(session, view, East);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("King of France: ", StatesPanelTestsAccess.Texts(panel));
            Assert.Contains("Robert", StatesPanelTestsAccess.ButtonTexts(panel));

            // Removing the function: the mode goes, the map falls back to a mode that exists.
            Assert.True(editor.Execute(new RemoveFunctionCommand(king.Id)).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(window.MapModes, mode => mode.LevelId == FunctionMapModes.RulersKey);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Co_rulers_give_stripes_and_one_region_named_after_both()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "A", new MapColour(1, 2, 3), null, null) }))
            .WithValue("at-s", "pv-1", AttributeValue.FromState("st-a"));
        CharacterBook people = new CharacterBook(new[] { new Character("ch-1", "Ann"), new Character("ch-2", "Bob") }, new List<Marriage>(),
                new List<Lineage>())
            .WithFunction(new StateFunction("fn-1", "st-a", "Consul") { IsHeadOfState = true, Seats = 2 })
            .WithHolding(new Holding("hd-1", "ch-1", "fn-1"))
            .WithHolding(new Holding("hd-2", "ch-2", "fn-1"));
        FunctionColouring colouring = new FunctionColouring(() => book, () => people, () => null, "at-s", FunctionMapModes.RulersKey);
        Province province = new Province("pv-1", "", new List<ProvinceRing>());
        Assert.Equal(2, colouring.StripesOf(province)!.Count);
        string key = colouring.RegionKeyOf("pv-1")!;
        Assert.Equal("Ann and Bob", colouring.NameOfRegion(key, new ProvinceMap(), StateNameStyle.Default));
        Assert.Null(colouring.RegionKeyOf("pv-2"));
        object version = colouring.ValuesVersion!;
        Assert.Same(version, colouring.ValuesVersion);
        people = people.WithoutHolding("hd-2");
        Assert.NotSame(version, colouring.ValuesVersion);
        Assert.Null(colouring.StripesOf(province));
        Assert.Equal("ch-1", colouring.RegionKeyOf("pv-1")!.Substring(2));
    }

    [Fact]
    public void The_map_mode_list_offers_rulers_and_holders_only_with_functions()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0],
            new[] { new PoliticalState("st-a", "A", new MapColour(1, 2, 3), null, null) }));
        Assert.Equal(2, MapModeList.Build(book).Count);
        CharacterBook people = CharacterBook.Empty.WithFunction(new StateFunction("fn-1", "st-a", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-2", "st-a", "Marshal"));
        List<MapModeEntry> modes = MapModeList.Build(book, true, null, null, people);
        Assert.Equal(new[] { "Provinces", "Realms: top states", "Realms: rulers", "Realms: rulers' dynasties", "Realms: holders of Marshal" },
            modes.ConvertAll(mode => mode.Name));
    }

    [Fact]
    public void The_export_uses_the_same_rulers_and_legend()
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

        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-s", FunctionMapModes.RulersKey)
        {
            Characters = editor.Characters,
        };
        MapColour ann = CharacterColours.Of("ch-1");
        Assert.Equal(Color.FromRgb(ann.Red, ann.Green, ann.Blue), scene.ColouringAt(null).ColourOf(editor.Map.Provinces[0]));
        MapLegend legend = scene.LegendAt(null);
        Assert.Equal("States: rulers", legend.Title);
        Assert.Equal("Ann", legend.Entries[0].Label);
    }

    private static void Click(EditingSession session, MapView view, Position mapPoint)
    {
        session.Selection.Pressed(view.Viewport.ToScreen(mapPoint), false);
        Dispatcher.UIThread.RunJobs();
    }
}

/// <summary>Small finders over a window's controls, shared by these tests.</summary>
internal static class StatesPanelTestsAccess
{
    public static List<string> ButtonTexts(Control root)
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

    public static List<string> Texts(Control root)
    {
        List<string> texts = new List<string>();
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is TextBlock block && block.Text != null)
            {
                texts.Add(block.Text);
            }
        }

        return texts;
    }
}
