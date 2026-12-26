// ParliamentWindowTests.cs
//
// WHAT: the parliament view in the real main window (0.44.0, format 1.24):
// the state panel lists the state's functions of several seats with a
// "Parliament" button; it opens the view beside the map without blocking
// it; the seats and the legend count the members by faith, then the
// empty seats; a layout chosen is saved in the function as one undo step
// and Ctrl+Z puts it back; "Colour by" switches to the lineages; a value
// changed elsewhere is followed; a click on a seat opens the person in the
// Characters window. A picture of it is saved for people
// (artifacts/visual-tests/parliament-window.png).

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class ParliamentWindowTests
{
    private static readonly Position East = new Position(900, 500);

    // Runios has a Senate of 40 seats: 30 senators, every third one of the Old Gods, the others of the
    // Sun Church; the first ten belong to House Varro.
    private static void FillWorld(MapEditor editor)
    {
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0],
            new[] { new PoliticalState("st-runios", "Runios", new MapColour(120, 170, 120), null, null) }))).WasDone);
        Assert.True(editor.Execute(new AddCharacterAttributeCommand(AttributeDefinition.MakeCategory("at-faith", "Faith", new[]
        {
            new CategoryChoice("cf-old", "Old Gods", new MapColour(141, 110, 99)),
            new CategoryChoice("cf-sun", "Sun Church", new MapColour(251, 192, 45)),
        }))).WasDone);
        Assert.True(editor.Execute(new AddLineageCommand(new Lineage("ln-varro", "Varro", new MapColour(40, 90, 160)) { Label = "House" })).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-runios", "King") { IsHeadOfState = true })).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-senate", "st-runios", "Senate") { Seats = 40 })).WasDone);
        for (int i = 1; i <= 30; i++)
        {
            string id = "ch-" + i;
            Assert.True(editor.Execute(new AddCharacterCommand(new Character(id, "Senator " + i) { LineageId = i <= 10 ? "ln-varro" : null })).WasDone);
            string faith = i % 3 == 0 ? "cf-old" : "cf-sun";
            Assert.True(editor.Execute(new SetCharacterValueCommand(id, "at-faith", null, AttributeValue.FromChoice(faith))).WasDone);
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-" + i, id, "fn-senate"))).WasDone);
        }
    }

    [AvaloniaFact]
    public void The_state_panel_opens_a_parliament_coloured_by_faith_that_can_be_customised()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            FillWorld(editor);
            ProvincePicker picker = new ProvincePicker(new ProvinceShapes(editor.Map));
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { picker.FindAt(East)! }, AttributeValue.FromState("st-runios"))).WasDone);
            window.ShowMapModeAt(0);
            Dispatcher.UIThread.RunJobs();
            MapView view = window.FindControl<MapView>("MapArea")!;
            session.Selection.Pressed(view.Viewport.ToScreen(East), false);
            Dispatcher.UIThread.RunJobs();
            window.MakeStatePanel();

            // The panel lists the Senate (not the king's single seat) with its "Parliament" button.
            StatePanel panel = window.FindControl<StatePanel>("MapStatePanel")!;
            Assert.Contains("ASSEMBLIES", CharactersWindowTests.Texts(panel));
            Assert.Contains("Senate", CharactersWindowTests.Texts(panel));
            Assert.Contains("30 of 40", CharactersWindowTests.Texts(panel));
            Click(panel, "Parliament");
            ParliamentWindow parliament = Assert.Single(window.OwnedWindows.OfType<ParliamentWindow>());
            Assert.True(window.IsEnabled);  // beside the map, not blocking it
            Assert.Equal("fn-senate", parliament.FunctionId);

            // Coloured by faith (the first character attribute): the order of the choices, then the empty seats.
            Assert.Equal(new[] { "Old Gods: 10", "Sun Church: 20", "Empty seats: 10" }, parliament.LegendLines);
            Assert.Equal(40, parliament.Canvas.Seats.Count);
            Assert.Equal("30 of 40 seats filled, at the start", parliament.SummaryText);

            // Straight rows: saved in the function as one undo step; Ctrl+Z puts the half circle back.
            long before = editor.ChangeCount;
            Assert.True(parliament.Choose("Layout", ParliamentLook.RowsLayout));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ParliamentLook.RowsLayout, editor.Characters.FindFunction("fn-senate")!.Parliament.Layout);
            Assert.True(editor.ChangeCount > before);
            Assert.Equal("Change parliament view", editor.Undo());
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ParliamentLook.Hemicycle, editor.Characters.FindFunction("fn-senate")!.Parliament.Layout);

            // Colour by lineage: House Varro, then those without one.
            Assert.True(parliament.Choose("Colour by", ParliamentLook.ByLineage));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "House Varro: 10", "(no dynasty): 20", "Empty seats: 10" }, parliament.LegendLines);

            // A senator leaving (changed elsewhere) is followed.
            Assert.True(editor.Execute(new RemoveHoldingCommand("hd-30")).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "House Varro: 10", "(no dynasty): 19", "Empty seats: 11" }, parliament.LegendLines);

            // A picture for people, by faith in a half circle (artifacts/visual-tests/parliament-window.png).
            Assert.True(parliament.Choose("Colour by", "value:at-faith"));
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(parliament.CaptureRenderedFrame()!, "parliament-window.png");

            // A click on the first seat (an Old Gods senator) opens them in the Characters window.
            Point seat = parliament.Canvas.TranslatePoint(parliament.Canvas.CentreOf(0), parliament)!.Value;
            parliament.MouseDown(seat, MouseButton.Left);
            parliament.MouseUp(seat, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.Single(window.OwnedWindows.OfType<CharactersWindow>());
            Assert.Equal(parliament.Canvas.Seats[0].Member!.Id, characters.SelectedId);
            characters.Close();
            parliament.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_function_that_is_removed_leaves_an_empty_view()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            FillWorld(editor);
            ParliamentWindow parliament = ParliamentWindow.Open(window, window.Session!, "fn-senate", message => { });
            Assert.Same(parliament, ParliamentWindow.Open(window, window.Session!, "fn-senate", message => { }));  // one at a time
            Assert.True(editor.Execute(new RemoveFunctionCommand("fn-senate")).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("This office no longer exists.", parliament.SummaryText);
            Assert.Empty(parliament.LegendLines);
            parliament.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Changing_the_layout_keeps_the_saved_colouring_even_one_from_a_newer_app()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            FillWorld(editor);
            ParliamentWindow parliament = ParliamentWindow.Open(window, window.Session!, "fn-senate", message => { });

            // Nothing chosen yet (""): shown as Faith, and still "" after a change of layout.
            Assert.True(parliament.Choose("Layout", ParliamentLook.Circle));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ParliamentLook.Circle, editor.Characters.FindFunction("fn-senate")!.Parliament.Layout);
            Assert.Equal("", editor.Characters.FindFunction("fn-senate")!.Parliament.ColourBy);

            // A colouring of a newer app is kept too.
            StateFunction senate = editor.Characters.FindFunction("fn-senate")!;
            Assert.True(editor.Execute(new ChangeFunctionCommand(senate with { Parliament = senate.Parliament with { ColourBy = "relation:st-x" } })).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.True(parliament.Choose("Rows", "2"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, editor.Characters.FindFunction("fn-senate")!.Parliament.Rows);
            Assert.Equal("relation:st-x", editor.Characters.FindFunction("fn-senate")!.Parliament.ColourBy);
            Assert.Throws<System.ArgumentException>(() => parliament.Choose("Seat", "round"));
            parliament.Close();
        }
        finally
        {
            window.Close();
        }
    }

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
}
