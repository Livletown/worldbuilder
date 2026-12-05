// TimedAttributesTests.cs
//
// WHAT: the state of the map at a date (step 9, subset 1.4): the latest
// change at or before the date, else the starting value; and how edits
// made at a date are written ("from this date on"), including the rules
// for attributes changed or deleted, and dates moved or deleted.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class TimedAttributesTests
{
    private static readonly AttributeValue Breton = AttributeValue.FromChoice("ch-breton");
    private static readonly AttributeValue Norman = AttributeValue.FromChoice("ch-norman");

    // Culture, one province "pv-1" starting Breton, dates 1000, 1066, 1204.
    internal static TimedAttributes ThreeDates()
    {
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(AttributeBookTests.Culture())
            .WithValue("at-culture", "pv-1", Breton);
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-1000", "Year 1000", 1000),
            new HistoryDate("dt-1066", "Year 1066", 1066),
            new HistoryDate("dt-1204", "Year 1204", 1204),
        });
        return new TimedAttributes(starting, timeline, ChangeLog.Empty);
    }

    [Fact]
    public void The_state_at_a_date_is_the_latest_change_at_or_before_it()
    {
        TimedAttributes history = ThreeDates();
        ChangeLog log = history.Log
            .WithChange("at-culture", "pv-1", new ValueChange("dt-1066", Norman))
            .WithChange("at-culture", "pv-1", new ValueChange("dt-1204", null));
        history = new TimedAttributes(history.Starting, history.Timeline, log);

        Assert.Equal(Breton, history.StateAt(null).ValueOf("at-culture", "pv-1"));
        Assert.Equal(Breton, history.StateAt("dt-1000").ValueOf("at-culture", "pv-1"));
        Assert.Equal(Norman, history.StateAt("dt-1066").ValueOf("at-culture", "pv-1"));
        Assert.Null(history.StateAt("dt-1204").ValueOf("at-culture", "pv-1"));
        Assert.Equal(Norman, history.ValueAt("at-culture", "pv-1", "dt-1066"));

        // The starting book itself is given for "no date"; other books are new.
        Assert.Same(history.Starting, history.StateAt(null));
        Assert.Same(history.Starting, history.StateAt("dt-unknown"));
    }

    [Fact]
    public void Moving_a_date_changes_which_change_is_the_latest()
    {
        TimedAttributes history = ThreeDates();
        AttributeBook state = history.StateAt("dt-1066");
        history = history.WithEdit(state, state.WithValue("at-culture", "pv-1", Norman), "dt-1066");

        // "Year 1066" moved after 1204: at 1204 the province is Breton again.
        history = history.WithChangedDate(new HistoryDate("dt-1066", "Year 1300", 1300));
        Assert.Equal(Breton, history.StateAt("dt-1204").ValueOf("at-culture", "pv-1"));
        Assert.Equal(Norman, history.StateAt("dt-1066").ValueOf("at-culture", "pv-1"));
    }

    [Fact]
    public void An_edit_at_a_date_holds_from_that_date_on_and_leaves_earlier_dates_alone()
    {
        TimedAttributes history = ThreeDates();
        AttributeBook state = history.StateAt("dt-1066");

        TimedAttributes after = history.WithEdit(state, state.WithValue("at-culture", "pv-1", Norman), "dt-1066");

        Assert.Equal(Breton, after.Starting.ValueOf("at-culture", "pv-1"));
        Assert.Equal(Breton, after.StateAt("dt-1000").ValueOf("at-culture", "pv-1"));
        Assert.Equal(Norman, after.StateAt("dt-1066").ValueOf("at-culture", "pv-1"));
        Assert.Equal(Norman, after.StateAt("dt-1204").ValueOf("at-culture", "pv-1"));
        Assert.Single(after.Log.ChangesOf("at-culture", "pv-1"));

        // Giving back the value it had just before removes the change.
        AttributeBook state2 = after.StateAt("dt-1066");
        TimedAttributes back = after.WithEdit(state2, state2.WithValue("at-culture", "pv-1", Breton), "dt-1066");
        Assert.True(back.Log.IsEmpty);
    }

    [Fact]
    public void Removing_a_value_at_a_date_is_written_as_no_value_from_then_on()
    {
        TimedAttributes history = ThreeDates();
        AttributeBook state = history.StateAt("dt-1204");

        TimedAttributes after = history.WithEdit(state, state.WithValue("at-culture", "pv-1", null), "dt-1204");

        Assert.Equal(new ValueChange("dt-1204", null), after.Log.ChangeAt("at-culture", "pv-1", "dt-1204"));
        Assert.Null(after.StateAt("dt-1204").ValueOf("at-culture", "pv-1"));
        Assert.Equal(Breton, after.StateAt("dt-1066").ValueOf("at-culture", "pv-1"));
    }

    [Fact]
    public void An_edit_without_a_date_changes_the_starting_values()
    {
        TimedAttributes history = ThreeDates();

        TimedAttributes after = history.WithEdit(history.Starting, history.Starting.WithValue("at-culture", "pv-1", Norman), null);

        Assert.Equal(Norman, after.Starting.ValueOf("at-culture", "pv-1"));
        Assert.True(after.Log.IsEmpty);
        Assert.Equal(Norman, after.StateAt("dt-1204").ValueOf("at-culture", "pv-1"));
    }

    [Fact]
    public void Changes_to_attributes_themselves_hold_at_every_date()
    {
        TimedAttributes history = ThreeDates();
        AttributeBook state = history.StateAt("dt-1066");
        history = history.WithEdit(state, state.WithValue("at-culture", "pv-1", Norman), "dt-1066");

        // Remove the choice "Norman" while showing 1204: the dated value
        // becomes "no value", and the starting book follows too.
        AttributeDefinition onlyBreton = AttributeBookTests.Culture()
            .WithChoices(new[] { new CategoryChoice("ch-breton", "Breton", AttributeBookTests.Blue) });
        AttributeBook at1204 = history.StateAt("dt-1204");
        TimedAttributes after = history.WithEdit(at1204, at1204.WithChangedAttribute(onlyBreton), "dt-1204");

        Assert.Single(after.Starting.Find("at-culture")!.Choices);
        Assert.Equal(new ValueChange("dt-1066", null), after.Log.ChangeAt("at-culture", "pv-1", "dt-1066"));
        Assert.Null(after.Log.ChangeAt("at-culture", "pv-1", "dt-1204"));

        // A new attribute made at a date exists at every date; deleting
        // one removes its whole history.
        AttributeBook at1000 = after.StateAt("dt-1000");
        TimedAttributes withPopulation = after.WithEdit(at1000, at1000.WithNewAttribute(AttributeBookTests.Population()), "dt-1000");
        Assert.NotNull(withPopulation.StateAt(null).Find("at-population"));
        AttributeBook state3 = withPopulation.StateAt("dt-1066");
        TimedAttributes deleted = withPopulation.WithEdit(state3, state3.WithoutAttribute("at-culture"), "dt-1066");
        Assert.Null(deleted.Starting.Find("at-culture"));
        Assert.True(deleted.Log.IsEmpty);
    }

    [Fact]
    public void A_removed_group_moves_dated_values_to_the_nearest_larger_group()
    {
        AttributeDefinition geography = GroupFamilyTests.Geography();
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(geography);
        TimedAttributes history = new TimedAttributes(starting, Timeline.Empty.WithDate(new HistoryDate("dt-1", "One", 1)), ChangeLog.Empty);
        AttributeBook state = history.StateAt("dt-1");
        history = history.WithEdit(state, state.WithValue("at-geo", "pv-1", AttributeValue.FromGroup("gr-leon")), "dt-1");

        AttributeDefinition withoutLeon = geography.WithFamily(geography.Levels, new[] { geography.FindGroup("gr-brittany")! });
        TimedAttributes after = history.WithEdit(history.Starting, history.Starting.WithChangedAttribute(withoutLeon), null);

        Assert.Equal(AttributeValue.FromGroup("gr-brittany"), after.Log.ChangeAt("at-geo", "pv-1", "dt-1")!.Value);
    }

    [Fact]
    public void Deleting_a_date_deletes_its_changes_and_copies_carry_the_whole_history()
    {
        TimedAttributes history = ThreeDates();
        AttributeBook state = history.StateAt("dt-1066");
        history = history.WithEdit(state, state.WithValue("at-culture", "pv-1", Norman), "dt-1066");
        Assert.Equal(1, history.Log.CountAt("dt-1066"));

        TimedAttributes copied = history.WithProvinceCopied("pv-1", "pv-2");
        Assert.Equal(Breton, copied.Starting.ValueOf("at-culture", "pv-2"));
        Assert.Equal(Norman, copied.StateAt("dt-1204").ValueOf("at-culture", "pv-2"));

        TimedAttributes withoutDate = copied.WithoutDate("dt-1066");
        Assert.True(withoutDate.Log.IsEmpty);
        Assert.Equal(2, withoutDate.Timeline.Dates.Count);
        Assert.True(copied.OnlyProvinces(id => id == "pv-2").Log.ChangesOf("at-culture", "pv-1").Count == 0);
    }

    [Fact]
    public void Changes_must_name_existing_dates_and_attributes_and_fit_them()
    {
        TimedAttributes history = ThreeDates();
        ChangeLog unknownDate = ChangeLog.Empty.WithChange("at-culture", "pv-1", new ValueChange("dt-x", Breton));
        ChangeLog unknownAttribute = ChangeLog.Empty.WithChange("at-x", "pv-1", new ValueChange("dt-1000", Breton));
        ChangeLog notFitting = ChangeLog.Empty.WithChange("at-culture", "pv-1", new ValueChange("dt-1000", AttributeValue.FromNumber(3)));

        Assert.Throws<ArgumentException>(() => new TimedAttributes(history.Starting, history.Timeline, unknownDate));
        Assert.Throws<ArgumentException>(() => new TimedAttributes(history.Starting, history.Timeline, unknownAttribute));
        Assert.Throws<ArgumentException>(() => new TimedAttributes(history.Starting, history.Timeline, notFitting));
    }
}
