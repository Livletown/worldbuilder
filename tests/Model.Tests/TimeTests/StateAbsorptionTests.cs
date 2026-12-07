// StateAbsorptionTests.cs
//
// WHAT: absorbing and releasing states (AbsorbStateCommand, ReleaseStateCommand,
// StateLosses):
//   - an absorbed state that ends: its substates and provinces go to the
//     absorber from that date on, earlier dates unchanged;
//   - an absorbed state kept as a substate keeps its provinces;
//   - a state absorbing its vassal, or its own overlord (it takes the
//     overlord's place); refused: absorbing itself, a missing state, date or kind;
//   - release: the dates of losses, what is offered back (only what still
//     lies where the absorption put it), ticked and unticked substates,
//     provinces given back or not;
//   - one undo step each through MapEditor.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class StateAbsorptionTests
{
    // France > Burgundy (vassal) > Dijon (substate); Paris under France; Savoy alone.
    // pv-1 in Dijon, pv-2 and city ct-1 directly in Burgundy, pv-3 in Savoy.
    private static TimedAttributes Map()
    {
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(StateModelTests.Realms())
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-dijon"))
            .WithValue("at-states", "pv-2", AttributeValue.FromState("st-burgundy"))
            .WithValue("at-states", "ct-1", AttributeValue.FromState("st-burgundy"))
            .WithValue("at-states", "pv-3", AttributeValue.FromState("st-savoy"));
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-1066", "Year 1066", 1066),
            new HistoryDate("dt-1477", "Year 1477", 1477),
            new HistoryDate("dt-1500", "Year 1500", 1500),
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

    private static PoliticalState StateAt(TimedAttributes history, string? dateId, string stateId)
    {
        return history.StateAt(dateId).Find("at-states")!.FindState(stateId)!;
    }

    private static string? ValueAt(TimedAttributes history, string? dateId, string itemId)
    {
        return history.StateAt(dateId).ValueOf("at-states", itemId)?.ChoiceId;
    }

    [Fact]
    public void An_absorbed_state_that_ends_gives_its_substates_and_provinces_to_the_absorber()
    {
        TimedAttributes absorbed = Run(Map(), new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null));

        // From 1477: Dijon is a substate of Savoy (same kind as before), Burgundy is alone and empty.
        Assert.Equal("st-savoy", StateAt(absorbed, "dt-1477", "st-dijon").UpperId);
        Assert.Equal("lk-sub", StateAt(absorbed, "dt-1477", "st-dijon").KindId);
        Assert.Null(StateAt(absorbed, "dt-1477", "st-burgundy").UpperId);
        Assert.Equal("st-savoy", ValueAt(absorbed, "dt-1600", "pv-2"));
        Assert.Equal("st-savoy", ValueAt(absorbed, "dt-1477", "ct-1"));
        Assert.Equal("st-dijon", ValueAt(absorbed, "dt-1477", "pv-1"));

        // Earlier dates still show the old situation.
        Assert.Equal("st-burgundy", StateAt(absorbed, "dt-1066", "st-dijon").UpperId);
        Assert.Equal("st-france", StateAt(absorbed, "dt-1066", "st-burgundy").UpperId);
        Assert.Equal("st-burgundy", ValueAt(absorbed, "dt-1066", "pv-2"));
    }

    [Fact]
    public void An_absorbed_state_kept_as_a_substate_keeps_its_provinces()
    {
        TimedAttributes absorbed = Run(Map(), new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", "lk-sub"));
        Assert.Equal("st-savoy", StateAt(absorbed, "dt-1477", "st-burgundy").UpperId);
        Assert.Equal("lk-sub", StateAt(absorbed, "dt-1477", "st-burgundy").KindId);
        Assert.Equal("st-savoy", StateAt(absorbed, "dt-1477", "st-dijon").UpperId);
        Assert.Equal("st-burgundy", ValueAt(absorbed, "dt-1477", "pv-2"));

        // Doing it again changes nothing: refused, so no empty undo step.
        Assert.NotNull(new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", "lk-sub").Apply(absorbed).RefusalReason);
    }

    [Fact]
    public void A_state_can_absorb_its_vassal_or_its_own_overlord()
    {
        // France absorbs its vassal Burgundy: Dijon comes directly under France.
        TimedAttributes vassal = Run(Map(), new AbsorbStateCommand("at-states", "st-france", "st-burgundy", "dt-1477", null));
        Assert.Equal("st-france", StateAt(vassal, "dt-1477", "st-dijon").UpperId);
        Assert.Equal("st-france", ValueAt(vassal, "dt-1477", "pv-2"));

        // Dijon absorbs Burgundy, its own overlord: Dijon takes Burgundy's
        // place under France (as a vassal), Burgundy becomes its substate.
        TimedAttributes overlord = Run(Map(), new AbsorbStateCommand("at-states", "st-dijon", "st-burgundy", "dt-1477", "lk-sub"));
        Assert.Equal("st-france", StateAt(overlord, "dt-1477", "st-dijon").UpperId);
        Assert.Equal("lk-vassal", StateAt(overlord, "dt-1477", "st-dijon").KindId);
        Assert.Equal("st-dijon", StateAt(overlord, "dt-1477", "st-burgundy").UpperId);

        // Burgundy absorbs France, two levels up from Dijon's point of view:
        // Burgundy becomes independent, Paris comes under it.
        TimedAttributes top = Run(Map(), new AbsorbStateCommand("at-states", "st-burgundy", "st-france", "dt-1477", null));
        Assert.Null(StateAt(top, "dt-1477", "st-burgundy").UpperId);
        Assert.Equal("st-burgundy", StateAt(top, "dt-1477", "st-paris").UpperId);
        Assert.Null(StateAt(top, "dt-1477", "st-france").UpperId);
    }

    [Fact]
    public void An_ended_state_absorbed_again_changes_nothing_and_is_refused()
    {
        TimedAttributes absorbed = Run(Map(), new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null));
        Assert.NotNull(new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null).Apply(absorbed).RefusalReason);
    }

    [Fact]
    public void Several_loss_dates_come_latest_first_and_items_name_their_holders()
    {
        // 1066: Dijon becomes independent, pv-2 goes to France; 1477: Savoy absorbs Burgundy (ct-1 to Savoy).
        TimedAttributes history = Run(Map(), new SetStateLinkCommand("at-states", "st-dijon", null, null, "dt-1066"));
        AttributeBook at1066 = history.StateAt("dt-1066");
        history = history.WithEdit(at1066, at1066.WithValue("at-states", "pv-2", AttributeValue.FromState("st-france")), "dt-1066");
        history = Run(history, new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null));

        List<HistoryDate> dates = StateLosses.LossDates(history, "at-states", "st-burgundy", "dt-1600");
        Assert.Equal(new[] { "dt-1477", "dt-1066" }, dates.ConvertAll(date => date.Id));
        StateLossesAt early = StateLosses.Find(history, "at-states", "st-burgundy", "dt-1066", "dt-1600");
        Assert.Equal(new LostSubstate("st-dijon", "lk-sub", null), Assert.Single(early.Substates));
        Assert.Equal(new[] { "pv-2" }, early.ItemIds);
        Assert.Equal(new[] { "st-france" }, early.HolderIds);
        Assert.Equal(new[] { "st-savoy" }, StateLosses.Find(history, "at-states", "st-burgundy", "dt-1477", "dt-1600").HolderIds);

        // Releasing for 1066 gives back Dijon (independent until then) and pv-2 (from France).
        TimedAttributes released = Run(history,
            new ReleaseStateCommand("at-states", "st-burgundy", "dt-1600", "dt-1066", new[] { "st-dijon" }, true));
        Assert.Equal("st-burgundy", StateAt(released, "dt-1600", "st-dijon").UpperId);
        Assert.Equal("st-burgundy", ValueAt(released, "dt-1600", "pv-2"));
        Assert.Equal("st-savoy", ValueAt(released, "dt-1600", "ct-1"));
    }

    [Fact]
    public void A_release_finds_the_absorption_and_gives_back_what_was_ticked()
    {
        TimedAttributes absorbed = Run(Map(), new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null));
        List<HistoryDate> dates = StateLosses.LossDates(absorbed, "at-states", "st-burgundy", "dt-1600");
        Assert.Equal(new[] { "dt-1477" }, dates.ConvertAll(date => date.Id));
        Assert.Empty(StateLosses.LossDates(absorbed, "at-states", "st-burgundy", "dt-1477"));

        StateLossesAt losses = StateLosses.Find(absorbed, "at-states", "st-burgundy", "dt-1477", "dt-1600");
        Assert.Equal(new LostSubstate("st-dijon", "lk-sub", "st-savoy"), Assert.Single(losses.Substates));
        Assert.Equal(new[] { "ct-1", "pv-2" }, losses.ItemIds);

        TimedAttributes released = Run(absorbed,
            new ReleaseStateCommand("at-states", "st-burgundy", "dt-1600", "dt-1477", new[] { "st-dijon" }, true));
        Assert.Equal("st-burgundy", StateAt(released, "dt-1600", "st-dijon").UpperId);
        Assert.Equal("lk-sub", StateAt(released, "dt-1600", "st-dijon").KindId);
        Assert.Null(StateAt(released, "dt-1600", "st-burgundy").UpperId);
        Assert.Equal("st-burgundy", ValueAt(released, "dt-1600", "pv-2"));
        Assert.Equal("st-burgundy", ValueAt(released, "dt-1600", "ct-1"));

        // In between, Burgundy is still absorbed.
        Assert.Equal("st-savoy", StateAt(released, "dt-1500", "st-dijon").UpperId);
        Assert.Equal("st-savoy", ValueAt(released, "dt-1500", "pv-2"));
    }

    [Fact]
    public void Unticked_substates_and_provinces_stay_with_the_absorber()
    {
        TimedAttributes absorbed = Run(Map(), new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", "lk-vassal"));
        TimedAttributes released = Run(absorbed,
            new ReleaseStateCommand("at-states", "st-burgundy", "dt-1600", "dt-1477", new string[0], false));
        Assert.Null(StateAt(released, "dt-1600", "st-burgundy").UpperId);
        Assert.Equal("st-savoy", StateAt(released, "dt-1600", "st-dijon").UpperId);

        // Kept as a vassal, Burgundy lost no province: nothing to give back.
        Assert.Empty(StateLosses.Find(absorbed, "at-states", "st-burgundy", "dt-1477", "dt-1600").ItemIds);
    }

    [Fact]
    public void What_moved_on_after_the_absorption_is_not_offered_back()
    {
        TimedAttributes absorbed = Run(Map(), new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null));

        // In 1500, France takes Dijon from Savoy, and pv-2 too.
        TimedAttributes moved = Run(absorbed, new SetStateLinkCommand("at-states", "st-dijon", "st-france", "lk-sub", "dt-1500"));
        AttributeBook at1500 = moved.StateAt("dt-1500");
        moved = moved.WithEdit(at1500, at1500.WithValue("at-states", "pv-2", AttributeValue.FromState("st-france")), "dt-1500");

        StateLossesAt losses = StateLosses.Find(moved, "at-states", "st-burgundy", "dt-1477", "dt-1600");
        Assert.Empty(losses.Substates);
        Assert.Equal(new[] { "ct-1" }, losses.ItemIds);

        // Releasing still frees Burgundy and gives back only the city.
        TimedAttributes released = Run(moved,
            new ReleaseStateCommand("at-states", "st-burgundy", "dt-1600", "dt-1477", new[] { "st-dijon" }, true));
        Assert.Equal("st-france", StateAt(released, "dt-1600", "st-dijon").UpperId);
        Assert.Equal("st-france", ValueAt(released, "dt-1600", "pv-2"));
        Assert.Equal("st-burgundy", ValueAt(released, "dt-1600", "ct-1"));
    }

    [Fact]
    public void A_release_with_nothing_to_do_or_a_wrong_date_is_refused()
    {
        // Savoy is independent and lost nothing.
        Assert.NotNull(new ReleaseStateCommand("at-states", "st-savoy", "dt-1600", null, new string[0], true).Apply(Map()).RefusalReason);

        // A release before (or at) the absorption date.
        TimedAttributes absorbed = Run(Map(), new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null));
        Assert.NotNull(new ReleaseStateCommand("at-states", "st-burgundy", "dt-1477", "dt-1477", new string[0], true).Apply(absorbed).RefusalReason);
        Assert.Empty(StateLosses.Find(absorbed, "at-states", "st-burgundy", "dt-1477", "dt-1066").ItemIds);

        // Without an absorption date, a vassal is just made independent.
        TimedAttributes freed = Run(Map(), new ReleaseStateCommand("at-states", "st-burgundy", "dt-1477", null, new string[0], true));
        Assert.Null(StateAt(freed, "dt-1477", "st-burgundy").UpperId);
        Assert.Equal("st-burgundy", StateAt(freed, "dt-1477", "st-dijon").UpperId);
    }

    [Fact]
    public void Absorb_and_release_are_one_undo_step_each()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        string id = editor.Map.Provinces[0].Id;
        Assert.True(editor.Execute(new CreateAttributeCommand(StateModelTests.Realms())).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-states", new[] { id }, AttributeValue.FromState("st-burgundy"))).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1477", "Year 1477", 1477))).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1600", "Year 1600", 1600))).WasDone);

        Assert.True(editor.Execute(new AbsorbStateCommand("at-states", "st-savoy", "st-burgundy", "dt-1477", null)).WasDone);
        Assert.Equal("st-savoy", editor.Timed.ValueAt("at-states", id, "dt-1477")!.ChoiceId);
        Assert.True(editor.Execute(new ReleaseStateCommand("at-states", "st-burgundy", "dt-1600", "dt-1477", new[] { "st-dijon" }, true)).WasDone);
        Assert.Equal("st-burgundy", editor.Timed.ValueAt("at-states", id, "dt-1600")!.ChoiceId);

        editor.Undo();
        Assert.Equal("st-savoy", editor.Timed.ValueAt("at-states", id, "dt-1600")!.ChoiceId);
        editor.Undo();
        Assert.Equal("st-burgundy", editor.Timed.ValueAt("at-states", id, "dt-1600")!.ChoiceId);
        Assert.Equal("st-burgundy", editor.Timed.StateAt("dt-1600").Find("at-states")!.FindState("st-dijon")!.UpperId);
    }
}
