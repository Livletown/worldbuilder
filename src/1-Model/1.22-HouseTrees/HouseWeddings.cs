// HouseWeddings.cs
//
// WHAT: marries a member of one house to a member of another in a given year: a
// son of the first and a daughter of the second, or the other way round when
// that is not possible.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.HouseTrees;

/// <summary>Makes a wedding between two houses (see the file header).</summary>
internal static class HouseWeddings
{
    /// <summary>Marries two members, found or made (HouseMembers.cs).</summary>
    /// <param name="world">The people.</param>
    /// <param name="first">The first house's dynasty ID.</param>
    /// <param name="second">The second house's dynasty ID.</param>
    /// <param name="year">When.</param>
    /// <returns>The marriage, the husband first; null when it is not possible.</returns>
    public static Marriage? Marry(LineWorld world, string first, string second, double year)
    {
        foreach ((string his, string hers) in new[] { (first, second), (second, first) })
        {
            string? groom = HouseMembers.FindOrMake(world, his, Sex.Male, year, mustBeNew: false, null);
            string? bride = groom == null ? null : HouseMembers.FindOrMake(world, hers, Sex.Female, year, mustBeNew: false, groom);
            if (groom != null && bride != null)
            {
                Marriage marriage = PersonMaker.MakeMarriage(world.Person(groom), world.Person(bride), year);
                world.Add(new List<Character>(), marriage);
                return marriage;
            }
        }

        return null;
    }
}
