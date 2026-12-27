// WeddingYears.cs
//
// WHAT: works out in which years two given people can marry, from their
// births, their deaths and the marriage ages of the settings.
//
// WHY ITS OWN CLASS: two generators marry people who both exist already: the
// generator of several families (FamilySetMarriages.cs) and the lineage
// generator when it marries into the families of the map
// (LineageGeneratorMatches.cs). Written once, "a fitting age" means the same.

using System;

namespace Worldbuilder.Model.Generators;

/// <summary>The years in which two people can marry (see the file header).</summary>
internal static class WeddingYears
{
    /// <summary>
    /// The years, counted from the younger one's birth, when both have a
    /// marriage age and are alive; the first is above the second when there is none.
    /// Example: born in 1000 and 1010, ages 16 to 30: 16 to 20 (that is 1026 to 1030).
    /// </summary>
    /// <param name="settings">The numbers (marriage ages).</param>
    /// <param name="oneBirth">One person's birth number.</param>
    /// <param name="oneDeath">Their death number (known or assumed).</param>
    /// <param name="otherBirth">The other person's birth number.</param>
    /// <param name="otherDeath">Their death number (known or assumed).</param>
    /// <returns>The first and the last year.</returns>
    public static (int Earliest, int Latest) Between(LineageSettings settings, double oneBirth, double oneDeath, double otherBirth, double otherDeath)
    {
        double youngerBirth = Math.Max(oneBirth, otherBirth);
        double elderBirth = Math.Min(oneBirth, otherBirth);
        double firstDeath = Math.Min(oneDeath, otherDeath);
        double last = Math.Min(elderBirth + settings.MarriageAgeMax, firstDeath - 1);  // both live at least a year after the wedding
        return (settings.MarriageAgeMin, (int)Math.Floor(last - youngerBirth));
    }
}
