// StateNamesWindowTests.cs
//
// WHAT: short and long names of states in the real windows (0.79.0, format
// 1.34): the three boxes of the States window (the made long name in grey,
// a title taken off the short name), View > State names, which rewrites the
// names on the map at once, and its lock in view mode.

using System;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class StateNamesWindowTests
{
    private static MainWindow OpenWithStates()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        MapEditor editor = window.Session!.Editor;
        AttributeDefinition realms = AttributeDefinition.MakeStates("at-s", "Realms", new[] { new LinkKind("lk-v", "Vassal", LinkColouring.OwnColour, true) }, new[]
        {
            new PoliticalState("st-top", "Runios", new MapColour(120, 170, 120), null, null, title: "Kingdom of"),
            new PoliticalState("st-low", "Duchy of Westmarch", new MapColour(170, 140, 200), "st-top", "lk-v"),
        });
        Assert.True(editor.Execute(new CreateAttributeCommand(realms)).WasDone);
        string[] provinces = { editor.Map.Provinces[0].Id, editor.Map.Provinces[1].Id };
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { provinces[0] }, AttributeValue.FromState("st-top"), editor.Features)).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { provinces[1] }, AttributeValue.FromState("st-low"), editor.Features)).WasDone);
        window.ShowMapMode("at-s", "depth-0");
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void Click(MainWindow window, string item)
    {
        window.FindControl<MenuItem>(item)!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static bool Ticked(MainWindow window, string check)
    {
        return window.FindControl<CheckBox>(check)!.IsChecked == true;
    }

    // The boxes of a state, without a Generate button.
    private static (StateNameBoxes Boxes, TextBox Short, TextBox Title, TextBox Long) Boxes(PoliticalState state)
    {
        TextBox? shortBox = null;
        StateNameBoxes boxes = new StateNameBoxes(state, box => shortBox = box);
        return (boxes, shortBox!, BoxIn(boxes, 0), BoxIn(boxes, 3));
    }

    private static TextBox BoxIn(StateNameBoxes boxes, int row)
    {
        foreach (Control child in Assert.IsType<DockPanel>(boxes.Children[row]).Children)
        {
            if (child is TextBox box)
            {
                return box;
            }
        }

        throw new InvalidOperationException("No box in row " + row);
    }

    [AvaloniaFact]
    public void The_boxes_show_the_made_name_in_grey_and_take_the_title_off_the_short_name()
    {
        PoliticalState old = new PoliticalState("st-1", "Kingdom of France", new MapColour(1, 2, 3), null, null);
        (StateNameBoxes boxes, TextBox shortBox, TextBox title, TextBox longBox) = Boxes(old);
        Window window = new Window { Content = boxes };
        window.Show();
        try
        {
            Assert.Equal("Kingdom of France", longBox.PlaceholderText);

            title.Text = "Kingdom of";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Kingdom of France", longBox.PlaceholderText);  // not "Kingdom of Kingdom of France"
            TextBlock toCome = Assert.IsType<TextBlock>(boxes.Children[2]);
            Assert.True(toCome.IsVisible);
            Assert.Equal("The short name becomes: France", toCome.Text);
            PoliticalState saved = boxes.Rename(old);
            Assert.Equal(("France", "Kingdom of", ""), (saved.Name, saved.Title, saved.WrittenLongName));

            shortBox.Text = "USSR";
            title.Text = "";
            longBox.Text = " Union of Soviet Socialist Republics ";
            Dispatcher.UIThread.RunJobs();
            Assert.False(toCome.IsVisible);
            saved = boxes.Rename(old);
            Assert.Equal(("USSR", "Union of Soviet Socialist Republics"), (saved.Name, saved.LongName));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_menu_rewrites_the_names_on_the_map_and_is_locked_in_view_mode()
    {
        MainWindow window = OpenWithStates();
        try
        {
            MapEditor editor = window.Session!.Editor;
            Assert.True(Ticked(window, "ShortNamesCheck") && Ticked(window, "ShortOverlordCheck"));

            Click(window, "LongNamesItem");
            Assert.Equal(new StateNameStyle { Own = StateNameForm.Long }, editor.Look.StateNames);
            Assert.True(Ticked(window, "LongNamesCheck"));
            Assert.False(Ticked(window, "ShortNamesCheck"));

            Click(window, "LongOverlordItem");
            Assert.Equal(new StateNameStyle { Own = StateNameForm.Long, Overlord = StateNameForm.Long }, editor.Look.StateNames);

            Click(window, "ShortNamesItem");
            Click(window, "ShortOverlordItem");
            Assert.Equal(StateNameStyle.Default, editor.Look.StateNames);

            editor.SetViewMode(true);
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.FindControl<MenuItem>("StateNamesMenuItem")!.IsVisible);
            Assert.False(window.FindControl<MenuItem>("StateNamesMenuItem")!.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Names_already_placed_are_made_again_when_the_choice_changes()
    {
        MainWindow window = OpenWithStates();
        try
        {
            MapEditor editor = window.Session!.Editor;
            ProvinceShapes shapes = new ProvinceShapes(editor.Map);
            IRegionNaming naming = (IRegionNaming)window.FindControl<MapView>("MapArea")!.Painter.Colouring;
            MapLook look = MapLook.Default with { ShowNames = true, Capitals = false };
            MapLook longLook = look with { StateNames = new StateNameStyle { Own = StateNameForm.Long, Overlord = StateNameForm.Long } };
            Assert.Contains(NameLabels.Place(shapes, naming, look), label => label.Text == "Duchy of Westmarch (Runios)");
            Assert.Contains(NameLabels.Place(shapes, naming, longLook), label => label.Text == "Duchy of Westmarch (Kingdom of Runios)");
            Assert.Contains(NameLabels.Place(shapes, naming, longLook), label => label.Text == "Kingdom of Runios");

            // The names kept from one picture to the next (they are made again only when needed).
            NameLabels kept = new NameLabels();
            kept.MakeIfOutdated(shapes, naming, look);
            object first = kept.Made;
            kept.MakeIfOutdated(shapes, naming, look with { TextOpacity = 0.5 });
            Assert.Same(first, kept.Made);
            kept.MakeIfOutdated(shapes, naming, longLook);
            Assert.NotSame(first, kept.Made);
        }
        finally
        {
            window.Close();
        }
    }
}
