// Siblings.cs
//
// WHAT: gives a head a new brother or sister, when an event needs one: a young
// king dies without children, and his brother inherits or claims the throne.
//
// EARLIER SUCCESSIONS STAY TRUE: the new brother is younger than the head, and never
// a man where the head is a woman and men come first. So he never stood before the
// head. Where the youngest child inherits, no brother is made: he would have.
//
// PARENTS OF THE MAP never get new children: then there is no new brother either.

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MainLines;

/// <summary>Makes a younger brother or sister of a head (see the file header).</summary>
internal static class Siblings
{
    /// <summary>Makes one.</summary>
    /// <param name="world">The people.</param>
    /// <param name="headId">The head.</param>
    /// <param name="sex">The sex wanted, or null for either.</param>
    /// <param name="years">When the brother or sister is born; only the years after the head's birth are used.</param>
    /// <param name="aliveAt">They live at least some years longer than this.</param>
    /// <returns>The person, or null when that is not possible.</returns>
    public static Character? Add(LineWorld world, string headId, Sex? sex, BirthYears years, double aliveAt)
    {
        Character head = world.Person(headId);
        Sex? preferred = world.Settings.PreferredSex;
        bool wouldComeFirst = world.Settings.Law.Rule == SuccessionRule.YoungestChild || (preferred != null && sex == preferred && head.Sex != preferred);
        string? parent = ParentOf(world, head);
        if (wouldComeFirst || parent == null || !world.MayChange(parent))
        {
            return null;
        }

        BirthYears younger = new BirthYears(Math.Max(years.First, world.BirthOf(headId) + 1), years.Last);
        return new HeadFamily(world, parent).AddChild(sex, younger, aliveAt);
    }

    // The parent who was a head, else the father, else the mother; null when neither is known.
    private static string? ParentOf(LineWorld world, Character head)
    {
        return head.MotherId != null && world.IsHead(head.MotherId) ? head.MotherId : head.FatherId ?? head.MotherId;
    }
}
