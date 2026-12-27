// ThroneTakers.cs
//
// WHAT: finds or makes the person who takes the throne in an event, and the
// founder of the first dynasty.
//
// SOMEONE OF A DYNASTY OF THE MAP: the oldest grown-up alive that year. People
// without a year of birth are passed over: nothing says that they lived then.
//
// A RELATIVE: the first grown-up in line after the heir (a brother, an uncle);
// else a younger child of the ruler, or a brother, is made; else a distant cousin
// of the same dynasty, whose parents are not known.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Finds who takes a throne (see the file header).</summary>
internal static class ThroneTakers
{
    /// <summary>The founder of a new dynasty, grown-up at the year given.</summary>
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
        HouseNames.Found(world, id, dynastyName, at, new List<string>());
        return id;
    }

    /// <summary>The oldest grown-up of a dynasty at a year.</summary>
    /// <param name="world">The people.</param>
    /// <param name="dynastyId">The dynasty.</param>
    /// <param name="at">When.</param>
    /// <param name="notThisOne">Who cannot be chosen (the ruler who leaves).</param>
    /// <returns>Their ID, or null when there is none.</returns>
    public static string? MemberOf(LineWorld world, string dynastyId, double at, string notThisOne)
    {
        List<Character> members = world.Book.MembersOf(dynastyId);  // the oldest first
        members.RemoveAll(person => person.Id == notThisOne || person.Birth.Number == null || !LifeSpan.IsAliveAt(person, at));
        members = members.FindAll(person => LifeSpan.AgeAt(person, at) >= world.Settings.GrownUpAge);
        Sex? preferred = world.Settings.PreferredSex;
        Character? found = members.Find(person => preferred == null || person.Sex == preferred) ?? (members.Count > 0 ? members[0] : null);
        return found?.Id;
    }

    /// <summary>A relative of the ruler who is not the lawful heir.</summary>
    /// <param name="world">The people.</param>
    /// <param name="rulerId">The ruler who leaves.</param>
    /// <param name="at">When.</param>
    /// <param name="order">The walk that ends then.</param>
    /// <returns>Their ID.</returns>
    public static string Relative(LineWorld world, string rulerId, double at, WalkOrder order)
    {
        Character? rival = SecondInLine(world, rulerId, at, order);
        if (rival != null)
        {
            return rival.Id;
        }

        // Born late enough never to have been first in line before.
        BirthYears years = new BirthYears(double.NegativeInfinity, at - world.Settings.GrownUpAge);
        new HeadFamily(world, rulerId).AddChild(world.Settings.PreferredSex, years, at);
        rival = SecondInLine(world, rulerId, at, order);
        string? parent = world.Person(rulerId).FatherId ?? world.Person(rulerId).MotherId;
        if (rival == null && parent != null && world.MayChange(parent))
        {
            BirthYears after = new BirthYears(world.BirthOf(rulerId) + 1, at - world.Settings.GrownUpAge);
            new HeadFamily(world, parent).AddChild(world.Settings.PreferredSex, after, at);
            rival = SecondInLine(world, rulerId, at, order);
        }

        if (rival != null)
        {
            return rival.Id;
        }

        world.AddFault(5);
        return Stranger(world, Math.Floor(at) - (world.Settings.GrownUpAge - world.Settings.Numbers.MarriageAgeMin), at, world.Person(rulerId).LineageId, rulerId);
    }

    /// <summary>The first grown-up in line of the sex the law prefers, besides whoever took the throne.</summary>
    /// <param name="world">The people.</param>
    /// <param name="rulerId">The ruler who leaves.</param>
    /// <param name="at">When.</param>
    /// <param name="order">The walk that ends then.</param>
    /// <param name="takerId">Who took the throne.</param>
    /// <returns>The person, or null.</returns>
    public static Character? OtherGrownUp(LineWorld world, string rulerId, double at, WalkOrder order, string takerId)
    {
        List<Character> line = LineHeirs.InLine(world, rulerId, at, order);
        line.RemoveAll(person => person.Id == takerId || LifeSpan.AgeAt(person, at) < world.Settings.GrownUpAge);
        return line.Find(person => person.Sex == world.Settings.PreferredSex) ?? (line.Count > 0 ? line[0] : null);
    }

    // The first grown-up after the lawful heir, of the preferred sex when there is one.
    private static Character? SecondInLine(LineWorld world, string rulerId, double at, WalkOrder order)
    {
        List<Character> line = LineHeirs.InLine(world, rulerId, at, order);
        if (line.Count > 0)
        {
            line.RemoveAt(0);
        }

        line.RemoveAll(person => LifeSpan.AgeAt(person, at) < world.Settings.GrownUpAge);

        // A man of forty rather than an uncle of seventy, who would rule for two years.
        double old = world.Settings.Numbers.LifespanMin + world.Settings.FewYears;
        Sex? preferred = world.Settings.PreferredSex;
        return line.Find(person => (preferred == null || person.Sex == preferred) && LifeSpan.AgeAt(person, at) < old)
            ?? line.Find(person => person.Sex == preferred)
            ?? (line.Count > 0 ? line[0] : null);
    }

    // A new grown-up without known parents, who has some years to live.
    private static string Stranger(LineWorld world, double married, double at, string? dynastyId, string? likeId)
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
