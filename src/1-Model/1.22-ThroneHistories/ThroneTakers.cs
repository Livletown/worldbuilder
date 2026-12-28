// ThroneTakers.cs
//
// WHAT: finds or makes the person who takes the throne in an event. Founders of
// new dynasties come from subset 1.21 (Newcomers.cs).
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
    /// <summary>The oldest grown-up of a dynasty at a year.</summary>
    /// <param name="world">The people.</param>
    /// <param name="dynastyId">The dynasty.</param>
    /// <param name="at">When.</param>
    /// <param name="notThisOne">Who cannot be chosen (the ruler who leaves).</param>
    /// <returns>Their ID, or null when there is none.</returns>
    public static string? MemberOf(LineWorld world, string dynastyId, double at, string notThisOne)
    {
        List<Character> members = world.Book.MembersOf(dynastyId);  // the oldest first
        members.RemoveAll(person => person.Id == notThisOne || person.Birth.Number == null || !world.MayBeAlive(person, at) || world.HadTheirTurn(person.Id));
        members = members.FindAll(person => LifeSpan.AgeAt(person, at) >= world.Settings.GrownUpAge);
        Sex? preferred = world.Settings.PreferredSex;
        Character? found = members.Find(person => preferred == null || person.Sex == preferred) ?? (members.Count > 0 ? members[0] : null);
        return found?.Id;
    }

    /// <summary>
    /// The founder of a new dynasty. When the map has a dynasty with the name typed, they join it: a second
    /// dynasty of the same name would look like a mistake in every list and every tree.
    /// </summary>
    /// <param name="world">The people.</param>
    /// <param name="at">When they take the throne.</param>
    /// <param name="typedName">The name typed, or "".</param>
    /// <param name="rulerId">The ruler who leaves, or null for the first ruler of all.</param>
    /// <returns>Their ID.</returns>
    public static string Founder(LineWorld world, double at, string typedName, string? rulerId)
    {
        Lineage? known = NewDynasty.WithName(world.Book, typedName, at);
        if (known == null)
        {
            return Newcomers.Founder(world, at, typedName, rulerId);
        }

        if (rulerId != null && known.Id == world.Person(rulerId).LineageId)
        {
            world.AddNote(known.FullName + " ruled until then: the new dynasty got another name.");
            return Newcomers.Founder(world, at, "", rulerId);
        }

        world.AddNote(known.FullName + " exists already: the new ruler joins it.");
        double married = Math.Floor(at) - (world.Settings.GrownUpAge - world.Settings.Numbers.MarriageAgeMin);
        return Newcomers.Stranger(world, married, at, known.Id, rulerId);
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
        if (rulerId != world.StaysChildless)
        {
            new HeadFamily(world, rulerId).AddChild(world.Settings.PreferredSex, years, at);
        }

        rival = SecondInLine(world, rulerId, at, order);
        string? parent = world.Person(rulerId).FatherId ?? world.Person(rulerId).MotherId;
        if (rival == null && parent != null && world.MayChange(parent))
        {
            BirthYears after = new BirthYears(world.BirthOf(rulerId) + 1, at - world.Settings.GrownUpAge);
            new HeadFamily(world, parent).AddChild(world.Settings.PreferredSex, after, at);
            rival = SecondInLine(world, rulerId, at, order);
        }

        return rival?.Id ?? RivalMaker.Cousin(world, rulerId, at);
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
}
