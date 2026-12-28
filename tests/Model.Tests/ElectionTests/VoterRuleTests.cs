// VoterRuleTests.cs
//
// WHAT: checks the blocks of "who can vote": what they mean, how they are moved,
// and the sentence that says them.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the rule of blocks (see the file header).</summary>
public sealed class VoterRuleTests
{
    private static readonly RuleIs Man = new RuleIs("sex", new[] { "man" });
    private static readonly RuleIs NotYoung = new RuleIs("age", new[] { "young" }, isNot: true);
    private static readonly RuleIs Owner = new RuleIs("land", new[] { "owner" });

    private static RuleGroup All(params VoterRule[] blocks) => new RuleGroup(RuleGroupKind.All, blocks);

    private static RuleGroup Any(params VoterRule[] blocks) => new RuleGroup(RuleGroupKind.Any, blocks);

    private static RuleGroup NoneOf(params VoterRule[] blocks) => new RuleGroup(RuleGroupKind.None, blocks);

    // What the rule says about someone with these values.
    private static bool? Fits(VoterRule rule, string sex, string age, string land)
    {
        return rule.Fits(trait => trait switch { "sex" => sex, "age" => age, "land" => land, _ => null });
    }

    /// <summary>The owner's kind of rule: a man, and either grown up or a landowner.</summary>
    [Fact]
    public void Blocks_in_blocks_are_read_from_the_inside_out()
    {
        RuleGroup rule = All(Man, Any(NotYoung, Owner));
        Assert.True(Fits(rule, "man", "old", "none"));
        Assert.True(Fits(rule, "man", "young", "owner"));
        Assert.False(Fits(rule, "man", "young", "none"));
        Assert.False(Fits(rule, "woman", "old", "owner"));
        Assert.False(Fits(NoneOf(Man, Owner), "man", "old", "none"));
        Assert.True(Fits(NoneOf(Man, Owner), "woman", "old", "none"));
    }

    /// <summary>A rule being built must not take the vote from everybody.</summary>
    [Fact]
    public void Blocks_not_finished_say_nothing()
    {
        RuleIs nothingChosen = new RuleIs("sex", Array.Empty<string>());
        RuleIs noSuchTrait = new RuleIs("wealth", new[] { "rich" });
        Assert.Null(Fits(RuleGroup.Everybody, "man", "old", "none"));
        Assert.Null(Fits(All(nothingChosen, noSuchTrait, Any(), NoneOf()), "man", "old", "none"));
        Assert.False(Fits(Any(nothingChosen, Owner), "man", "old", "none"));
        Assert.True(Fits(All(nothingChosen, Man), "man", "old", "none"));
    }

    /// <summary>Dragging a block down in its own group must land between the right neighbours.</summary>
    [Fact]
    public void A_block_moves_to_the_place_where_it_is_dropped()
    {
        RuleGroup rule = All(Man, NotYoung, Owner);
        Assert.Equal(new VoterRule[] { NotYoung, Man, Owner }, VoterRuleEditing.Put(rule, Man, rule, 2).Blocks);
        Assert.Equal(new VoterRule[] { Man, NotYoung, Owner }, VoterRuleEditing.Put(rule, Man, rule, 1).Blocks);
        Assert.Equal(new VoterRule[] { NotYoung, Owner, Man }, VoterRuleEditing.Put(rule, Man, rule, 3).Blocks);
        Assert.Equal(new VoterRule[] { Owner, Man, NotYoung }, VoterRuleEditing.Put(rule, Owner, rule, 0).Blocks);
    }

    /// <summary>A block goes from one group into another, and is then only there.</summary>
    [Fact]
    public void A_block_moves_into_another_group()
    {
        RuleGroup inner = Any(NotYoung);
        RuleGroup rule = All(Man, inner);
        RuleGroup after = VoterRuleEditing.Put(rule, Man, inner, 1);
        RuleGroup insideAfter = Assert.IsType<RuleGroup>(Assert.Single(after.Blocks));
        Assert.Equal(new VoterRule[] { NotYoung, Man }, insideAfter.Blocks);
        Assert.Equal(2, rule.Blocks.Count);  // the old rule is untouched (undo needs it)
    }

    /// <summary>A group dropped inside itself would disappear with all it holds.</summary>
    [Fact]
    public void A_group_cannot_go_inside_itself()
    {
        RuleGroup deepest = Any(Owner);
        RuleGroup middle = NoneOf(deepest);
        RuleGroup rule = All(Man, middle);
        Assert.Same(rule, VoterRuleEditing.Put(rule, middle, deepest, 0));
        Assert.Same(rule, VoterRuleEditing.Put(rule, middle, middle, 0));
        Assert.Same(rule, VoterRuleEditing.Put(rule, rule, middle, 0));
    }

