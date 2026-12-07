// MakeStatesTests.cs
//
// WHAT: "Make states" (MakeStatesCommand): a category such as "Owner"
// becomes one state per choice, with the same name and colour, and every
// province and city gets that state at the start and at every date where
// the category changes; the category stays. Into an existing States
// attribute: its states stay, the category's provinces take the category's
// history there, the others keep theirs. Refused: a missing or empty
// category, a missing target. One undo step through MapEditor.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class MakeStatesTests
{
    private static readonly MapColour Gold = new MapColour(230, 180, 0);
    private static readonly MapColour Teal = new MapColour(0, 150, 140);

    // Owner: Runios and Westmarch. pv-1 Runios, then Westmarch from 1200;
    // pv-2 Westmarch, then nobody from 1300; city ct-1 Runios; pv-3 no owner.
    // The map also has the States attribute of StateModelTests (pv-3 in Savoy, pv-1 in Dijon).
    private static TimedAttributes Map()
    {
        AttributeDefinition owner = AttributeDefinition.MakeCategory("at-owner", "Owner", new[]
        {
            new CategoryChoice("cc-runios", "Runios", Gold),
            new CategoryChoice("cc-west", "Westmarch", Teal),
        });
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(owner).WithNewAttribute(StateModelTests.Realms())
            .WithValue("at-owner", "pv-1", AttributeValue.FromChoice("cc-runios"))
            .WithValue("at-owner", "pv-2", AttributeValue.FromChoice("cc-west"))
            .WithValue("at-owner", "ct-1", AttributeValue.FromChoice("cc-runios"))
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-dijon"))
            .WithValue("at-states", "pv-3", AttributeValue.FromState("st-savoy"));
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-1200", "Year 1200", 1200),
            new HistoryDate("dt-1300", "Year 1300", 1300),
        });
        ChangeLog log = ChangeLog.Empty
            .WithChange("at-owner", "pv-1", new ValueChange("dt-1200", AttributeValue.FromChoice("cc-west")))
            .WithChange("at-owner", "pv-2", new ValueChange("dt-1300", null));
        return new TimedAttributes(starting, timeline, log);
    }

    private static TimedAttributes Run(TimedAttributes history, ITimeCommand command)
    {
        TimeEdit edit = command.Apply(history);
        Assert.Null(edit.RefusalReason);
        return edit.History!;
    }

    // The name of the state an item is in at a date, or null.
    private static string? StateNameAt(TimedAttributes history, string attributeId, string? dateId, string itemId)
    {
        AttributeBook book = history.StateAt(dateId);
        string? stateId = book.ValueOf(attributeId, itemId)?.ChoiceId;
        return stateId == null ? null : book.Find(attributeId)!.FindState(stateId)!.Name;
    }

    [Fact]
    public void Each_choice_becomes_a_state_with_the_same_provinces_at_every_date()
    {
        TimedAttributes made = Run(Map(), new MakeStatesCommand("at-owner", null, "at-new", "Owner (states)"));
        AttributeDefinition states = made.Starting.Find("at-new")!;
        Assert.Equal(AttributeKind.States, states.Kind);
        Assert.Equal("Owner (states)", states.Name);
        Assert.Equal(new[] { "Runios", "Westmarch" }, new List<PoliticalState>(states.States).ConvertAll(state => state.Name));
        Assert.Equal(Gold, states.States[0].Colour);
        Assert.All(states.States, state => Assert.Null(state.UpperId));

        Assert.Equal("Runios", StateNameAt(made, "at-new", null, "pv-1"));
        Assert.Equal("Westmarch", StateNameAt(made, "at-new", "dt-1200", "pv-1"));
        Assert.Equal("Westmarch", StateNameAt(made, "at-new", "dt-1200", "pv-2"));
        Assert.Null(StateNameAt(made, "at-new", "dt-1300", "pv-2"));
        Assert.Equal("Runios", StateNameAt(made, "at-new", "dt-1300", "ct-1"));
        Assert.Null(StateNameAt(made, "at-new", "dt-1300", "pv-3"));

        // The category stays as it was.
        Assert.Equal("cc-west", made.StateAt("dt-1200").ValueOf("at-owner", "pv-1")!.ChoiceId);
    }

    [Fact]
    public void Into_an_existing_states_attribute_the_category_provinces_take_its_history_and_the_others_keep_theirs()
    {
        TimedAttributes made = Run(Map(), new MakeStatesCommand("at-owner", "at-states", "at-unused", "Unused"));
        AttributeDefinition states = made.Starting.Find("at-states")!;
        Assert.Equal(7, states.States.Count);
        Assert.Null(made.Starting.Find("at-unused"));
        Assert.Equal("Runios", StateNameAt(made, "at-states", null, "pv-1"));
        Assert.Equal("Westmarch", StateNameAt(made, "at-states", "dt-1200", "pv-1"));
        Assert.Equal("Savoy", StateNameAt(made, "at-states", "dt-1300", "pv-3"));
    }

    [Fact]
    public void A_missing_or_empty_category_or_a_missing_target_is_refused()
    {
        TimedAttributes map = Map();
        Assert.NotNull(new MakeStatesCommand("at-gone", null, "at-new", "S").Apply(map).RefusalReason);
        Assert.NotNull(new MakeStatesCommand("at-states", null, "at-new", "S").Apply(map).RefusalReason);
        Assert.NotNull(new MakeStatesCommand("at-owner", "at-gone", "at-new", "S").Apply(map).RefusalReason);
        Assert.NotNull(new MakeStatesCommand("at-owner", "at-owner", "at-new", "S").Apply(map).RefusalReason);
        Assert.NotNull(new MakeStatesCommand("at-owner", null, "at-states", "S").Apply(map).RefusalReason);

        TimedAttributes empty = new TimedAttributes(
            AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeCategory("at-e", "Empty", new List<CategoryChoice>())),
            Timeline.Empty, ChangeLog.Empty);
        Assert.NotNull(new MakeStatesCommand("at-e", null, "at-new", "S").Apply(empty).RefusalReason);
    }

    [Fact]
    public void Make_states_is_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-owner", "Owner",
            new[] { new CategoryChoice("cc-1", "Runios", Gold) }))).WasDone);
        Assert.True(editor.Execute(new MakeStatesCommand("at-owner", null, "at-new", "States")).WasDone);
        Assert.NotNull(editor.Timed.Starting.Find("at-new"));
        editor.Undo();
        Assert.Null(editor.Timed.Starting.Find("at-new"));
        Assert.NotNull(editor.Timed.Starting.Find("at-owner"));
    }
}
