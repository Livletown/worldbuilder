// SettingsInTimeTests.cs (tests of subsets 1.18 and 1.19)
//
// WHAT: settings written for later years: they move gradually, each on its own line;
// a country without any keeps its history; the simulation follows them; and they
// follow the parties and values that are removed, copied or replaced.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the settings that change with time (see the file header).</summary>
public sealed class SettingsInTimeTests
{
    private static ElectionHistory Run(Society society)
    {
        return ElectionRun.Of(society, TestContext.Current.CancellationToken);
    }

    // A country from 1900 to 2000 where nothing happens by luck.
    private static Society Calm()
    {
        return ReadySocieties.Make(0, "Valmere", 1900, 2000, 7) with { Swings = 0, Surprises = 0, WearOfPower = 0 };
    }

    private static Society In(Society society, double year, System.Func<Society, Society> change)
    {
        return DatedEditing.Written(DatedEditing.WithYear(society, year), year, change);
    }

    /// <summary>Kept in 1950 before 1980 is written: 2 until 1950, then on its way to 6. A year at the start is not used.</summary>
    [Fact]
    public void A_setting_can_be_kept_until_a_year()
    {
        Society society = DatedEditing.WithYear(ReadySocieties.Make(0, "Valmere", 1900, 2000, 7) with { WearOfPower = 2 }, 1950);
        society = DatedEditing.Keep(society, 1950, new[] { SettingKeys.WearOfPower });
        society = DatedEditing.Written(DatedEditing.WithYear(society, 1980), 1980, now => now with { WearOfPower = 6 });
        Assert.Equal(new[] { 2.0, 2, 4, 6 }, new[] { 1900.0, 1950, 1965, 1980 }.Select(year => SettingsInTime.At(society, year).WearOfPower));
        society = DatedEditing.Written(DatedEditing.WithYear(society, 1900), 1900, now => now with { WearOfPower = 9 });
        Assert.Equal(2, SettingsInTime.At(society, 1900).WearOfPower);
    }

    /// <summary>From 2 in 1900 to 6 in 1980: 4 in the middle, then 6 for ever. What is not written does not move.</summary>
    [Fact]
    public void A_setting_moves_gradually_then_stays()
    {
        Society society = In(Calm() with { WearOfPower = 2 }, 1980, now => now with { WearOfPower = 6 });
        Assert.Equal(new[] { 2.0, 4, 6, 6 }, new[] { 1900.0, 1940, 1980, 2000 }.Select(year => SettingsInTime.At(society, year).WearOfPower));
        Assert.Equal(society.Turnout, SettingsInTime.At(society, 1940).Turnout);
        Assert.Equal(new[] { SettingKeys.WearOfPower }, society.Dated[0].Numbers.All.Keys);
    }

    /// <summary>A year where a setting is not written changes nothing for it, and a zero is a number like another.</summary>
    [Fact]
    public void Each_setting_has_its_own_line()
    {
        Society society = Calm();
        string key = NumberTable.Key(society.Parties[0].Id, "");
        society = society with { Leanings = society.Leanings.With(key, 2) };
        society = In(society, 1980, now => now with { Leanings = now.Leanings.With(key, 0) });
        society = In(society, 1950, now => now with { Swings = 5 });
        Assert.Equal(0, SettingsInTime.At(society, 1980).Leanings.Of(key));
        Assert.Equal(2 - (2 * 50 / 80.0), SettingsInTime.At(society, 1950).Leanings.Of(key), 9);
        Assert.Equal(5, SettingsInTime.At(society, 1990).Swings);
        Assert.Equal(new[] { 1950.0, 1980 }, society.Dated.Select(one => one.Year));
        society = DatedEditing.Forget(society, 1980, one => SettingKeys.LeaningIn(one) == key);
        Assert.Equal(2, SettingsInTime.At(society, 2000).Leanings.Of(key));
    }

