// GroupMoveTests.cs
//
// WHAT: moving groups through dates (format 1.10, the project owner's
// request "move one subgroup to another group family, including through
// dates", his choice "Both"):
//   - a group under another larger group from a date (MoveGroupUnderCommand):
//     the family at each date, editing at a date keeping the moves, a move
//     that changes nothing not written, cancelling a move, deleting a date;
//   - a group with its smaller groups into another family from a date
//     (MoveGroupToFamilyCommand): the copies, the values before and after,
//     a later change following, and "from the start" removing the old groups.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class GroupMoveTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);
    private static readonly MapColour Blue = new MapColour(0, 0, 200);

    // Geography: areas in counties in regions. Léon (area) in Cornouaille
    // (county) in Brittany (region); Rennes (area) in Vilaine (county) in
    // Brittany; Normandy is another region. Church: dioceses in provinces,
    // with the province Tours. pv-1 is in Léon, pv-2 in Rennes.
    private static TimedAttributes Map()
    {
        AttributeDefinition geography = AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-county", "County"), new GroupLevel("lv-region", "Region") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", Red, "lv-area", "gr-cornouaille"),
                new ProvinceGroup("gr-rennes", "Rennes", Red, "lv-area", "gr-vilaine"),
                new ProvinceGroup("gr-cornouaille", "Cornouaille", Red, "lv-county", "gr-brittany"),
                new ProvinceGroup("gr-vilaine", "Vilaine", Red, "lv-county", "gr-brittany"),
                new ProvinceGroup("gr-brittany", "Brittany", Blue, "lv-region", null),
                new ProvinceGroup("gr-normandy", "Normandy", Blue, "lv-region", null),
            });
        AttributeDefinition church = AttributeDefinition.MakeGroups("at-church", "Church",
            new[] { new GroupLevel("lv-diocese", "Diocese"), new GroupLevel("lv-province", "Province") },
            new[] { new ProvinceGroup("gr-tours", "Tours", Blue, "lv-province", null) });
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(geography).WithNewAttribute(church)
            .WithValue("at-geo", "pv-1", AttributeValue.FromGroup("gr-leon"))
            .WithValue("at-geo", "pv-2", AttributeValue.FromGroup("gr-rennes"));
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-1066", "Year 1066", 1066),
            new HistoryDate("dt-1204", "Year 1204", 1204),
            new HistoryDate("dt-1300", "Year 1300", 1300),
        });
        return new TimedAttributes(starting, timeline, ChangeLog.Empty);
    }

    private static TimedAttributes Run(TimedAttributes history, ITimeCommand command)
    {
        TimeEdit edit = command.Apply(history);
        Assert.Null(edit.RefusalReason);
        return edit.History!;
    }

    private static string? RegionAt(TimedAttributes history, string? dateId, string groupId = "gr-cornouaille")
    {
        return history.StateAt(dateId).Find("at-geo")!.GroupAtLevel(groupId, "lv-region")?.Id;
    }

    [Fact]
    public void A_group_moved_from_a_date_lies_in_the_new_larger_group_from_then_on()
    {
        TimedAttributes moved = Run(Map(), new MoveGroupUnderCommand("at-geo", "gr-cornouaille", "gr-normandy", "dt-1204"));
        Assert.Equal("gr-brittany", RegionAt(moved, null));
        Assert.Equal("gr-brittany", RegionAt(moved, "dt-1066"));
        Assert.Equal("gr-normandy", RegionAt(moved, "dt-1204"));
        Assert.Equal("gr-normandy", RegionAt(moved, "dt-1300"));
        Assert.Contains("pv-1", moved.StateAt("dt-1204").ProvincesInGroup("at-geo", "gr-normandy"));
        Assert.DoesNotContain("pv-1", moved.StateAt("dt-1066").ProvincesInGroup("at-geo", "gr-normandy"));

        // Moving back to the larger group of just before writes nothing.
        TimedAttributes back = Run(moved, new MoveGroupUnderCommand("at-geo", "gr-cornouaille", "gr-brittany", "dt-1204"));
        Assert.Empty(back.Starting.Find("at-geo")!.FindGroup("gr-cornouaille")!.ParentChanges);

        // Cancelling the move, or deleting its date, takes it away.
        TimedAttributes cancelled = Run(moved, new CancelGroupMoveCommand("at-geo", "gr-cornouaille", "dt-1204"));
        Assert.Equal("gr-brittany", RegionAt(cancelled, "dt-1300"));
        Assert.Equal("gr-brittany", RegionAt(moved.WithoutDate("dt-1204"), "dt-1300"));
    }

    [Fact]
    public void Editing_the_family_at_a_date_keeps_the_dated_moves()
    {
        TimedAttributes moved = Run(Map(), new MoveGroupUnderCommand("at-geo", "gr-cornouaille", "gr-normandy", "dt-1204"));

        // Renamed while 1300 is shown: the name changes everywhere, the move stays.
        AttributeBook before = moved.StateAt("dt-1300");
        AttributeDefinition seen = before.Find("at-geo")!;
        List<ProvinceGroup> renamed = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in seen.Groups)
        {
            renamed.Add(group.Id == "gr-vilaine" ? new ProvinceGroup(group.Id, "Rennes county", group.Colour, group.LevelId, group.ParentId) : group);
        }

        TimedAttributes edited = moved.WithEdit(before, before.WithChangedAttribute(seen.WithFamily(seen.Levels, renamed)), "dt-1300");
        Assert.Equal("gr-brittany", RegionAt(edited, "dt-1066"));
        Assert.Equal("gr-normandy", RegionAt(edited, "dt-1300"));
        Assert.Equal("Rennes county", edited.StateAt(null).Find("at-geo")!.FindGroup("gr-vilaine")!.Name);

        // Moved again while 1300 is shown: the move in effect (1204) changes, 1066 does not.
        AttributeBook again = edited.StateAt("dt-1300");
        AttributeDefinition family = again.Find("at-geo")!;
        List<ProvinceGroup> regrouped = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in family.Groups)
        {
            regrouped.Add(group.Id == "gr-cornouaille" ? group.WithParent(null) : group);
        }

        TimedAttributes edited2 = edited.WithEdit(again, again.WithChangedAttribute(family.WithFamily(family.Levels, regrouped)), "dt-1300");
        Assert.Equal("gr-brittany", RegionAt(edited2, "dt-1066"));
        Assert.Null(RegionAt(edited2, "dt-1204"));
        Assert.Single(edited2.Starting.Find("at-geo")!.FindGroup("gr-cornouaille")!.ParentChanges);
    }

    [Fact]
    public void A_move_to_a_wrong_level_is_refused()
    {
        TimeEdit edit = new MoveGroupUnderCommand("at-geo", "gr-cornouaille", "gr-leon", "dt-1204").Apply(Map());
        Assert.NotNull(edit.RefusalReason);
    }

    [Fact]
    public void A_group_moved_to_another_family_from_a_date_takes_its_provinces_from_then_on()
    {
        // A later change: from 1300, pv-2 is put in Léon (inside the moved county).
        TimedAttributes history = Map();
        AttributeBook at1300 = history.StateAt("dt-1300");
        history = history.WithEdit(at1300, at1300.WithValue("at-geo", "pv-2", AttributeValue.FromGroup("gr-leon")), "dt-1300");

        MoveGroupToFamilyCommand command = new MoveGroupToFamilyCommand("at-geo", "gr-cornouaille", "at-church", "lv-diocese", "gr-tours", "dt-1204");
        TimedAttributes moved = Run(history, command);

        // Cornouaille lands on the smallest Church level; Léon has no level
        // left below, so its provinces go to Cornouaille's copy.
        string copy = command.CopyOf["gr-cornouaille"];
        Assert.Equal(copy, command.CopyOf["gr-leon"]);
        ProvinceGroup copied = moved.Starting.Find("at-church")!.FindGroup(copy)!;
        Assert.Equal("Cornouaille", copied.Name);
        Assert.Equal("gr-tours", copied.ParentId);

        Assert.Equal("gr-leon", moved.ValueAt("at-geo", "pv-1", "dt-1066")!.ChoiceId);
        Assert.Null(moved.ValueAt("at-church", "pv-1", "dt-1066"));
        Assert.Null(moved.ValueAt("at-geo", "pv-1", "dt-1204"));
        Assert.Equal(copy, moved.ValueAt("at-church", "pv-1", "dt-1204")!.ChoiceId);

        // pv-2 stays in Rennes until 1300, then follows into the Church family.
        Assert.Equal("gr-rennes", moved.ValueAt("at-geo", "pv-2", "dt-1204")!.ChoiceId);
        Assert.Null(moved.ValueAt("at-geo", "pv-2", "dt-1300"));
        Assert.Equal(copy, moved.ValueAt("at-church", "pv-2", "dt-1300")!.ChoiceId);

        // With a date, the old groups stay (they hold the provinces before it).
        Assert.NotNull(moved.Starting.Find("at-geo")!.FindGroup("gr-cornouaille"));
    }

    [Fact]
    public void A_group_moved_to_another_family_from_the_start_leaves_the_old_family()
    {
        MoveGroupToFamilyCommand command = new MoveGroupToFamilyCommand("at-geo", "gr-cornouaille", "at-church", "lv-diocese", null, null);
        TimedAttributes moved = Run(Map(), command);
        Assert.Null(moved.Starting.Find("at-geo")!.FindGroup("gr-cornouaille"));
        Assert.Null(moved.Starting.Find("at-geo")!.FindGroup("gr-leon"));
        Assert.Null(moved.ValueAt("at-geo", "pv-1", null));
        Assert.Equal(command.CopyOf["gr-leon"], moved.ValueAt("at-church", "pv-1", null)!.ChoiceId);
        Assert.Equal("gr-rennes", moved.ValueAt("at-geo", "pv-2", null)!.ChoiceId);
    }

    [Fact]
    public void A_move_into_the_same_family_or_under_a_wrong_group_is_refused()
    {
        Assert.NotNull(new MoveGroupToFamilyCommand("at-geo", "gr-cornouaille", "at-geo", "lv-county", null, null).Apply(Map()).RefusalReason);
        Assert.NotNull(new MoveGroupToFamilyCommand("at-geo", "gr-cornouaille", "at-church", "lv-province", "gr-tours", null).Apply(Map()).RefusalReason);
    }

    [Fact]
    public void A_province_leaving_the_moved_groups_gets_its_old_value_in_the_new_family_back()
    {
        // pv-1 is in the diocese Quimper at the start; from 1300 it leaves Léon for Rennes.
        TimedAttributes history = Map();
        AttributeDefinition church = history.Starting.Find("at-church")!;
        List<ProvinceGroup> churchGroups = new List<ProvinceGroup>(church.Groups)
        {
            new ProvinceGroup("gr-quimper", "Quimper", Red, "lv-diocese", "gr-tours"),
        };
        AttributeBook start = history.Starting;
        AttributeBook withQuimper = start.WithChangedAttribute(church.WithFamily(church.Levels, churchGroups))
            .WithValue("at-church", "pv-1", AttributeValue.FromGroup("gr-quimper"));
        history = history.WithEdit(start, withQuimper, null);
        AttributeBook at1300 = history.StateAt("dt-1300");
        history = history.WithEdit(at1300, at1300.WithValue("at-geo", "pv-1", AttributeValue.FromGroup("gr-rennes")), "dt-1300");

        MoveGroupToFamilyCommand command = new MoveGroupToFamilyCommand("at-geo", "gr-cornouaille", "at-church", "lv-diocese", "gr-tours", "dt-1204");
        TimedAttributes moved = Run(history, command);
        Assert.Equal(1, command.OverwrittenCount);
        Assert.Equal(command.CopyOf["gr-cornouaille"], moved.ValueAt("at-church", "pv-1", "dt-1204")!.ChoiceId);
        Assert.Equal("gr-quimper", moved.ValueAt("at-church", "pv-1", "dt-1300")!.ChoiceId);
        Assert.Equal("gr-rennes", moved.ValueAt("at-geo", "pv-1", "dt-1300")!.ChoiceId);
    }

    [Fact]
    public void Only_groups_inside_at_the_date_of_the_move_are_taken_along()
    {
        // Vilaine leaves Brittany for Normandy in 1066; Brittany moves to the Church in 1204.
        TimedAttributes history = Run(Map(), new MoveGroupUnderCommand("at-geo", "gr-vilaine", "gr-normandy", "dt-1066"));
        MoveGroupToFamilyCommand command = new MoveGroupToFamilyCommand("at-geo", "gr-brittany", "at-church", "lv-province", null, "dt-1204");
        TimedAttributes moved = Run(history, command);
        Assert.False(command.CopyOf.ContainsKey("gr-vilaine"));
        Assert.Equal("gr-rennes", moved.ValueAt("at-geo", "pv-2", "dt-1300")!.ChoiceId);
        Assert.Null(moved.ValueAt("at-geo", "pv-1", "dt-1300"));
    }

    [Fact]
    public void A_move_that_changes_nothing_is_refused_so_no_empty_undo_step_is_made()
    {
        TimeEdit edit = new MoveGroupUnderCommand("at-geo", "gr-cornouaille", "gr-brittany", "dt-1204").Apply(Map());
        Assert.NotNull(edit.RefusalReason);
    }
}
