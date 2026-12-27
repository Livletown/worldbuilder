// HouseNames.cs
//
// WHAT: makes a new dynasty for a founder: its name (typed, or from the name
// lists), its colour and its rule. Written once for thrones (1.21) and houses (1.22).
//
// WHICH PARENT'S DYNASTY THE CHILDREN JOIN: the mother's when the law puts
// women first, else the father's (inferred), so that the office stays in the
// dynasty as long as the law is followed.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MainLines;

/// <summary>Makes new dynasties (see the file header).</summary>
internal static class HouseNames
{
    /// <summary>Makes the dynasty of a founder and adds it; the founder joins it.</summary>
    /// <param name="world">The people so far; the founder was made in this run.</param>
    /// <param name="founderId">The founder's ID.</param>
    /// <param name="typedName">The name typed by the user, or "" to take one from the lists.</param>
    /// <param name="year">When it was founded.</param>
    /// <param name="older">The dynasties it comes from (none, one or two).</param>
    /// <returns>The new dynasty.</returns>
    public static Lineage Found(LineWorld world, string founderId, string typedName, double year, IReadOnlyList<string> older)
    {
        Lineage lineage = Make(world, founderId, typedName, year, older);
        world.Change(world.Person(founderId) with { LineageId = lineage.Id });
        return lineage;
    }

    /// <summary>Makes a dynasty and adds it, without members: for a couple whose children begin it.</summary>
    /// <param name="world">The people so far.</param>
    /// <param name="founderId">Someone whose culture decides which name list is used.</param>
    /// <param name="typedName">The name typed by the user, or "" to take one from the lists.</param>
    /// <param name="year">When it was founded.</param>
    /// <param name="older">The dynasties it comes from (none, one or two).</param>
    /// <returns>The new dynasty.</returns>
    public static Lineage Make(LineWorld world, string founderId, string typedName, double year, IReadOnlyList<string> older)
    {
        (Lineage made, string note) = NewDynasty.Make(world.Book, world.Settings.Naming, world.Person(founderId), typedName, year, world.Random);
        world.AddNote(note);
        Lineage lineage = made with { FirstParentId = older.Count > 0 ? older[0] : null, SecondParentId = older.Count > 1 ? older[1] : null };
        world.Add(lineage);
        return lineage;
    }
}