    /// <summary>A year with nothing written, or before the start, changes nothing in the history.</summary>
    [Fact]
    public void Adding_a_year_keeps_the_history()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1900, 2000, 7);
        ElectionHistory before = Run(society);
        ElectionHistory after = Run(In(DatedEditing.WithYear(society, 1950), 1850, now => now with { Swings = 10 }));
        Assert.Equal(before.Elections[0].Outcomes.SelectMany(one => one.Scores), after.Elections[0].Outcomes.SelectMany(one => one.Scores));
    }

    /// <summary>A party that everybody comes to like gains votes little by little, and none before the change begins.</summary>
    [Fact]
    public void Votes_follow_the_leanings_of_the_year()
    {
        Society society = Calm();
        string party = society.Parties[1].Id;
        string key = NumberTable.Key(party, "");
        double now = society.Leanings.Of(key);
        society = In(society, 1950, one => one with { Leanings = one.Leanings.With(key, now + 0.5) });
        society = In(society, 1950, one => one with { Leanings = one.Leanings.With(key, now) });  // as at the start until 1950
        society = In(society, 1980, one => one with { Leanings = one.Leanings.With(key, now + 2) });
        double ShareIn(ElectionHistory history, double year) => history.Elections[0].Outcomes.MinBy(one => System.Math.Abs(one.Year - year))!.ScoreOf(party)!.Share;
        ElectionHistory still = Run(society with { Dated = new List<DatedSettings>() });
        ElectionHistory moving = Run(society);
        Assert.Equal(ShareIn(still, 1945), ShareIn(moving, 1945));
        Assert.True(ShareIn(moving, 1965) > ShareIn(still, 1965) + 0.03);
        Assert.True(ShareIn(moving, 1990) > ShareIn(moving, 1965) + 0.03);
    }

    /// <summary>The chances of changing, the growth, the polls and the turnout of a year are used too.</summary>
    [Fact]
    public void Everything_that_may_change_does()
    {
        Society society = ReadySocieties.Make(1, "Valmere", 1900, 2000, 7);
        Trait trait = society.Traits.First(one => one.Change == TraitChange.ByChance);
        Society Change(Society now)
        {
            Trait fresh = now.FindTrait(trait.Id)!;
            NumberTable moves = fresh.Moves;
            string given = trait.MovesVaryWith == null ? "" : society.FindTrait(trait.MovesVaryWith)!.Values[0].Id;
            moves = moves.With(NumberTable.Key(given, trait.Values[0].Id, trait.Values[1].Id), 60);
            return SocietyEditing.WithTrait(now, fresh with { Moves = moves, Pull = 10 }) with { Growth = 3, Institutes = 0, Turnout = 20 };
        }

        ElectionHistory still = Run(society);
        ElectionHistory moving = Run(In(society, 1950, Change));
        int place = society.Traits.ToList().IndexOf(trait);
        Assert.Equal(still.Traits[place].Shares[0], moving.Traits[place].Shares[0]);
        Assert.True(moving.Traits[place].Shares[^1][0] < still.Traits[place].Shares[^1][0]);
        Assert.True(moving.People[^1] > still.People[^1] * 1.5);
        Assert.DoesNotContain(moving.Elections[0].Polls, poll => poll.Cycle > 50);
        Assert.True(moving.Elections[0].Turnout[^1] < still.Elections[0].Turnout[^1]);
        Assert.Contains(In(society, 1950, Change).Dated[0].Numbers.All.Keys, key => key == SettingKeys.OfPull(trait.Id));
    }

    /// <summary>With more kinds of people than can be counted, followed people use the chances and leanings of the year.</summary>
    [Fact]
    public void Followed_people_use_them_too()
    {
        Society society = Calm();
        List<Trait> traits = new List<Trait>(society.Traits);
        for (int t = 0; t < 6; t++)
        {
            traits.Add(new Trait("tr-more" + t, "More " + t) { Change = TraitChange.ByChance, Values = Enumerable.Range(0, 6).Select(v => new TraitValue("tv-" + t + "-" + v, "V" + v)).ToList() });
        }

        society = society with { Traits = traits, End = 1930, Start = 1900 };
        Assert.True(SocietyCheck.Kinds(society) > SocietyCheck.MostKinds);
        string key = NumberTable.Key(society.Parties[0].Id, "tv-0-1");
        Society changed = In(society, 1910, now => SocietyEditing.WithTrait(
            now with { Leanings = now.Leanings.With(key, 3) }, now.FindTrait("tr-more0")! with { Moves = NumberTable.Empty.With("|tv-0-0|tv-0-1", 50) }));
        ElectionHistory history = Run(changed);
        ElectionHistory still = Run(society);
        int place = society.Traits.Count - 6;
        Assert.True(history.Traits[place].Shares[^1][1] > still.Traits[place].Shares[^1][1] + 0.1);
        Assert.True(history.Elections[0].Opinion[^1][0] > still.Elections[0].Opinion[^1][0]);
    }

    /// <summary>A year is moved with its settings; two years never become one.</summary>
    [Fact]
    public void A_year_can_be_moved_and_removed()
    {
        Society society = In(In(Calm(), 1950, now => now with { Swings = 5 }), 1980, now => now with { Swings = 8 });
        Assert.Same(society, DatedEditing.MoveYear(society, 1950, 1980));
        society = DatedEditing.MoveYear(society, 1950, 1990);
        Assert.Equal(new[] { 1980.0, 1990 }, society.Dated.Select(one => one.Year));
        Assert.Equal(5, SettingsInTime.At(society, 2000).Swings);
        Assert.Single(DatedEditing.WithoutYear(society, 1980).Dated);
        Assert.Equal(1940, DatedEditing.FreeYear(society));
    }

    /// <summary>What names a removed value or party goes away; a copied country keeps the same history.</summary>
    [Fact]
    public void Dated_settings_follow_what_they_name()
    {
        Society society = Calm();
        string party = society.Parties[0].Id;
        TraitValue value = society.Traits[0].Values[0];
        society = In(society, 1950, now => now with { Leanings = now.Leanings.With(NumberTable.Key(party, value.Id), -3).With(NumberTable.Key(party, ""), 3) });
        Assert.Equal(2, society.Dated[0].Numbers.All.Count);
        Assert.Single(SocietyEditing.WithoutValue(society, society.Traits[0].Id, value.Id).Dated[0].Numbers.All);
        Assert.Empty(SocietyEditing.WithoutParty(society, party).Dated[0].Numbers.All);

        Society copy = SocietyEditing.Copy(society, "Copy");
        Assert.Equal(Run(society).Elections[0].Outcomes.Select(one => one.Scores[0].Seats).Count(), Run(copy).Elections[0].Outcomes.Count);
        Assert.Equal(3, SettingsInTime.At(copy, 1950).Leanings.Of(NumberTable.Key(copy.Parties[0].Id, "")));

        Dictionary<string, string> newIds = new Dictionary<string, string>();
        Society twice = SocietyEditing.WithCopies(society, society, new[] { party }, newIds);
        Assert.Equal(-3, SettingsInTime.At(twice, 1960).Leanings.Of(NumberTable.Key(newIds[party], value.Id)));
    }

    /// <summary>A party founded by a split takes over what is written about the old one for later years.</summary>
    [Fact]
    public void A_split_takes_over_the_later_years()
    {
        Society society = Calm();
        string value = society.Traits[0].Values[0].Id;
        string party = society.Parties[0].Id;
        society = In(society, 1980, now => now with { Leanings = now.Leanings.With(NumberTable.Key(party, value), 2).With(NumberTable.Key(party, ""), 2) });
        Society split = new PartyReplacement(new[] { party }, new[] { "Left", "Right" }, 1950).In(society);
        string left = split.Parties.First(one => one.Name == "Left").Id;
        Assert.Equal(2, SettingsInTime.At(split, 1980).Leanings.Of(NumberTable.Key(left, value)), 6);
        Assert.Equal(1, SettingsInTime.At(split, 1980).Leanings.Of(NumberTable.Key(left, "")), 6);
    }

    /// <summary>When chances begin to vary with another trait, those of later years are copied to each of its values.</summary>
    [Fact]
    public void Chances_that_vary_vary_in_every_year()
    {
        Society society = Calm();
        Trait trait = society.Traits.First(one => one.Change == TraitChange.ByChance);
        Trait with = society.Traits.First(one => one.Id != trait.Id);
        string move = NumberTable.Key(trait.Values[0].Id, trait.Values[1].Id);
        society = SocietyEditing.WithTrait(society, SocietyEditing.MovesVaryingWith(trait, null));
        society = In(society, 1950, now => SocietyEditing.WithTrait(now, now.FindTrait(trait.Id)! with { Moves = now.FindTrait(trait.Id)!.Moves.With("|" + move, 33) }));
        society = SocietyEditing.WithMovesVarying(society, trait.Id, with);
        Assert.All(with.Values, given => Assert.Equal(33, SettingsInTime.At(society, 1950).FindTrait(trait.Id)!.Moves.Of(given.Id + "|" + move)));
        society = SocietyEditing.WithMovesVarying(society, trait.Id, null);
        Assert.Single(society.Dated[0].Numbers.All);
    }
}
