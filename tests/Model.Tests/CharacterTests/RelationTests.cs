// RelationTests.cs
//
// WHAT: relations between states and leagues in the model (format 1.19):
// spans (start included, end excluded; overlaps; words); a state's ties at
// a number through relations and leagues (leaving and joining again); the
// rules (a state with itself, an unknown kind, ending before starting, a
// state twice in one league at once); the commands, each one undo step
// (removing a kind takes its relations and leagues); removing a state
// takes its relations and stays in the same undo step.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class RelationTests
{
    internal static readonly RelationKind Alliance = new RelationKind("rk-ally", "Alliance", new MapColour(30, 136, 229));
    internal static readonly RelationKind War = new RelationKind("rk-war", "War", new MapColour(229, 57, 53));

    // France and Burgundy allied from 1200 to 1250; France at war with Savoy from 1240; the
    // League of the Rhone (an alliance): France from 1100, Paris 1100 to 1150 then again from 1220.
    internal static CharacterBook Book()
    {
        League rhone = new League("lg-rhone", "League of the Rhone", "rk-ally", new[]
        {
            new LeagueMember("st-france") { Span = new DatedSpan(1100, null) },
            new LeagueMember("st-paris") { Span = new DatedSpan(1100, 1150) },
            new LeagueMember("st-paris") { Span = new DatedSpan(1220, null) },
        });
        return CharacterBook.Empty.WithRelationKind(Alliance).WithRelationKind(War)
            .WithRelation(new StateRelation("rl-pact", "rk-ally", "st-france", "st-burgundy") { Span = new DatedSpan(1200, 1250) })
            .WithRelation(new StateRelation("rl-war", "rk-war", "st-savoy", "st-france") { Span = new DatedSpan(1240, null) })
            .WithLeague(rhone);
    }

    [Fact]
    public void A_span_includes_its_start_and_excludes_its_end()
    {
        DatedSpan span = new DatedSpan(1200, 1250);
        Assert.False(span.Covers(1199));
        Assert.True(span.Covers(1200));
        Assert.True(span.Covers(1249.5));
        Assert.False(span.Covers(1250));
        Assert.True(DatedSpan.Always.Covers(double.NegativeInfinity));
        Assert.False(new DatedSpan(1200, null).Covers(double.NegativeInfinity));  // the starting values come before 1200
        Assert.True(new DatedSpan(null, 1250).Covers(double.NegativeInfinity));

        Assert.False(span.Overlaps(new DatedSpan(1250, 1300)));  // the end is excluded
        Assert.True(span.Overlaps(new DatedSpan(1240, null)));
        Assert.True(span.Overlaps(DatedSpan.Always));
        Assert.False(new DatedSpan(null, 1100).Overlaps(new DatedSpan(1100, null)));

        Assert.Equal("1200 to 1250", span.InWords);
        Assert.Equal("from 1200", new DatedSpan(1200, null).InWords);
        Assert.Equal("until -5.5", new DatedSpan(null, -5.5).InWords);
        Assert.Equal("always", DatedSpan.Always.InWords);
        Assert.True(new DatedSpan(10, 5).CoversNothing);
        Assert.True(new DatedSpan(10, 10).CoversNothing);  // the end is excluded: nothing is covered
        Assert.False(new DatedSpan(10, null).CoversNothing);
        Assert.Throws<ArgumentException>(() => new StateRelation("rl-1", "rk-1", "st-a", "st-b") { Span = new DatedSpan(double.NaN, null) });
    }

    [Fact]
    public void Ties_come_from_relations_and_leagues_at_the_number()
    {
        CharacterBook book = Book();

        // 1245: allied with Burgundy, at war with Savoy, and Paris through the league.
        List<RelationTie> ties = book.TiesAt("st-france", 1245);
        Assert.Equal(new[] { "st-burgundy", "st-savoy", "st-paris" }, ties.ConvertAll(tie => tie.PartnerStateId));
        Assert.Equal(new[] { "rk-ally", "rk-war", "rk-ally" }, ties.ConvertAll(tie => tie.Kind.Id));
        Assert.Null(ties[0].League);
        Assert.Equal("lg-rhone", ties[2].League!.Id);

        // Both ways: Savoy sees France.
        Assert.Equal("st-france", Assert.Single(book.TiesAt("st-savoy", 1300)).PartnerStateId);

        // Paris left the league in 1150 and came back in 1220.
        Assert.Single(book.TiesAt("st-paris", 1149));
        Assert.Empty(book.TiesAt("st-paris", 1150));
        Assert.Single(book.TiesAt("st-paris", 1220));

        // The starting values: nothing had begun.
        Assert.Empty(book.TiesAt("st-france", double.NegativeInfinity));

        Assert.Equal(new[] { "rl-pact", "rl-war" }, book.RelationsOf("st-france").ConvertAll(relation => relation.Id));
        Assert.Single(book.LeaguesOf("st-paris"));
        Assert.Empty(book.LeaguesOf("st-savoy"));
    }

    [Fact]
    public void The_rules_refuse_broken_relations_and_leagues()
    {
        CharacterBook book = Book();
        ArgumentException self = Assert.Throws<ArgumentException>(() => book.WithRelation(new StateRelation("rl-x", "rk-ally", "st-a", "st-a")));
        Assert.Contains("joins a state to itself", self.Message);
        Assert.Throws<ArgumentException>(() => book.WithRelation(new StateRelation("rl-x", "rk-none", "st-a", "st-b")));
        Assert.Throws<ArgumentException>(() => book.WithRelation(new StateRelation("rl-pact", "rk-ally", "st-a", "st-b")));  // same ID
        Assert.Throws<ArgumentException>(() => book.WithRelation(new StateRelation("rl-x", "rk-ally", "st-a", "st-b") { Span = new DatedSpan(5, 1) }));
        Assert.Throws<ArgumentException>(() => book.WithRelationKind(new RelationKind("rk-war", "Feud", new MapColour(0, 0, 0))));

        // Paris joins again while it is a member: twice at once.
        League rhone = book.FindLeague("lg-rhone")!;
        ArgumentException twice = Assert.Throws<ArgumentException>(() =>
            book.WithLeagueChanged(rhone.WithMember(new LeagueMember("st-paris") { Span = new DatedSpan(1300, null) })));
        Assert.Contains("is a member twice at once", twice.Message);

        // Leaving at the very number it joined at covers nothing: refused.
        ArgumentException empty = Assert.Throws<ArgumentException>(() =>
            book.WithLeagueChanged(rhone.WithMemberAt(2, new LeagueMember("st-paris") { Span = new DatedSpan(1220, 1220) })));
        Assert.Contains("before or when it joins", empty.Message);
        Assert.Throws<ArgumentException>(() => book.WithRelation(new StateRelation("rl-y", "rk-ally", "st-a", "st-b") { Span = new DatedSpan(7, 7) }));

        // A state that is gone is kept and ignored, not refused.
        Assert.Single(book.WithRelation(new StateRelation("rl-x", "rk-ally", "st-gone", "st-france")).TiesAt("st-gone", 0));
    }

    [Fact]
    public void Commands_change_kinds_relations_and_leagues_one_undo_step_each()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddRelationKindCommand(Alliance)).WasDone);
        Assert.False(editor.Execute(new AddRelationKindCommand(Alliance)).WasDone);  // the same ID twice
        Assert.True(editor.Execute(new ChangeRelationKindCommand(Alliance with { Name = "Pact" })).WasDone);
        Assert.Equal("Pact", editor.Characters.FindRelationKind("rk-ally")!.Name);

        StateRelation pact = new StateRelation("rl-1", "rk-ally", "st-france", "st-savoy") { Span = new DatedSpan(1200, null) };
        Assert.True(editor.Execute(new AddStateRelationCommand(pact)).WasDone);
        CommandResult self = editor.Execute(new AddStateRelationCommand(new StateRelation("rl-2", "rk-ally", "st-france", "st-france")));
        Assert.Contains("with itself", self.RefusalReason);
        Assert.False(editor.Execute(new AddStateRelationCommand(new StateRelation("rl-2", "rk-war", "st-france", "st-savoy"))).WasDone);
        Assert.True(editor.Execute(new ChangeStateRelationCommand(pact with { Span = new DatedSpan(1200, 1250) })).WasDone);
        Assert.Equal(1250, editor.Characters.FindRelation("rl-1")!.Span.End);
        CommandResult backwards = editor.Execute(new ChangeStateRelationCommand(pact with { Span = new DatedSpan(1200, 1100) }));
        Assert.Contains("The end (1100) must come after the start (1200)", backwards.RefusalReason);

        League league = new League("lg-1", "Rhone", "rk-ally", new[] { new LeagueMember("st-france") });
        Assert.True(editor.Execute(new AddLeagueCommand(league)).WasDone);
        Assert.True(editor.Execute(new ChangeLeagueCommand(league.WithMember(new LeagueMember("st-savoy") { Span = new DatedSpan(1210, null) }), "Join league")).WasDone);
        Assert.Equal("Join league", editor.Undo());
        Assert.Single(editor.Characters.FindLeague("lg-1")!.Members);
        editor.Redo();

        // Removing the kind takes the relation and the league; undo brings all back.
        Assert.True(editor.Execute(new RemoveRelationKindCommand("rk-ally")).WasDone);
        Assert.True(editor.Characters.IsEmpty);
        Assert.Equal("Remove kind of relation", editor.Undo());
        Assert.Single(editor.Characters.Relations);
        Assert.Equal(2, editor.Characters.FindLeague("lg-1")!.Members.Count);

        Assert.True(editor.Execute(new RemoveStateRelationCommand("rl-1")).WasDone);
        Assert.True(editor.Execute(new RemoveLeagueCommand("lg-1")).WasDone);
        Assert.False(editor.Execute(new RemoveLeagueCommand("lg-1")).WasDone);
        Assert.False(editor.Execute(new RemoveStateRelationCommand("rl-1")).WasDone);
    }

    [Fact]
    public void Removing_a_state_removes_its_relations_and_stays_in_the_same_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        Assert.True(editor.Execute(new CreateAttributeCommand(StateModelTests.Realms())).WasDone);
        CharacterBook book = Book();
        Assert.True(editor.Execute(new AddRelationKindCommand(Alliance)).WasDone);
        Assert.True(editor.Execute(new AddRelationKindCommand(War)).WasDone);
        foreach (StateRelation relation in book.Relations)
        {
            Assert.True(editor.Execute(new AddStateRelationCommand(relation)).WasDone);
        }

        Assert.True(editor.Execute(new AddLeagueCommand(book.Leagues[0])).WasDone);

        // Paris is removed: its two stays go, the league stays; France's relations stay.
        Assert.True(editor.Execute(new RemoveStateCommand("at-states", "st-paris")).WasDone);
        Assert.Equal(new[] { "st-france" }, new List<LeagueMember>(editor.Characters.FindLeague("lg-rhone")!.Members).ConvertAll(member => member.StateId));
        Assert.Equal(2, editor.Characters.Relations.Count);
        Assert.Equal("Remove state", editor.Undo());
        Assert.Equal(3, editor.Characters.FindLeague("lg-rhone")!.Members.Count);

        // Savoy is removed: its war goes.
        Assert.True(editor.Execute(new RemoveStateCommand("at-states", "st-savoy")).WasDone);
        Assert.Equal("rl-pact", Assert.Single(editor.Characters.Relations).Id);
    }
}
