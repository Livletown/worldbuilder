// TagsAndFavouritesListTests.cs
//
// WHAT: the lists after the project owner's requests of 0.18.0's follow-up
// (format 1.10): hidden attributes and the "Tag" filter in the map mode
// list; hidden groups out of the short lists; and the Paint row listing
// only favourites when a category has more than 10 values.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class TagsAndFavouritesListTests
{
    [AvaloniaFact]
    public void Hidden_attributes_and_other_tags_are_left_out_of_the_map_modes()
    {
        AttributeBook book = AttributeBook.Empty
            .WithNewAttribute(AttributeDefinition.MakeText("at-a", "Religion").WithLabels(new[] { "faith" }, false))
            .WithNewAttribute(AttributeDefinition.MakeText("at-b", "Notes").WithLabels(new[] { "draft" }, true));
        Assert.Equal(3, MapModeList.Build(book).Count);
        Assert.Equal(2, MapModeList.Build(book, showHidden: false).Count);
        List<MapModeEntry> faith = MapModeList.Build(book, true, "FAITH");
        Assert.Equal(2, faith.Count);
        Assert.Equal("at-a", faith[1].AttributeId);
    }

    [AvaloniaFact]
    public void Hidden_groups_are_left_out_of_the_short_list_except_the_current_one()
    {
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-g", "Geo", new[] { new GroupLevel("lv", "Area") }, new[]
        {
            new ProvinceGroup("gr-1", "One", new MapColour(1, 1, 1), "lv", null),
            new ProvinceGroup("gr-2", "Two", new MapColour(2, 2, 2), "lv", null, hidden: true),
        });
        Assert.Single(GroupListing.ShortList(family, "lv", null));
        Assert.Equal(2, GroupListing.ShortList(family, "lv", "gr-2").Count);
        Assert.Contains("(hidden)", GroupListing.RowsOf(family, "lv")[1].ShownName);
    }

    [AvaloniaFact]
    public void With_more_than_ten_values_the_paint_row_lists_only_favourites_unless_All()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            window.StartEmptyMap();
            List<CategoryChoice> choices = new List<CategoryChoice>();
            for (int i = 0; i < 12; i++)
            {
                choices.Add(new CategoryChoice("ch-" + i, "Value " + i, new MapColour(10, 20, 30), favourite: i == 3));
            }

            MapEditor editor = window.Session!.Editor;
            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-c", "Religion", choices)));
            window.ShowMapMode("at-c");
            window.PickTool(ToolChoice.Paint);
            ComboBox values = window.FindControl<ComboBox>("PaintValueBox")!;
            Assert.Equal(2, ((List<string>)values.ItemsSource!).Count);  // "(none)" and the favourite

            window.FindControl<CheckBox>("PaintAllCheck")!.IsChecked = true;
            Assert.Equal(13, ((List<string>)values.ItemsSource!).Count);
        }
        finally
        {
            window.Close();
        }
    }
}