    /// <summary>Taking out, replacing, and forgetting a removed value.</summary>
    [Fact]
    public void Blocks_are_taken_out_replaced_and_forgotten()
    {
        RuleIs two = new RuleIs("age", new[] { "young", "old" });
        RuleGroup rule = All(Man, Any(two, Owner));
        Assert.Single(VoterRuleEditing.Without(rule, Man).Blocks);
        RuleGroup changed = VoterRuleEditing.Replace(rule, Owner, NotYoung);
        Assert.Same(NotYoung, ((RuleGroup)changed.Blocks[1]).Blocks[1]);

        RuleGroup noYoung = VoterRuleEditing.Forget(rule, "young");
        Assert.Equal(new[] { "old" }, ((RuleIs)((RuleGroup)noYoung.Blocks[1]).Blocks[0]).ValueIds);
        RuleGroup noOwner = VoterRuleEditing.Forget(rule, "owner");
        Assert.Single(((RuleGroup)noOwner.Blocks[1]).Blocks);  // a question without an answer left goes away
        Assert.Single(VoterRuleEditing.Forget(rule, "sex").Blocks);
    }

    /// <summary>The sentence under the blocks.</summary>
    [Fact]
    public void The_rule_is_said_in_words()
    {
        List<Trait> traits = new List<Trait>
        {
            new Trait("sex", "Sex") { Values = new[] { new TraitValue("man", "Man") } },
            new Trait("age", "Age") { Values = new[] { new TraitValue("young", "Under 25") } },
            new Trait("land", "Land") { Values = new[] { new TraitValue("owner", "Owner") } },
        };
        Assert.Equal("Sex is Man, and (Age is not Under 25, or Land is Owner)", VoterRuleWords.Of(All(Man, Any(NotYoung, Owner)), traits));
        Assert.Equal("Everybody", VoterRuleWords.Of(All(Any(), new RuleIs("sex", Array.Empty<string>())), traits));
        Assert.Equal("none of these: (Sex is Man; Land is Owner)", VoterRuleWords.Of(All(NoneOf(Man, Owner)), traits));
        Assert.Equal("Sex is not Man", VoterRuleWords.Of(NoneOf(Man), traits));
    }

    /// <summary>A click on "and", "or" or "not" takes the whole rule in; the next question fills the empty place.</summary>
    [Fact]
    public void A_group_takes_the_rule_in_and_waits_for_a_block()
    {
        RuleGroup one = All(Man);
        Assert.Null(VoterRuleEditing.FirstIncomplete(one));

        RuleGroup or = VoterRuleEditing.Wrap(one, RuleGroupKind.Any);
        Assert.Equal(RuleGroupKind.Any, or.Kind);
        Assert.Same(Man, Assert.Single(or.Blocks));
        Assert.Same(or, VoterRuleEditing.FirstIncomplete(or));
        or = VoterRuleEditing.Put(or, Owner, or, 1);
        Assert.Null(VoterRuleEditing.FirstIncomplete(or));

        // "and" around "or": the outermost group stays "all of", and a second one inside waits for its block.
        RuleGroup and = VoterRuleEditing.Wrap(or, RuleGroupKind.All);
        RuleGroup inner = Assert.IsType<RuleGroup>(Assert.Single(and.Blocks));
        Assert.Same(inner, VoterRuleEditing.FirstIncomplete(and));
        Assert.Same(or, Assert.Single(inner.Blocks));

        RuleGroup deep = one;
        for (int i = 0; i < 20; i++)
        {
            deep = VoterRuleEditing.Wrap(deep, RuleGroupKind.None);
        }

        Assert.Same(deep, VoterRuleEditing.Wrap(deep, RuleGroupKind.None));  // no deeper than the file allows
    }

    /// <summary>One block is taken in where it is, but never deeper than the file allows.</summary>
    [Fact]
    public void A_block_is_taken_in_where_it_is()
    {
        RuleGroup rule = VoterRuleEditing.TakeIn(All(Man, Owner), Owner, RuleGroupKind.None);
        Assert.Same(Man, rule.Blocks[0]);
        Assert.Same(Owner, Assert.Single(Assert.IsType<RuleGroup>(rule.Blocks[1]).Blocks));

        int changes = 0;
        for (RuleGroup before = All(Man); changes < 20; changes++)
        {
            RuleGroup after = VoterRuleEditing.TakeIn(before, Man, RuleGroupKind.None);
            if (ReferenceEquals(after, before))
            {
                break;
            }

            before = after;
        }

        Assert.Equal(VoterRuleEditing.MostLevels - 1, changes);
    }

    /// <summary>A group is taken away and what is inside stays where it was.</summary>
    [Fact]
    public void A_group_is_taken_away_without_its_blocks()
    {
        RuleGroup or = Any(NotYoung, Owner);
        RuleGroup rule = VoterRuleEditing.Unwrap(All(Man, or), or);
        Assert.Equal(new VoterRule[] { Man, NotYoung, Owner }, rule.Blocks);
        Assert.Equal(RuleGroupKind.All, VoterRuleEditing.Unwrap(or, or).Kind);
    }

    /// <summary>A pile of groups in groups stops before the file could no longer be read.</summary>
    [Fact]
    public void Groups_cannot_be_put_too_deep()
    {
        RuleGroup rule = RuleGroup.Everybody;
        for (int i = 0; i < 20; i++)
        {
            RuleGroup deepest = rule;
            while (deepest.Blocks.Count > 0)
            {
                deepest = (RuleGroup)deepest.Blocks[0];
            }

            rule = VoterRuleEditing.Put(rule, Any(), deepest, 0);
        }

        int levels = 1;
        for (RuleGroup group = rule; group.Blocks.Count > 0; group = (RuleGroup)group.Blocks[0])
        {
            levels++;
        }

        Assert.Equal(VoterRuleEditing.MostLevels, levels);
    }
}
