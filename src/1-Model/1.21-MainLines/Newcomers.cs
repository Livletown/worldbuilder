// Newcomers.cs
//
// WHAT: makes grown-ups who come from outside: the founder of a new dynasty, or
// a distant relative whose parents are not known.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>Makes grown-ups without a family (see the file header).</summary>
internal static class Newcomers
{
    /// <summary>The founder of a new dynasty, grown-up at the year given. When a dynasty has the name typed already, they join it.</summary>
    /// <param name="world">The people.</param>
    /// <param name="at">When they take the throne.</param>
    /// <param name="dynastyName">The name typed, or "".</param>
    /// <param name="likeId">Someone whose culture and faith they share, or null.</param>
    /// <returns>Their ID.</returns>
    public static string Founder(LineWorld world, double at, string dynastyName, string? likeId)
    {
        LineageSettings numbers = world.Settings.Numbers;

        // Some years above the marriage ages, so that a founder may already have children.
        double married = Math.Floor(at) - Math.Max((numbers.MarriageAgeMax - numbers.MarriageAgeMin) / 2, world.Settings.GrownUpAge - numbers.MarriageAgeMin);
        string id = Stranger(world, married, at, null, likeId);
        Lineage? known = NewDynasty.WithName(world.Book, dynastyName, at);
        if (known == null)
        {
            HouseNames.Found(world, id, dynastyName, at, new List<string>());
            return id;
        }

        // A second dynasty of the same name would look like a mistake in every list and every tree.
        world.Change(world.Person(id) with { LineageId = known.Id });
        world.AddNote(known.FullName + " exists already: the new ruler joins it.");
        return id;
    }

    /// <summary>A new grown-up without known parents, who has some years to live.</summary>
    /// <param name="world">The people.</param>
    /// <param name="married">A year in which they have a marriage age.</param>
    /// <param name="at">The year for which they are needed.</param>
    /// <param name="dynastyId">Their dynasty, or null.</param>
    /// <param name="likeId">Someone whose culture and faith they share, or null.</param>
    /// <returns>Their ID.</returns>
    public static string Stranger(LineWorld world, double married, double at, string? dynastyId, string? likeId)
    {
        Sex sex = world.Settings.PreferredSex ?? (world.Random.Chance(50) ? Sex.Male : Sex.Female);
        Character? like = world.Book.Find(likeId);
        List<CharacterValue> values = like == null ? new List<CharacterValue>() : MapSpouses.ValuesAt(world.Book, like, null, at);
        Character person = world.Maker.MakeGrownUp(world.Book, sex, married, dynastyId, values);
        double atLeast = at + world.Settings.FewYears;
        if (person.Death.Number < atLeast)
        {
            person = person with { Death = new CharacterDate(atLeast + world.Random.Between(1, world.Settings.FewYears * 3), "") };
        }

        world.Add(new[] { person });
        return person.Id;
    }
}
