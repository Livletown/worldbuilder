// PeopleMoves.cs
//
// WHAT: one cycle of the traits that change by chance: for each kind of people,
// how many take each other value (conversion, new language, new class...).
//
// THE CROWD (Trait.Pull, 0 to 100): with c = Pull / 100, the chance of taking a
// value v becomes
//     chance * ((1 - c) + c * number of values * share of v among the people).
// When all values are equally common nothing changes; a value twice as common
// as the average attracts up to twice as much; a value nobody has attracts
// nobody at c = 1. Without it, this is a plain Markov chain: what happens next
// depends only on what each group is now.

using System;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Traits that change by chance (see the file header).</summary>
internal static class PeopleMoves
{
    /// <summary>Lets one cycle pass for every trait that changes by chance.</summary>
    /// <param name="society">The society as it is that year, for its chances of changing.</param>
    /// <param name="people">The people; their counts change.</param>
    /// <param name="luck">The draws.</param>
    public static void Pass(Society society, Population people, Luck luck)
    {
        for (int t = 0; t < people.Kinds.Traits.Count; t++)
        {
            Trait trait = society.Traits[t];  // the same traits as those of the kinds, with the chances of this year
            if (trait.Change == TraitChange.ByChance && trait.Values.Count > 1)
            {
                PassTrait(people, t, trait, luck);
            }
        }
    }

    private static void PassTrait(Population people, int t, Trait trait, Luck luck)
    {
        Kinds kinds = people.Kinds;
        int varies = kinds.TraitIndex(trait.MovesVaryWith);
        double[] crowd = Crowd(people, t, trait);
        if (kinds.AreFollowed)
        {
            FollowedPeople.Move(people, t, trait, crowd, luck);
            return;
        }

        double[] chances = new double[trait.Values.Count];
        long[] shares = new long[trait.Values.Count];
        long[] after = new long[people.Groups.Length];
        for (int kind = 0; kind < people.Groups.Length; kind++)
        {
            if (people.Groups[kind] == 0)
            {
                continue;
            }

            string given = varies >= 0 && kinds.Traits[varies].Values.Count > 0 ? kinds.Traits[varies].Values[kinds.ValueOf(kind, varies)].Id : "";
            FillChances(trait, given, kinds.ValueOf(kind, t), crowd, chances);
            luck.Share(people.Groups[kind], chances, shares);
            for (int value = 0; value < shares.Length; value++)
            {
                after[kinds.WithValue(kind, t, value)] += shares[value];
            }
        }

        after.CopyTo(people.Groups, 0);
    }

    // How much more (or less) than usual each value attracts because of the crowd.
    private static double[] Crowd(Population people, int t, Trait trait)
    {
        double pull = Math.Clamp(trait.Pull / 100, 0, 1);
        long[] counts = people.ByValue(t);
        double total = Math.Max(1, people.Total);
        double[] crowd = new double[counts.Length];
        for (int value = 0; value < counts.Length; value++)
        {
            crowd[value] = (1 - pull) + (pull * counts.Length * counts[value] / total);
        }

        return crowd;
    }

    /// <summary>The chances of having each value after the cycle; they add up to 1.</summary>
    /// <param name="trait">The trait.</param>
    /// <param name="given">The ID of the value of the trait the chances vary with, or "".</param>
    /// <param name="from">The value before the cycle.</param>
    /// <param name="crowd">How much each value attracts.</param>
    /// <param name="chances">Receives the chances.</param>
    public static void FillChances(Trait trait, string given, int from, double[] crowd, double[] chances)
    {
        double leaving = 0;
        for (int to = 0; to < chances.Length; to++)
        {
            double percent = to == from ? 0 : trait.Moves.Of(NumberTable.Key(given, trait.Values[from].Id, trait.Values[to].Id));
            chances[to] = Math.Max(0, percent) / 100 * crowd[to];
            leaving += chances[to];
        }

        if (leaving > 1)
        {
            for (int to = 0; to < chances.Length; to++)
            {
                chances[to] /= leaving;  // more than 100 % would leave: everybody does, in the same proportions
            }

            leaving = 1;
        }

        chances[from] = 1 - leaving;
    }
}
