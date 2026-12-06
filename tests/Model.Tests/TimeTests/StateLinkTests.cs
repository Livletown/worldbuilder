// StateLinkTests.cs
//
// WHAT: states through time and their commands (format 1.12):
//   - a link set from a date holds from that date on (SetStateLinkCommand),
//     a change that gives back the link of just before is not written,
//     a change making a circle at any date is refused, cancelling a change;
//   - deleting a date removes the link changes at it, and never leaves a
//     circle; removing a state keeps dated links to it as "under none";
//   - an edit made at a date (renaming a state) keeps the stored links;
//   - the deepest level at any date (for the map mode list);
//   - adding, changing and removing states through MapEditor, with undo.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class StateLinkTests
{
    private static TimedAttributes Map()
    {
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(StateModelTests.Realms())
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-dijon"));
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-1066", "Year 1066", 1066),
            new HistoryDate("dt-1477", "Year 1477", 1477),
            new HistoryDate("dt-1600", "Year 1600", 1600),
        });
        return new TimedAttributes(starting, timeline, ChangeLog.Empty);
    }

    private static TimedAttributes Run(TimedAttributes history, ITimeCommand command)
    {
        TimeEdit edit = command.Apply(history);
        Assert.Null(edit.RefusalReason);
        return edit.History!;
    }

    private static string? UpperAt(TimedAttributes history, string? dateId, string stateId)
    {
        return history.StateAt(dateId).Find("at-states")!.FindState(stateId)!.UpperId;
    }

    [Fact]
    public void A_link_set_from_a_date_holds_from_that_date_on()
    {
        TimedAttributes linked = Run(Map(), new SetStateLinkCommand("at-states", "st-burgundy", "st-france", "lk-sub", "dt-1477"));
        Assert.Equal("lk-vassal", linked.StateAt("dt-1066").Find("at-states")!.FindState("st-burgundy")!.KindId);
        Assert.Equal("lk-sub", linked.StateAt("dt-1477").Find("at-states")!.FindState("st-burgundy")!.KindId);

        // From 1477, Burgundy is a substate: Dijon shows France on the top level.
        AttributeDefinition at1600 = linked.StateAt("dt-1600").Find("at-states")!;
        Assert.Equal("st-france", at1600.StateShownOnLevel("st-dijon", 0)!.Id);
        Assert.Equal("st-burgundy", linked.StateAt("dt-1066").Find("at-states")!.StateShownOnLevel("st-dijon", 0)!.Id);

        // Independent from 1600, then that change cancelled.
        TimedAttributes freed = Run(linked, new SetStateLinkCommand("at-states", "st-burgundy", null, null, "dt-1600"));
        Assert.Null(UpperAt(freed, "dt-1600", "st-burgundy"));
        Assert.Equal("st-france", UpperAt(freed, "dt-1477", "st-burgundy"));
        TimedAttributes cancelled = Run(freed, new CancelStateLinkCommand("at-states", "st-burgundy", "dt-1600"));
        Assert.Equal("st-france", UpperAt(cancelled, "dt-1600", "st-burgundy"));
        Assert.NotNull(new CancelStateLinkCommand("at-states", "st-burgundy", "dt-1066").Apply(cancelled).RefusalReason);
    }

    [Fact]
    public void A_link_without_a_date_changes_the_start_and_a_repeat_is_not_written()
    {
        TimedAttributes start = Run(Map(), new SetStateLinkCommand("at-states", "st-savoy", "st-france", "lk-vassal", null));
        Assert.Equal("st-france", start.Starting.Find("at-states")!.FindState("st-savoy")!.UpperId);

        // Burgundy is already a vassal of France: nothing changes.
        TimeEdit same = new SetStateLinkCommand("at-states", "st-burgundy", "st-france", "lk-vassal", "dt-1477").Apply(Map());
        Assert.NotNull(same.RefusalReason);
    }

    [Fact]
    public void A_link_making_a_circle_at_any_date_is_refused()
    {
        // At the start: France under Dijon, which lies (through Burgundy) under France.
        TimeEdit atStart = new SetStateLinkCommand("at-states", "st-france", "st-dijon", "lk-sub", null).Apply(Map());
        Assert.Contains("under itself", atStart.RefusalReason);

        // Savoy under Paris from 1066; Paris under Savoy from 1477: a circle from 1477 only.
        TimedAttributes history = Run(Map(), new SetStateLinkCommand("at-states", "st-savoy", "st-paris", "lk-sub", "dt-1066"));
        TimeEdit later = new SetStateLinkCommand("at-states", "st-paris", "st-savoy", "lk-sub", "dt-1477").Apply(history);
        Assert.Contains("Year 1477", later.RefusalReason);

        // A state under itself.
        Assert.NotNull(new SetStateLinkCommand("at-states", "st-paris", "st-paris", "lk-sub", null).Apply(Map()).RefusalReason);
    }

    [Fact]
    public void Deleting_a_date_removes_the_link_changes_at_it()
    {
        TimedAttributes linked = Run(Map(), new SetStateLinkCommand("at-states", "st-burgundy", null, null, "dt-1477"));
        Assert.True(linked.Starting.Find("at-states")!.HasStateLinkChanges);
        TimedAttributes without = linked.WithoutDate("dt-1477");
        Assert.False(without.Starting.Find("at-states")!.HasStateLinkChanges);
        Assert.Equal("st-france", UpperAt(without, "dt-1600", "st-burgundy"));
    }

    // Savoy under Paris at the start, under another state (Burgundy, or
    // none) from 1066, and Paris under Savoy from 1477: no circle while
    // the 1066 change stands.
    private static TimedAttributes Crossed(string? savoyUpperFrom1066)
    {
        TimedAttributes history = Run(Map(), new SetStateLinkCommand("at-states", "st-savoy", "st-paris", "lk-sub", null));
        history = Run(history, new SetStateLinkCommand("at-states", "st-savoy", savoyUpperFrom1066,
            savoyUpperFrom1066 == null ? null : "lk-sub", "dt-1066"));
        return Run(history, new SetStateLinkCommand("at-states", "st-paris", "st-savoy", "lk-sub", "dt-1477"));
    }

    [Fact]
    public void Deleting_a_date_never_leaves_a_circle()
    {
        // Without 1066, Savoy would be under Paris again in 1477 while Paris
        // goes under Savoy: one of the two is made independent from 1477.
        TimedAttributes without = Crossed(null).WithoutDate("dt-1066");
        Assert.True(UpperAt(without, "dt-1477", "st-savoy") == null || UpperAt(without, "dt-1477", "st-paris") == null);

        // The result is a valid history (saved and opened again, it would load).
        TimedAttributes reopened = new TimedAttributes(without.Starting, without.Timeline, without.Log);
        Assert.Equal("st-paris", UpperAt(reopened, null, "st-savoy"));
    }

    [Fact]
    public void Removing_a_state_turns_dated_links_to_it_into_under_none()
    {
        // Burgundy removed: Savoy's change of 1066 (under Burgundy) is kept
        // as "under none" from 1066. Dropping it would put Savoy back under
        // Paris, closing a circle with Paris under Savoy from 1477.
        TimedAttributes history = Crossed("st-burgundy");
        AttributeDefinition stored = history.Starting.Find("at-states")!;
        List<PoliticalState> kept = new List<PoliticalState>();
        foreach (PoliticalState state in stored.States)
        {
            if (state.Id != "st-burgundy")
            {
                kept.Add(state);
            }
        }

        AttributeDefinition cleaned = stored.WithStatesCleaned(stored.LinkKinds, kept);
        TimedAttributes after = new TimedAttributes(history.Starting.WithChangedAttribute(cleaned), history.Timeline, history.Log);
        Assert.Null(UpperAt(after, "dt-1066", "st-savoy"));
        Assert.Equal("st-paris", UpperAt(after, null, "st-savoy"));
    }

    [Fact]
    public void An_edit_at_a_date_keeps_the_stored_links()
    {
        TimedAttributes linked = Run(Map(), new SetStateLinkCommand("at-states", "st-burgundy", null, null, "dt-1477"));
        AttributeBook at1600 = linked.StateAt("dt-1600");
        AttributeDefinition seen = at1600.Find("at-states")!;
        List<PoliticalState> renamed = new List<PoliticalState>();
        foreach (PoliticalState state in seen.States)
        {
            renamed.Add(state.Id == "st-burgundy" ? state.WithName("Bourgogne") : state);
        }

        TimedAttributes edited = linked.WithEdit(at1600, at1600.WithChangedAttribute(seen.WithStates(seen.LinkKinds, renamed)), "dt-1600");
        PoliticalState stored = edited.Starting.Find("at-states")!.FindState("st-burgundy")!;
        Assert.Equal("Bourgogne", stored.Name);
        Assert.Equal("st-france", stored.UpperId);
        Assert.Single(stored.LinkChanges);
    }

    [Fact]
    public void The_deepest_level_counts_every_date()
    {
        TimedAttributes history = Map();
        Assert.Equal(2, history.DeepestStateLevelEver("at-states"));

        // From 1600, Savoy lies under Dijon: three levels down at that date only.
        TimedAttributes deeper = Run(history, new SetStateLinkCommand("at-states", "st-savoy", "st-dijon", "lk-sub", "dt-1600"));
        Assert.Equal(2, deeper.StateAt("dt-1477").Find("at-states")!.DeepestStateLevel());
        Assert.Equal(3, deeper.DeepestStateLevelEver("at-states"));
        Assert.Equal(0, deeper.DeepestStateLevelEver("at-missing"));
    }

    [Fact]
    public void States_are_added_changed_and_removed_through_the_editor_with_undo()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        string id = editor.Map.Provinces[0].Id;
        Assert.True(editor.Execute(new CreateAttributeCommand(StateModelTests.Realms())).WasDone);

        PoliticalState lorraine = new PoliticalState("st-lorraine", "Lorraine", new MapColour(1, 2, 3), null, null);
        Assert.True(editor.Execute(new AddStateCommand("at-states", lorraine, new[] { id })).WasDone);
        Assert.Equal("st-lorraine", editor.Attributes.ValueOf("at-states", id)!.ChoiceId);
        Assert.True(editor.Attributes.Find("at-states")!.FindState("st-lorraine")!.LastUsed > 0);
        Assert.NotNull(editor.Execute(new AddStateCommand("at-states", lorraine)).RefusalReason);

        Assert.True(editor.Execute(new ChangeStateCommand("at-states", lorraine.WithName("Lothringen"), "Rename state")).WasDone);
        Assert.Equal("Lothringen", editor.Attributes.Find("at-states")!.FindState("st-lorraine")!.Name);
        Assert.NotNull(editor.Execute(new ChangeStateCommand("at-states", lorraine.WithName("Lothringen"))).RefusalReason);

        // Lorraine under France, then France removed: Lorraine and Paris lie
        // under no state from then on; the province stays in Lorraine.
        Assert.True(editor.Execute(new SetStateLinkCommand("at-states", "st-lorraine", "st-france", "lk-sub", null)).WasDone);
        Assert.True(editor.Execute(new RemoveStateCommand("at-states", "st-france")).WasDone);
        Assert.Null(editor.Attributes.Find("at-states")!.FindState("st-lorraine")!.UpperId);
        Assert.Null(editor.Attributes.Find("at-states")!.FindState("st-paris")!.UpperId);
        Assert.Equal("st-lorraine", editor.Attributes.ValueOf("at-states", id)!.ChoiceId);

        // Removing Lorraine moves nothing above (it is a top state now): the value goes.
        Assert.True(editor.Execute(new RemoveStateCommand("at-states", "st-lorraine")).WasDone);
        Assert.Null(editor.Attributes.ValueOf("at-states", id));

        // Undo brings everything back, step by step.
        editor.Undo();
        editor.Undo();
        Assert.Equal("st-france", editor.Attributes.Find("at-states")!.FindState("st-lorraine")!.UpperId);
    }
}
