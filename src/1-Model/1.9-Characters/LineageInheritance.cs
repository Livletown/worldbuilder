// LineageInheritance.cs
//
// WHAT: which lineage a newborn joins (spec 1.4), from the lineages of the
// father and the mother and their rules (LineageRule.cs). The app uses it
// for "Add child" and the "By rule" button; the user can always change a
// child's lineage by hand afterwards.
//
// THE RULE, STEP BY STEP (inferred, the spec leaves the mix of two rules
// open; easy to change here only):
//   1. No parent has a lineage: the child gets none.
//   2. Both parents are in the SAME lineage: the child joins it.
//   3. A parent's lineage "claims" the child when its rule points at that
//      parent: rule Father claims through the father, Mother through the
//      mother, HigherRanked through the higher-ranked parent.
//   4. Exactly one lineage claims the child: it wins.
//   5. Both claim, or neither does: the higher-ranked parent's lineage
//      wins; when that parent has none, the other parent's lineage.
// Step 5 means a child always gets a lineage when a parent has one: a
// worldbuilder can remove it, but would find a missing one annoying.
//
// "HIGHER-RANKED PARENT": until functions exist (the next part of the
// spec: kings, dukes), the father counts as the higher-ranked parent; a
// child with only a mother takes her as the higher-ranked one. The next
// part changes HigherRankedIsFather only.
//
// Example: father in "Capet" (rule Father), mother in "Isis" (rule
// Mother): both claim, so the father's "Capet" wins (step 5).

using System;

namespace Worldbuilder.Model.Characters;

/// <summary>Works out a newborn's lineage (see the file header).</summary>
public static class LineageInheritance
{
    /// <summary>The lineage a child of these parents joins (see the file header).</summary>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="fatherId">The father's ID, or null for none.</param>
    /// <param name="motherId">The mother's ID, or null for none.</param>
    /// <returns>The lineage's ID, or null when no parent has a lineage.</returns>
    public static string? LineageOfChild(CharacterBook book, string? fatherId, string? motherId)
    {
        ArgumentNullException.ThrowIfNull(book);
        Lineage? fathers = book.FindLineage(book.Find(fatherId)?.LineageId);
        Lineage? mothers = book.FindLineage(book.Find(motherId)?.LineageId);
        if (fathers == null && mothers == null)
        {
            return null;  // step 1
        }

        if (fathers != null && mothers != null && fathers.Id == mothers.Id)
        {
            return fathers.Id;  // step 2
        }

        bool fatherRanksHigher = HigherRankedIsFather(fatherId);
        bool fatherClaims = fathers != null && Claims(fathers.Rule, true, fatherRanksHigher);
        bool motherClaims = mothers != null && Claims(mothers.Rule, false, fatherRanksHigher);
        if (fatherClaims != motherClaims)
        {
            return fatherClaims ? fathers!.Id : mothers!.Id;  // step 4
        }

        // Step 5: the higher-ranked parent's lineage, else the other one's.
        Lineage? higher = fatherRanksHigher ? fathers : mothers;
        Lineage? lower = fatherRanksHigher ? mothers : fathers;
        return (higher ?? lower)!.Id;
    }

    /// <summary>The lineage a character would join by the rule, from their own father and mother.</summary>
    /// <param name="book">The characters and lineages.</param>
    /// <param name="child">The character.</param>
    /// <returns>The lineage's ID, or null.</returns>
    public static string? LineageByRule(CharacterBook book, Character child)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(child);
        return LineageOfChild(book, child.FatherId, child.MotherId);
    }

    // Step 3: does a lineage with this rule claim the child through this parent?
    private static bool Claims(LineageRule rule, bool throughFather, bool fatherRanksHigher)
    {
        switch (rule)
        {
            case LineageRule.Father:
                return throughFather;
            case LineageRule.Mother:
                return !throughFather;
            default:
                return throughFather == fatherRanksHigher;
        }
    }

    // Until functions exist, the father ranks higher; with no father, the mother does.
    private static bool HigherRankedIsFather(string? fatherId)
    {
        return fatherId != null;
    }
}
