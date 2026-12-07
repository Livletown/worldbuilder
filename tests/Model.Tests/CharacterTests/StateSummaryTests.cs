// StateSummaryTests.cs
//
// WHAT: what the state panel says about a state (StateSummary and
// RulerSummaries, subset 1.9, 0.39.0): which state is shown for a province
// on each map mode, the rulers at a number (life, start of the holding,
// lineage, spouses), co-rulers beyond the limit, the leagues and states
// under it, and only the attributes the user chose, in the book's order.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Tests.AttributeTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class StateSummaryTests
{
    // France (top), Burgundy (vassal), Dijon (substate of Burgundy), Paris (substate of France), Savoy (top).
    private static readonly AttributeDefinition Realms = StateModelTests.Realms();

    private static readonly string[] Nothing = new string[0];

    // Burgundy's dukes: Philip from 1090 (born 1050, House Valois, married to
    // Margaret in 1080), then Odo from 1120. The political system is set for
    // Burgundy; Faith for Philip. Burgundy is in the Northern League 1100-1200.
    internal static CharacterBook Book()
    {
        Lineage valois = new Lineage("ln-valois", "Valois", new MapColour(30, 60, 200)) { Label = "House" };
        Character philip = new Character("ch-philip", "Philip the Bold") { Birth = new CharacterDate(1050, ""), LineageId = "ln-valois" };
        Character margaret = new Character("ch-margaret", "Margaret") { Birth = new CharacterDate(1055, ""), Death = new CharacterDate(1110, "") };
        Character odo = new Character("ch-odo", "Odo") { Birth = new CharacterDate(1085, "") };
        return StateAttributeTests.Book()
            .WithCharacterAttribute(CharacterAttributeTests.Faith())
            .WithLineage(valois)
            .WithAdded(philip)
            .WithAdded(margaret)
            .WithAdded(odo)
            .WithMarriage(new Marriage("mg-1", "ch-philip", "ch-margaret") { Married = new CharacterDate(1080, "") })
            .WithCharacterValue("ch-philip", "at-faith", null, AttributeValue.FromChoice("cf-sun"))
            .WithStateValue("st-burgundy", "at-system", null, AttributeValue.FromChoice("cs-monarchy"))
            .WithFunction(new StateFunction("fn-duke", "st-burgundy", "Duke of Burgundy") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-steward", "st-burgundy", "Steward"))
            .WithHolding(new Holding("hd-1", "ch-philip", "fn-duke") { Start = 1090, End = 1120 })
            .WithHolding(new Holding("hd-2", "ch-odo", "fn-duke") { Start = 1120 })
            .WithHolding(new Holding("hd-3", "ch-odo", "fn-steward") { Start = 1100 })
            .WithRelationKind(new RelationKind("rk-alliance", "Alliance", new MapColour(0, 128, 0)))
            .WithLeague(new League("lg-north", "Northern League", "rk-alliance", new[]
            {
                new LeagueMember("st-burgundy") { Span = new DatedSpan(1100, 1200) },
                new LeagueMember("st-savoy"),
            }));
    }

    [Fact]
    public void The_state_shown_follows_the_level_of_the_map_mode()
    {
        // Any other mode: the province's own state.
        Assert.Equal("st-dijon", StateSummary.StateFor(Realms, "st-dijon", null));
        Assert.Equal("st-burgundy", StateSummary.StateFor(Realms, "st-dijon", "rulers"));  // the vassal Burgundy is drawn in its own colour

        // Top states: Dijon's chain goes up to Burgundy, a vassal drawn in its own colour, which stops there.
        Assert.Equal(Realms.StateShownOnLevel("st-dijon", 0)!.Id, StateSummary.StateFor(Realms, "st-dijon", StateLevels.KeyOf(0)));
        Assert.Equal("st-france", StateSummary.StateFor(Realms, "st-paris", StateLevels.KeyOf(0)));
        Assert.Equal("st-france", StateSummary.StateFor(Realms, "st-paris", FunctionMapModes.StateValueKeyOf("at-system", 0)));
        Assert.Equal("st-paris", StateSummary.StateFor(Realms, "st-paris", StateLevels.KeyOf(1)));

        // The rulers' modes colour a province by its top state's ruler: the panel shows that state.
        Assert.Equal("st-france", StateSummary.StateFor(Realms, "st-paris", FunctionMapModes.RulersKey));
        Assert.Equal("st-france", StateSummary.StateFor(Realms, "st-paris", FunctionMapModes.RulersLineageKey));
        Assert.Equal("st-france", StateSummary.StateFor(Realms, "st-paris", "ruler-value:at-faith"));
        Assert.Equal("st-paris", StateSummary.StateFor(Realms, "st-paris", FunctionMapModes.HoldersPrefix + "Count"));

        // No state, or a state that no longer exists.
        Assert.Null(StateSummary.StateFor(Realms, null, null));
        Assert.Null(StateSummary.StateFor(Realms, "st-gone", null));
    }

    [Fact]
    public void A_ruler_is_described_at_the_number_looked_at()
    {
        StateSummary summary = StateSummary.Make(Realms, "st-burgundy", Book(), 1100, Nothing)!;
        Assert.Equal("Duke of Burgundy", summary.HeadFunctionName);
        RulerSummary philip = Assert.Single(summary.Rulers);
        Assert.Equal("Philip the Bold", philip.Name);
        Assert.Equal("alive, 50", philip.LifeInWords);
        Assert.Equal(1090, philip.Since);
        Assert.Equal("House Valois", philip.LineageName);
        Assert.Equal(new MapColour(30, 60, 200), philip.LineageColour);
        Assert.Equal(new[] { "Margaret" }, philip.Spouses);
        Assert.Equal(CharacterColours.Of("ch-philip"), philip.Colour);
        Assert.Empty(philip.Lines);  // no attribute chosen
        Assert.Equal(0, summary.MoreRulers);

        // Margaret died in 1110: no spouse any more. Odo rules from 1120, without a lineage.
        Assert.Empty(StateSummary.Make(Realms, "st-burgundy", Book(), 1115, Nothing)!.Rulers[0].Spouses);
        RulerSummary odo = StateSummary.Make(Realms, "st-burgundy", Book(), 1130, Nothing)!.Rulers[0];
        Assert.Equal(("Odo", 1120.0, (string?)null), (odo.Name, odo.Since!.Value, odo.LineageName));

        // Before the first duke: the function exists, nobody holds it.
        StateSummary early = StateSummary.Make(Realms, "st-burgundy", Book(), 1000, Nothing)!;
        Assert.Equal("Duke of Burgundy", early.HeadFunctionName);
        Assert.Empty(early.Rulers);

        // France has no head-of-state function.
        Assert.Null(StateSummary.Make(Realms, "st-france", Book(), 1100, Nothing)!.HeadFunctionName);
    }

    [Fact]
    public void Spouses_count_from_the_marriage_until_a_divorce()
    {
        CharacterBook book = Book().WithMarriageChanged(new Marriage("mg-1", "ch-philip", "ch-margaret")
        {
            Married = new CharacterDate(1080, ""),
            Divorced = new CharacterDate(1095, ""),
        });
        Assert.Empty(RulerSummaries.SpousesAt("ch-philip", book, 1079));
        Assert.Equal(new[] { "Margaret" }, RulerSummaries.SpousesAt("ch-philip", book, 1080));
        Assert.Empty(RulerSummaries.SpousesAt("ch-philip", book, 1095));
    }

    [Fact]
    public void Co_rulers_beyond_the_limit_are_counted()
    {
        CharacterBook book = Book().WithFunctionChanged(new StateFunction("fn-duke", "st-burgundy", "Duke of Burgundy") { IsHeadOfState = true, Seats = 9 });
        for (int i = 0; i < 5; i++)
        {
            book = book.WithAdded(new Character("ch-co" + i, "Co " + i))
                .WithHolding(new Holding("hd-co" + i, "ch-co" + i, "fn-duke") { Start = 1000 });
        }

        StateSummary summary = StateSummary.Make(Realms, "st-burgundy", book, 1100, Nothing)!;
        Assert.Equal(StateSummary.MostRulers, summary.Rulers.Count);
        Assert.Equal(6 - StateSummary.MostRulers, summary.MoreRulers);  // Philip and five co-rulers
    }

    [Fact]
    public void Only_the_chosen_attributes_are_listed_in_the_order_of_the_book()
    {
        string[] chosen = { "at-faith", "at-levy", "at-system", "at-gone" };
        StateSummary summary = StateSummary.Make(Realms, "st-burgundy", Book(), 1100, chosen)!;
        Assert.Equal(new[] { "Political system", "Levy" }, new List<SummaryLine>(summary.Lines).ConvertAll(line => line.Name));
        Assert.Equal("Monarchy", summary.Lines[0].Value);
        Assert.Equal(new MapColour(140, 40, 170), summary.Lines[0].Colour);
        Assert.Equal("500", summary.Lines[1].Value);  // Burgundy's levy from 1100
        Assert.NotNull(summary.Lines[1].Colour);
        SummaryLine before = StateSummary.Make(Realms, "st-burgundy", Book(), 1099, chosen)!.Lines[1];
        Assert.Equal(("(none)", (MapColour?)null), (before.Value, before.Colour));
        SummaryLine faith = Assert.Single(summary.Rulers[0].Lines);
        Assert.Equal(("Faith", "Sun Church"), (faith.Name, faith.Value));
    }

    [Fact]
    public void Leagues_and_states_under_it_are_counted_at_the_number()
    {
        StateSummary inLeague = StateSummary.Make(Realms, "st-burgundy", Book(), 1150, Nothing)!;
        Assert.Equal(new[] { "Northern League" }, inLeague.Leagues);
        Assert.Equal(1, inLeague.SubstateCount);  // Dijon
        Assert.Empty(StateSummary.Make(Realms, "st-burgundy", Book(), 1250, Nothing)!.Leagues);
        Assert.Equal(2, StateSummary.Make(Realms, "st-france", Book(), 1150, Nothing)!.SubstateCount);  // Burgundy and Paris
        Assert.Null(StateSummary.Make(Realms, "st-gone", Book(), 1150, Nothing));
    }

    [Fact]
    public void The_state_panel_list_of_the_look_adds_and_removes_IDs()
    {
        Labels.MapLook look = Labels.MapLook.Default;
        Assert.True(look.ShowStatePanel);
        Labels.MapLook with = look.WithStatePanelAttribute("at-faith", true).WithStatePanelAttribute("at-system", true);
        Assert.Equal(new[] { "at-faith", "at-system" }, with.StatePanelAttributes);
        Assert.Same(with, with.WithStatePanelAttribute("at-faith", true));  // already there: unchanged
        Assert.False(with.SameAs(look));
        Assert.True(with.WithStatePanelAttribute("at-faith", false).WithStatePanelAttribute("at-system", false).SameAs(look));
        Assert.False((look with { ShowStatePanel = false }).SameAs(look));
        Assert.Empty(look.StatePanelAttributes);  // the default look was never changed
    }
}
