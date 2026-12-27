// FamilySetTimeline.cs
//
// WHAT: another part of the FamilySetGenerator class ("partial class"): how
// the families advance when some begin with ANCESTORS CHOSEN IN THE MAP.
//
// WHY NOT ONE GENERATION AT A TIME, as for new families: new families all
// begin within a few years, but chosen ancestors may be born 20 or 100 years
// apart. The grandchildren of one then have the age of the children of
// another, and must be able to marry them.
//
// HOW: everything happens in the order of the years ("event simulation").
//   - Couples wait in a queue, ordered by the year of their wedding. The
//     earliest one has all its children at once.
//   - Children who look for a spouse in another family wait as "singles". The
//     eldest single chooses only when everyone who could be their spouse is
//     born: when the next couple marries later than the last year in which a
//     spouse of a fitting age can be born.
//   - The new couple joins the queue.
//
// WHERE IT ENDS: each family member has a "level". The founders of the
// earliest family have level 0, those who marry one generation later level 1...,
// and a child stands one level below the higher parent. The number of
// generations typed by the user counts from the latest founders, so the
// oldest families have more, and all end at about the same time.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes several families that marry into each other (see FamilySetGenerator.cs).</summary>
public sealed partial class FamilySetGenerator
{
    // How many levels later than the first a family can begin; more would run for ever on a mistyped year.
    private const int MostLevelsApart = 40;

    // The level of each family member (see the file header).
    private readonly Dictionary<string, int> levelOf = new Dictionary<string, int>(StringComparer.Ordinal);

    // Couples who have no children yet, the earliest wedding first; the
    // second number (their order) settles equal years, so that the same seed gives the same families.
    private readonly PriorityQueue<Couple, (double Married, int Order)> waitingCouples = new PriorityQueue<Couple, (double Married, int Order)>();
    private readonly List<Character> singles = new List<Character>();
    private int couplesQueued;

    // Runs the families to their end; returns the people of the last generation.
    private List<Character> AdvanceByYears(List<Couple> founding)
    {
        int lastLevel = GiveLevels() + settings.Generations;
        foreach (Couple couple in founding)
        {
            Enqueue(couple);
        }

        List<Character> lastGeneration = new List<Character>();
        while (waitingCouples.Count > 0 || singles.Count > 0)
        {
            Character? eldest = EldestSingle();
            if (eldest != null && EveryoneFittingIsBorn(eldest))
            {
                singles.Remove(eldest);
                MarrySingle(eldest);
                continue;
            }

            Couple couple = waitingCouples.Dequeue();
            int level = LevelOf(couple) + 1;
            if (level > lastLevel)
            {
                continue;
            }

            EnsureInBook(couple);
            List<Character> children = new List<Character>();
            MakeChildren(couple, children, singles.Count);
            foreach (Character child in children)
            {
                levelOf[child.Id] = level;
                SendToMarry(child);
            }

            if (level == lastLevel)
            {
                lastGeneration.AddRange(children);
            }
        }

        AddBatchToBook();
        return lastGeneration;
    }

    // Gives the founders their level; returns the highest one.
    private int GiveLevels()
    {
        // One year more than the average marriage age: about when a couple's first child is born.
        double generation = ((settings.MarriageAgeMin + settings.MarriageAgeMax) / 2.0) + 1;
        double first = double.MaxValue;
        foreach (FamilyOfSet family in families)
        {
            first = Math.Min(first, BirthOf(FounderOf(family)));
        }

        int highest = 0;
        foreach (FamilyOfSet family in families)
        {
            int level = (int)Math.Min(MostLevelsApart, Math.Round((BirthOf(FounderOf(family)) - first) / generation));
            levelOf[family.FounderId] = level;
            highest = Math.Max(highest, level);
        }

        if (highest > 0)
        {
            people.AddNote("The families do not begin at the same time: the oldest has " + highest.ToString(CultureInfo.InvariantCulture)
                + " more " + (highest == 1 ? "generation" : "generations") + " than the youngest, so that they can marry.");
        }

        return highest;
    }

    private Character FounderOf(FamilyOfSet family)
    {
        return book.Find(family.FounderId) ?? throw new InvalidOperationException("A founder is not in the book.");
    }

    // The higher level of the two; a spouse from outside has none.
    private int LevelOf(Couple couple)
    {
        int father = levelOf.GetValueOrDefault(couple.Parents.Father.Id);
        int mother = levelOf.GetValueOrDefault(couple.Parents.Mother.Id);
        return Math.Max(father, mother);
    }

    private void Enqueue(Couple couple)
    {
        waitingCouples.Enqueue(couple, (couple.Married, couplesQueued));
        couplesQueued++;
    }

    // The first born of the singles, or null; between equal years, the first to come.
    private Character? EldestSingle()
    {
        Character? eldest = null;
        foreach (Character single in singles)
        {
            if (eldest == null || BirthOf(single) < BirthOf(eldest))
            {
                eldest = single;
            }
        }

        return eldest;
    }

    // True when no child still to be born can have a marriage age in the same year as this person.
    private bool EveryoneFittingIsBorn(Character person)
    {
        if (!waitingCouples.TryPeek(out Couple? next, out _))
        {
            return true;
        }

        return next.Married > BirthOf(person) + settings.MarriageAgeMax - settings.MarriageAgeMin;
    }

    // Whether a child marries, and where they look: the same shares as in FamilySetMarriages.cs.
    private void SendToMarry(Character child)
    {
        if (!random.Chance(settings.MarryPercent))
        {
            return;
        }

        if (random.Chance(Math.Clamp(request.BetweenFamiliesPercent, 0, 100)))
        {
            singles.Add(child);
        }
        else
        {
            Couple? couple = MarryOutside(child);
            if (couple != null)
            {
                Enqueue(couple);
            }
        }
    }

    // A spouse for the eldest single: another single, else someone from outside.
    private void MarrySingle(Character person)
    {
        Character? spouse = FindSpouse(person, singles);
        Couple? couple;
        if (spouse != null)
        {
            singles.Remove(spouse);
            couple = MarryBetween(person, spouse);
        }
        else
        {
            CountFoundNobody(person);
            couple = MarryOutside(person);
        }

        if (couple != null)
        {
            Enqueue(couple);
        }
    }

    // The children's lineage, name and kinship need both parents in the
    // book. The new people join it together, and only when one is needed,
    // because the book checks its rules each time.
    private void EnsureInBook(Couple couple)
    {
        if (book.Find(couple.Parents.Father.Id) == null || book.Find(couple.Parents.Mother.Id) == null)
        {
            AddBatchToBook();
        }
    }
}
