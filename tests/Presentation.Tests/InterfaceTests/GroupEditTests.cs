// GroupEditTests.cs
//
// WHAT: tests of the group family additions of 0.17.1 (the project
// owner's requests):
//   - a level inserted between two levels keeps every province in all its
//     groups: each larger group with smaller groups inside gets one new
//     group on the new level (FamilyDraft.cs);
//   - a group can be renamed and removed from the side panel; removing it
//     puts its provinces in the larger group it was in, and Ctrl+Z undoes it;
//   - the Paint row says "Choose a map mode first" when nothing is shown.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GroupEditTests
{
    private static readonly Position West = new Position(300, 500);
    private static readonly Position East = new Position(900, 500);

    [Fact]
    public void An_inserted_level_gets_one_group_per_larger_group_and_keeps_every_link()
    {
        // Area < Region. Areas a1 and a2 in region r1, a3 in r2, r3 empty.
        List<GroupLevel> levels = new List<GroupLevel> { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") };
        List<ProvinceGroup> groups = new List<ProvinceGroup>
        {
            new ProvinceGroup("gr-r1", "North", new MapColour(10, 20, 30), "lv-region", null),
            new ProvinceGroup("gr-r2", "South", new MapColour(40, 50, 60), "lv-region", null),
            new ProvinceGroup("gr-r3", "Empty", new MapColour(70, 80, 90), "lv-region", null),
            new ProvinceGroup("gr-a1", "A1", new MapColour(1, 1, 1), "lv-area", "gr-r1"),
            new ProvinceGroup("gr-a2", "A2", new MapColour(2, 2, 2), "lv-area", "gr-r1"),
            new ProvinceGroup("gr-a3", "A3", new MapColour(3, 3, 3), "lv-area", "gr-r2"),
        };
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-geo", "Geography", levels, groups);
        AttributeDraft draft = AttributeDraft.From(family);

        LevelDraft inserted = draft.InsertLevelBelow(draft.Levels[1]);
        inserted.Name = "County";
        AttributeDefinition built = draft.Build(family);

        Assert.Equal(new[] { "Area", "County", "Region" }, new[] { built.Levels[0].Name, built.Levels[1].Name, built.Levels[2].Name });
        List<ProvinceGroup> counties = new List<ProvinceGroup>(built.Groups).FindAll(group => group.LevelId == inserted.Id);
        Assert.Equal(2, counties.Count); // North and South; Empty has no area inside
        ProvinceGroup north = counties.Find(group => group.ParentId == "gr-r1")!;
        Assert.Equal("North", north.Name);
        Assert.Equal(new MapColour(10, 20, 30), north.Colour);
        Assert.Equal(north.Id, built.FindGroup("gr-a1")!.ParentId);
        Assert.Equal(north.Id, built.FindGroup("gr-a2")!.ParentId);
        Assert.Equal("gr-r2", built.GroupAtLevel("gr-a3", "lv-region")!.Id);
        Assert.Equal("gr-r1", built.GroupAtLevel("gr-a1", "lv-region")!.Id);
    }

    [Fact]
    public void Two_levels_inserted_at_once_get_a_chain_of_groups()
    {
        List<GroupLevel> levels = new List<GroupLevel> { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") };
        List<ProvinceGroup> groups = new List<ProvinceGroup>
        {
            new ProvinceGroup("gr-r", "North", new MapColour(10, 20, 30), "lv-region", null),
            new ProvinceGroup("gr-a", "A", new MapColour(1, 1, 1), "lv-area", "gr-r"),
        };
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-geo", "Geography", levels, groups);
        AttributeDraft draft = AttributeDraft.From(family);
        LevelDraft upper = draft.InsertLevelBelow(draft.Levels[1]);
        upper.Name = "Duchy";
        LevelDraft lower = draft.InsertLevelBelow(upper);
        lower.Name = "County";
        // The parent is renamed in the same window: the new groups take the new name.
        draft.Groups.Find(group => group.Id == "gr-r")!.Name = "Nord";

        AttributeDefinition built = draft.Build(family);

        ProvinceGroup county = built.FindGroup(built.FindGroup("gr-a")!.ParentId!)!;
        ProvinceGroup duchy = built.FindGroup(county.ParentId!)!;
        Assert.Equal(lower.Id, county.LevelId);
        Assert.Equal(upper.Id, duchy.LevelId);
        Assert.Equal("gr-r", duchy.ParentId);
        Assert.Equal("Nord", county.Name);
        Assert.Equal(4, built.Groups.Count);
    }

    [Fact]
    public void Removing_a_group_in_the_middle_still_drops_the_link_as_before()
    {
        // Removing a region (not inserting a level) must not make new groups.
        List<GroupLevel> levels = new List<GroupLevel>
        {
            new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region"), new GroupLevel("lv-empire", "Empire"),
        };
        List<ProvinceGroup> groups = new List<ProvinceGroup>
        {
            new ProvinceGroup("gr-e", "Empire", new MapColour(1, 1, 1), "lv-empire", null),
            new ProvinceGroup("gr-r", "Region", new MapColour(2, 2, 2), "lv-region", "gr-e"),
            new ProvinceGroup("gr-a", "Area", new MapColour(3, 3, 3), "lv-area", "gr-r"),
        };
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-geo", "Geography", levels, groups);
        AttributeDraft draft = AttributeDraft.From(family);
        draft.Groups.RemoveAll(group => group.Id == "gr-r");

        AttributeDefinition built = draft.Build(family);

        Assert.Equal(2, built.Groups.Count);
        Assert.Null(built.FindGroup("gr-a")!.ParentId);
    }

    [AvaloniaFact]
    public void A_group_is_renamed_and_removed_from_the_side_panel()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "Geography", Kind = AttributeKind.Groups };
            draft.AddLevel(true).Name = "Area";
            draft.AddLevel(true).Name = "Region";
            string area = draft.Levels[0].Id;
            string region = draft.Levels[1].Id;
            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Dispatcher.UIThread.RunJobs();

            // West: area "Leon" inside region "Brittany".
            session.Selection.Pressed(view.Viewport.ToScreen(West), false);
            Dispatcher.UIThread.RunJobs();
            Assert.True(panel.PlaceSelectionInNewGroup(draft.Id, region, "Brittany")!.WasDone);
            Assert.True(panel.PlaceSelectionInNewGroup(draft.Id, area, "Leon")!.WasDone);
            Dispatcher.UIThread.RunJobs();
            List<ProvinceGroup> made = new List<ProvinceGroup>(session.Editor.Attributes.Find(draft.Id)!.Groups);
            string leon = made.Find(group => group.Name == "Leon")!.Id;
            string brittany = made.Find(group => group.Name == "Brittany")!.Id;
            string westId = session.Editor.Map.FindProvinceAt(West)!;

            // The panel shows the buttons for the group shown.
            Assert.Contains(AllButtons(panel), button => ButtonWords.Of(button) == "Remove group");

            Assert.True(panel.RenameGroup(draft.Id, leon, "  Léon ")!.WasDone);
            Assert.Equal("Léon", session.Editor.Attributes.Find(draft.Id)!.FindGroup(leon)!.Name);

            Assert.True(panel.RemoveGroup(draft.Id, leon)!.WasDone);
            Assert.Null(session.Editor.Attributes.Find(draft.Id)!.FindGroup(leon));
            Assert.Equal(AttributeValue.FromGroup(brittany), session.Editor.Attributes.ValueOf(draft.Id, westId));

            session.Undo();
            Assert.Equal(AttributeValue.FromGroup(leon), session.Editor.Attributes.ValueOf(draft.Id, westId));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_family_the_window_would_refuse_is_not_changed_from_the_panel()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            // A family with no name (possible in an older or hand-edited file).
            List<GroupLevel> levels = new List<GroupLevel> { new GroupLevel("lv-area", "Area") };
            List<ProvinceGroup> groups = new List<ProvinceGroup> { new ProvinceGroup("gr-a", "A", new MapColour(1, 1, 1), "lv-area", null) };
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeGroups("at-x", "", levels, groups))).WasDone);

            Assert.Null(panel.RemoveGroup("at-x", "gr-a"));
            Assert.NotNull(session.Editor.Attributes.Find("at-x")!.FindGroup("gr-a"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_paint_row_asks_for_a_map_mode_when_none_is_shown()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.Session!.UseTool(ToolChoice.Paint);
            window.ShowMapMode(null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Choose a map mode first", window.FindControl<TextBlock>("PaintHint")!.Text);
            Assert.False(window.FindControl<ComboBox>("PaintValueBox")!.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    private static List<Button> AllButtons(Control root)
    {
        List<Button> found = new List<Button>();
        foreach (Avalonia.LogicalTree.ILogical child in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (child is Button button)
            {
                found.Add(button);
            }
        }

        return found;
    }
}
