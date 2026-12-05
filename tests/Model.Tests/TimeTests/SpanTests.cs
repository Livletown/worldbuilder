// SpanTests.cs
//
// WHAT: a value given over a span of dates (step 10): "these provinces are
// Norman from 1066 until 1204". Checks the history it writes (a change at
// the first date, the old value back at the end date), the changes planned
// in between being replaced (the project owner's choice), no needless
// change left in the log, the command's refusals and its undo, and a
// comparison with a simple reference on many random spans.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class SpanTests
{
    private static readonly AttributeValue Breton = AttributeValue.FromChoice("ch-breton");
    private static readonly AttributeValue Norman = AttributeValue.FromChoice("ch-norman");
    private static readonly string[] OneProvince = { "pv-1" };

    // Culture, "pv-1" starting Breton, dates 1000, 1066, 1150, 1204, 1300.
    private static TimedAttributes FiveDates()
    {
        TimedAttributes history = TimedAttributesTests.ThreeDates();
        history = history.WithDate(new HistoryDate("dt-1150", "Year 1150", 1150));
        return history.WithDate(new HistoryDate("dt-1300", "Year 1300", 1300));
    }

    private static AttributeValue? At(TimedAttributes history, string dateId, string provinceId = "pv-1")
    {
        return history.ValueAt("at-culture", provinceId, dateId);
    }

    [Fact]
    public void A_span_holds_from_its_first_date_until_its_end_date_then_the_old_value_comes_back()
    {
        TimedAttributes history = FiveDates().WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", "dt-1204");

        Assert.Equal(Breton, At(history, "dt-1000"));
        Assert.Equal(Norman, At(history, "dt-1066"));
        Assert.Equal(Norman, At(history, "dt-1150"));
        Assert.Equal(Breton, At(history, "dt-1204"));
        Assert.Equal(Breton, At(history, "dt-1300"));

        // Exactly two changes: Norman at 1066, Breton back at 1204.
        List<KeyValuePair<HistoryDate, ValueChange>> changes = history.SortedChanges("at-culture", "pv-1");
        Assert.Equal(2, changes.Count);
        Assert.Equal(new ValueChange("dt-1066", Norman), changes[0].Value);
        Assert.Equal(new ValueChange("dt-1204", Breton), changes[1].Value);
    }

    [Fact]
    public void Without_an_end_date_the_value_holds_after_the_last_date()
    {
        TimedAttributes history = FiveDates().WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", null);

        Assert.Equal(Breton, At(history, "dt-1000"));
        Assert.Equal(Norman, At(history, "dt-1300"));
        Assert.Single(history.SortedChanges("at-culture", "pv-1"));
    }

    [Fact]
    public void Changes_planned_inside_the_span_are_replaced_and_those_outside_kept()
    {
        // Planned: no value from 1150, Norman from 1300.
        TimedAttributes history = FiveDates();
        ChangeLog log = history.Log
            .WithChange("at-culture", "pv-1", new ValueChange("dt-1150", null))
            .WithChange("at-culture", "pv-1", new ValueChange("dt-1300", Norman));
        history = new TimedAttributes(history.Starting, history.Timeline, log);
        Assert.Equal(1, history.CountChangesOverwritten("at-culture", OneProvince, Norman, "dt-1066", "dt-1204"));

        TimedAttributes after = history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", "dt-1204");

        Assert.Equal(Norman, At(after, "dt-1150"));

        // At 1204, the value it had there before: none (from the 1150 change).
        Assert.Null(At(after, "dt-1204"));
        Assert.Equal(Norman, At(after, "dt-1300"));
        Assert.Equal(0, after.CountChangesOverwritten("at-culture", OneProvince, Norman, "dt-1066", "dt-1204"));
    }

    [Fact]
    public void A_change_already_at_the_end_date_is_kept()
    {
        TimedAttributes history = FiveDates();
        ChangeLog log = history.Log.WithChange("at-culture", "pv-1", new ValueChange("dt-1204", null));
        history = new TimedAttributes(history.Starting, history.Timeline, log);

        TimedAttributes after = history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", "dt-1204");

        Assert.Equal(Norman, At(after, "dt-1150"));
        Assert.Null(At(after, "dt-1204"));
        Assert.Equal(2, after.SortedChanges("at-culture", "pv-1").Count);
    }

    [Fact]
    public void A_span_giving_the_value_already_held_leaves_no_needless_change()
    {
        TimedAttributes history = FiveDates();

        // pv-1 is Breton everywhere: nothing to write, the same object back.
        Assert.Same(history, history.WithValueOverSpan("at-culture", OneProvince, Breton, "dt-1066", "dt-1204"));

        // A Norman change at 1150 inside a Breton span is simply removed.
        ChangeLog log = history.Log.WithChange("at-culture", "pv-1", new ValueChange("dt-1150", Norman))
            .WithChange("at-culture", "pv-1", new ValueChange("dt-1204", Breton));
        history = new TimedAttributes(history.Starting, history.Timeline, log);
        TimedAttributes after = history.WithValueOverSpan("at-culture", OneProvince, Breton, "dt-1066", "dt-1204");
        Assert.Empty(after.SortedChanges("at-culture", "pv-1"));
    }

    [Fact]
    public void Several_provinces_each_get_back_their_own_old_value()
    {
        TimedAttributes history = FiveDates();
        AttributeBook starting = history.Starting.WithValue("at-culture", "pv-2", Norman);
        history = new TimedAttributes(starting, history.Timeline, history.Log);

        TimedAttributes after = history.WithValueOverSpan("at-culture", new[] { "pv-1", "pv-2", "pv-3" }, null, "dt-1000", "dt-1150");

        Assert.Null(At(after, "dt-1066", "pv-1"));
        Assert.Null(At(after, "dt-1066", "pv-2"));
        Assert.Equal(Breton, At(after, "dt-1150", "pv-1"));
        Assert.Equal(Norman, At(after, "dt-1150", "pv-2"));

        // pv-3 had no value anywhere: nothing written for it.
        Assert.Empty(after.SortedChanges("at-culture", "pv-3"));
    }

    [Fact]
    public void A_span_that_changes_nothing_keeps_the_existing_change_and_its_extra_fields()
    {
        // A change at 1066 written by a newer app, with a field this app does not know.
        ExtraFields extras = new ExtraFields(new[] { new KeyValuePair<string, string>("note", "\"a fort\"") });
        TimedAttributes history = FiveDates();
        ChangeLog log = history.Log.WithChange("at-culture", "pv-1", new ValueChange("dt-1066", Norman, extras));
        history = new TimedAttributes(history.Starting, history.Timeline, log);
        Assert.Equal(0, history.CountChangesOverwritten("at-culture", OneProvince, Norman, "dt-1066", null));

        Assert.Same(history, history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", null));

        // A span that removes a change planned inside it (none from 1150)
        // does change something; the 1066 change still keeps its field.
        history = new TimedAttributes(history.Starting, history.Timeline,
            history.Log.WithChange("at-culture", "pv-1", new ValueChange("dt-1150", null)));
        TimedAttributes after = history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", "dt-1204");
        Assert.Equal(1, after.Log.ChangeAt("at-culture", "pv-1", "dt-1066")!.Extras.Count);
        Assert.Equal(Norman, At(after, "dt-1150"));
        Assert.Null(At(after, "dt-1204"));
    }

    [Fact]
    public void Spans_work_at_the_ends_of_the_timeline_and_for_numbers()
    {
        // From the first date until the second; from the last date with no end.
        TimedAttributes history = FiveDates().WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1000", "dt-1066");
        Assert.Equal(Breton, history.ValueAt("at-culture", "pv-1", null));
        Assert.Equal(Norman, At(history, "dt-1000"));
        Assert.Equal(Breton, At(history, "dt-1066"));
        history = history.WithValueOverSpan("at-culture", OneProvince, null, "dt-1300", null);
        Assert.Equal(Breton, At(history, "dt-1204"));
        Assert.Null(At(history, "dt-1300"));

        // A number attribute, on a province with no starting value.
        AttributeBook starting = history.Starting.WithNewAttribute(AttributeBookTests.Population());
        history = new TimedAttributes(starting, history.Timeline, history.Log);
        history = history.WithValueOverSpan("at-population", new[] { "pv-9" }, AttributeValue.FromNumber(40), "dt-1066", "dt-1204");
        Assert.Null(history.ValueAt("at-population", "pv-9", "dt-1000"));
        Assert.Equal(AttributeValue.FromNumber(40), history.ValueAt("at-population", "pv-9", "dt-1150"));
        Assert.Null(history.ValueAt("at-population", "pv-9", "dt-1204"));

        // "No value" over a span on a province that never had one: nothing written.
        Assert.Same(history, history.WithValueOverSpan("at-population", new[] { "pv-8" }, null, "dt-1066", "dt-1204"));
    }

    [Fact]
    public void A_span_must_end_after_it_begins_at_known_dates()
    {
        TimedAttributes history = FiveDates();
        Assert.Throws<ArgumentException>(() => history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1204", "dt-1066"));
        Assert.Throws<ArgumentException>(() => history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", "dt-1066"));
        Assert.Throws<ArgumentException>(() => history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-x", null));
        Assert.Throws<ArgumentException>(() => history.WithValueOverSpan("at-culture", OneProvince, Norman, "dt-1066", "dt-x"));
    }

    [Fact]
    public void Random_spans_give_what_a_simple_reference_says()
    {
        // The reference: a table "date -> value" per province, changed by
        // hand; the history must give the same value at every date, and its
        // log must never hold a change that repeats the value before it.
        string[] dateIds = { "dt-1000", "dt-1066", "dt-1150", "dt-1204", "dt-1300" };
        AttributeValue?[] values = { null, Breton, Norman };
        string[] provinces = { "pv-1", "pv-2", "pv-3" };
        Random random = new Random(10);
        TimedAttributes history = FiveDates();
        Dictionary<string, AttributeValue?[]> reference = new Dictionary<string, AttributeValue?[]>();
        foreach (string provinceId in provinces)
        {
            reference[provinceId] = new AttributeValue?[dateIds.Length];
            for (int d = 0; d < dateIds.Length; d++)
            {
                reference[provinceId][d] = history.ValueAt("at-culture", provinceId, dateIds[d]);
            }
        }

        for (int round = 0; round < 2000; round++)
        {
            int from = random.Next(dateIds.Length);
            int until = random.Next(from + 1, dateIds.Length + 1);
            AttributeValue? value = values[random.Next(values.Length)];
            List<string> chosen = new List<string>();
            foreach (string provinceId in provinces)
            {
                if (random.Next(2) == 0)
                {
                    chosen.Add(provinceId);
                    for (int d = from; d < until; d++)
                    {
                        reference[provinceId][d] = value;
                    }
                }
            }

            string? untilId = until < dateIds.Length ? dateIds[until] : null;
            history = history.WithValueOverSpan("at-culture", chosen, value, dateIds[from], untilId);
            foreach (string provinceId in provinces)
            {
                for (int d = 0; d < dateIds.Length; d++)
                {
                    Assert.Equal(reference[provinceId][d], history.ValueAt("at-culture", provinceId, dateIds[d]));
                }

                AssertNoRepeats(history, provinceId);
            }
        }
    }

    [Fact]
    public void The_command_is_one_undo_step_and_refuses_what_does_not_fit()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        string id = editor.Map.Provinces[0].Id;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeBookTests.Culture())).WasDone);
        Assert.True(editor.Execute(new CreateAttributeCommand(GroupFamilyTests.Geography())).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1204", "Year 1204", 1204))).WasDone);
        int steps = editor.History.UndoCount;
        editor.ShowDate("dt-1066");
        int notices = 0;
        editor.AttributesChanged += (sender, e) => notices++;

        CommandResult result = editor.Execute(new ValueOverSpanCommand("at-culture", new[] { id }, Norman, "dt-1066", "dt-1204"));

        Assert.True(result.WasDone);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal(1, notices);
        Assert.Equal(Norman, editor.Attributes.ValueOf("at-culture", id));
        editor.ShowDate("dt-1204");
        Assert.Null(editor.Attributes.ValueOf("at-culture", id));
        editor.ShowDate("dt-1066");
        editor.Undo();
        Assert.Null(editor.Attributes.ValueOf("at-culture", id));

        // Refusals: same span again after redo (nothing changes, no undo step), groups,
        // a value of another attribute, the end before the start, unknown things.
        editor.Redo();
        int stepsBefore = editor.History.UndoCount;
        Assert.False(editor.Execute(new ValueOverSpanCommand("at-culture", new[] { id }, Norman, "dt-1066", "dt-1204")).WasDone);
        Assert.Equal(stepsBefore, editor.History.UndoCount);
        Assert.False(editor.Execute(new ValueOverSpanCommand("at-geo", new[] { id }, AttributeValue.FromGroup("gr-leon"), "dt-1066", null)).WasDone);
        Assert.False(editor.Execute(new ValueOverSpanCommand("at-culture", new[] { id }, AttributeValue.FromNumber(3), "dt-1066", null)).WasDone);
        Assert.False(editor.Execute(new ValueOverSpanCommand("at-culture", new[] { id }, Breton, "dt-1204", "dt-1066")).WasDone);
        Assert.False(editor.Execute(new ValueOverSpanCommand("at-gone", new[] { id }, null, "dt-1066", null)).WasDone);
        Assert.False(editor.Execute(new ValueOverSpanCommand("at-culture", new[] { id }, Breton, "dt-gone", null)).WasDone);
        Assert.False(editor.Execute(new ValueOverSpanCommand("at-culture", new[] { id }, Breton, "dt-1066", "dt-gone")).WasDone);
        Assert.Throws<ArgumentException>(() => new ValueOverSpanCommand("at-culture", new string[0], Breton, "dt-1066", null));
    }

    private static void AssertNoRepeats(TimedAttributes history, string provinceId)
    {
        AttributeValue? previous = history.Starting.ValueOf("at-culture", provinceId);
        foreach (KeyValuePair<HistoryDate, ValueChange> change in history.SortedChanges("at-culture", provinceId))
        {
            Assert.NotEqual(previous, change.Value.Value);
            previous = change.Value.Value;
        }
    }
}
