// Kinds.cs
//
// WHAT: numbers the kinds of people. With Religion (3 values) and Generation
// (4 values) there are 12 kinds, numbered 0 to 11; the number tells the value of
// each trait, as the digits of a clock tell hours and minutes:
//     kind = religion * 4 + generation.
//
// WHY: the people are then a plain list of 12 counts, quick to go through.
// A trait without values is as if it had one, so it never gets in the way.
//
// WITH MANY TRAITS there would be millions of kinds, nearly all empty. The people
// are then followed instead (FollowedPeople.cs): the list holds rows of people, and
// a table gives the values of each row, which change with time. Everything that
// only asks "which value has number 12?" (the votes) does not see the difference.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The kinds of people of a society (see the file header).</summary>
internal sealed class Kinds
{
    private readonly int[] sizes;  // how many values each trait has (at least 1)
    private readonly int[] steps;  // how far apart two neighbouring values of the trait are
    private readonly int[]? followed;  // the values of the rows, [row * traits + trait]; null when every kind has its number
    private readonly List<int> changed = new List<int>();
    private readonly bool[] isChanged;

    private Kinds(IReadOnlyList<Trait> traits, int rows)
    {
        Traits = traits;
        sizes = new int[traits.Count];
        steps = new int[traits.Count];
        int count = 1;
        for (int t = traits.Count - 1; t >= 0; t--)
        {
            sizes[t] = Math.Max(1, traits[t].Values.Count);
            steps[t] = count;
            count = rows > 0 ? 1 : count * sizes[t];  // the steps are not used for followed people
        }

        Count = rows > 0 ? rows : count;
        followed = rows > 0 ? new int[rows * traits.Count] : null;
        isChanged = new bool[Count];
    }

    /// <summary>Numbers the kinds of a society, or draws the people to follow when there are too many kinds.</summary>
    /// <param name="society">The society.</param>
    /// <param name="groups">For followed people: how many groups there are at the start; each has its own row if there are rows enough.</param>
    /// <returns>The kinds; for followed people, with their values at the start.</returns>
    public static Kinds Of(Society society, long groups = SocietyCheck.MostKinds)
    {
        if (SocietyCheck.Kinds(society) <= SocietyCheck.MostKinds)
        {
            return new Kinds(society.Traits, 0);
        }

        // A small country may grow: the rows that are empty at the start are for the children to come.
        int filled = (int)Math.Clamp(groups, 1, SocietyCheck.MostKinds);
        Kinds kinds = new Kinds(society.Traits, MayGrow(society) ? SocietyCheck.MostKinds : filled) { FilledRows = filled };
        FollowedPeople.Start(kinds, Luck.For(society.Seed, "followed"));
        kinds.ForgetChanges();
        return kinds;
    }

    // Whether the country grows, now or in a later year.
    private static bool MayGrow(Society society)
    {
        return society.Growth > 0 || new List<DatedSettings>(society.Dated).Exists(one => one.Numbers.Of(SettingKeys.Growth) > 0);
    }

    /// <summary>The traits.</summary>
    public IReadOnlyList<Trait> Traits { get; }

    /// <summary>How many kinds, or rows of followed people, there are.</summary>
    public int Count { get; }

    /// <summary>For followed people: how many rows, from the first one on, have people at the start.</summary>
    public int FilledRows { get; private init; }

    /// <summary>True when people are followed row by row, because there are too many kinds.</summary>
    public bool AreFollowed
    {
        get { return followed != null; }
    }

    /// <summary>The rows whose values have changed since <see cref="ForgetChanges"/>; always empty when every kind has its number.</summary>
    public IReadOnlyList<int> Changed
    {
        get { return changed; }
    }

    /// <summary>Gives another value to a row of followed people.</summary>
    /// <param name="row">The row.</param>
    /// <param name="trait">The place of the trait.</param>
    /// <param name="value">The place of the value.</param>
    public void SetValue(int row, int trait, int value)
    {
        int place = (row * Traits.Count) + trait;
        if (followed![place] != value)
        {
            followed[place] = value;
            if (!isChanged[row])
            {
                isChanged[row] = true;
                changed.Add(row);
            }
        }
    }

    /// <summary>Empties <see cref="Changed"/>: what depended on the values has been worked out again.</summary>
    public void ForgetChanges()
    {
        foreach (int row in changed)
        {
            isChanged[row] = false;
        }

        changed.Clear();
    }

    /// <summary>The place of a trait in the list.</summary>
    /// <param name="traitId">The trait's ID.</param>
    /// <returns>The place, or -1.</returns>
    public int TraitIndex(string? traitId)
    {
        for (int t = 0; t < Traits.Count; t++)
        {
            if (Traits[t].Id == traitId)
            {
                return t;
            }
        }

        return -1;
    }

    /// <summary>The value (its place in the list) that a kind has for a trait.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="trait">The trait's place.</param>
    /// <returns>The value's place.</returns>
    public int ValueOf(int kind, int trait)
    {
        return followed != null ? followed[(kind * Traits.Count) + trait] : kind / steps[trait] % sizes[trait];
    }

    /// <summary>The same people with another value for one trait.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="trait">The trait's place.</param>
    /// <param name="value">The new value's place.</param>
    /// <returns>The other kind.</returns>
    public int WithValue(int kind, int trait, int value)
    {
        return kind + ((value - ValueOf(kind, trait)) * steps[trait]);
    }

    /// <summary>The ID of the value a kind has for a trait.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="traitId">The trait's ID.</param>
    /// <returns>The value's ID, or null when there is no such trait, or it has no value.</returns>
    public string? ValueIdOf(int kind, string traitId)
    {
        int trait = TraitIndex(traitId);
        return trait < 0 || Traits[trait].Values.Count == 0 ? null : Traits[trait].Values[ValueOf(kind, trait)].Id;
    }

    /// <summary>For each kind, whether it can vote under a rule.</summary>
    /// <param name="rule">The rule.</param>
    /// <returns>One answer per kind.</returns>
    public bool[] WhoFits(RuleGroup rule)
    {
        bool[] fits = new bool[Count];
        for (int kind = 0; kind < Count; kind++)
        {
            fits[kind] = Fits(rule, kind);
        }

        return fits;
    }

    /// <summary>Whether a rule is true for one kind.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>True when it is, or when the rule asks nothing.</returns>
    public bool Fits(RuleGroup rule, int kind)
    {
        return rule.Fits(traitId => ValueIdOf(kind, traitId)) ?? true;
    }
}
