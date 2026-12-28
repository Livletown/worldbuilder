// LinkIdeas.cs
//
// WHAT: the first step of LinkFinder.cs: every idea that the years allow, the most promising
// first. It only looks at births, deaths and weddings; LinkMaker finds out whether an idea really works.
//
// WHICH PEOPLE: the two people and their nearest relatives (FamilyCircle.cs). Someone who is a
// relative of both is left out: a wedding with them would link nobody new.
//
// WHY WEDDINGS OF RELATIVES ARE BETWEEN A MAN AND A WOMAN, while the two people themselves may
// always marry: the list looks for couples who could have children, as the generators do; for
// the two people themselves, the user has already decided whom to link.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>Lists what could be tried (see the file header).</summary>
internal sealed class LinkIdeas
{
    private const int MostTried = 14;     // of each recipe: each trial takes some milliseconds
    private const int MostTops = 3;       // people without known parents, on each side
    private const int MostGenerations = 3;  // new common ancestors: up to great-grandparents, so second cousins

    private readonly CharacterBook book;
    private readonly FamilyCircle first;
    private readonly FamilyCircle second;
    private readonly LineageSettings numbers;

    /// <summary>Prepares the lists.</summary>
    /// <param name="book">The characters of the two families.</param>
    /// <param name="first">One person and their relatives.</param>
    /// <param name="second">The other one and theirs.</param>
    /// <param name="numbers">How people live.</param>
    public LinkIdeas(CharacterBook book, FamilyCircle first, FamilyCircle second, LineageSettings numbers)
    {
        this.book = book;
        this.first = first;
        this.second = second;
        this.numbers = numbers;
        Character one = book.Find(first.CentreId)!;
        Character other = book.Find(second.CentreId)!;
        WhyNoWedding = AreCloseKin(one, other) ? "They are too closely related." : WeddingWindow.Between(book, one, other, numbers).Problem;
    }

    /// <summary>Why the two people cannot marry, or "".</summary>
    public string WhyNoWedding { get; }

    /// <summary>The ideas, recipe by recipe, the most promising of each first.</summary>
    /// <returns>A list for each group of recipes.</returns>
    public IEnumerable<List<LinkIdea>> All()
    {
        yield return Weddings();
        yield return WeddingsOfNewPeople();
        yield return NewAncestors();
        yield return Parents();
        yield return Lines();
        yield return ChildrenTogether();
        yield return Adoptions();
    }

    /// <summary>The years among which the user may choose for an idea.</summary>
    /// <param name="idea">The idea.</param>
    /// <returns>The years, or null when the app decides alone.</returns>
    public PossibleYears? YearsOf(LinkIdea idea)
    {
        Character one = book.Find(idea.OneId)!;
        Character other = book.Find(idea.OtherId)!;
        return idea.Recipe switch
        {
            LinkRecipe.Wedding => WeddingWindow.Between(book, one, other, numbers).Years,
            LinkRecipe.ChildTogether => WeddingWindow.YearsForChild(one, other, numbers),
            _ => null,
        };
    }

    // The people of one side who are not relatives of the other side's person too, with a year of birth.
    private static IEnumerable<Relative> OnlyIn(FamilyCircle circle, FamilyCircle other)
    {
        return circle.All.Where(relative => relative.Person.Birth.Number != null && (relative.Steps == 0 || other.Find(relative.Person.Id) == null));
    }

    private List<LinkIdea> Weddings()
    {
        List<(LinkIdea Idea, int Steps, double Wait)> found = new List<(LinkIdea Idea, int Steps, double Wait)>();
        foreach (Relative one in OnlyIn(first, second))
        {
            foreach (Relative other in OnlyIn(second, first))
            {
                bool themselves = one.Steps + other.Steps == 0;
                if (one.Person.Id == other.Person.Id || (!themselves && !AreLikelyCouple(one.Person, other.Person)) || AreCloseKin(one.Person, other.Person))
                {
                    continue;
                }

                PossibleYears? years = WeddingWindow.Between(book, one.Person, other.Person, numbers).Years;
                double wait = years == null ? 0 : years.First - Math.Max(one.Person.Birth.Number!.Value, other.Person.Birth.Number!.Value) - numbers.MarriageAgeMin;
                bool tooLate = wait > numbers.LastChildAge - numbers.MarriageAgeMin;  // the younger one would be older than that at the wedding
                if (years != null && (themselves || !tooLate))
                {
                    found.Add((new LinkIdea(LinkRecipe.Wedding, one.Person.Id, other.Person.Id), one.Steps + other.Steps, wait));
                }
            }
        }

        return found.OrderBy(one => one.Steps).ThenBy(one => one.Wait).Take(MostTried).Select(one => one.Idea).ToList();
    }

    private static bool AreLikelyCouple(Character one, Character other)
    {
        return one.Sex != Sex.Unknown && other.Sex != Sex.Unknown && one.Sex != other.Sex;
    }

    private bool AreCloseKin(Character one, Character other)
    {
        return Kinship.AreCloseKin(Kinship.AncestorsOf(book, one, int.MaxValue), Kinship.AncestorsOf(book, other, int.MaxValue));
    }

    // Someone new in one family marries the other person or one of their children.
    private List<LinkIdea> WeddingsOfNewPeople()
    {
        List<LinkIdea> ideas = new List<LinkIdea>();
        foreach ((FamilyCircle family, FamilyCircle other) in new[] { (first, second), (second, first) })
        {
            ideas.Add(new LinkIdea(LinkRecipe.WeddingOfNewSibling, family.CentreId, other.CentreId));
            ideas.Add(new LinkIdea(LinkRecipe.WeddingOfNewChild, family.CentreId, other.CentreId));
            foreach (Relative child in other.All.Where(relative => relative.Up == 0 && relative.Down == 1).Take(MostTops))
            {
                if (child.Person.Birth.Number != null)
                {
                    ideas.Add(new LinkIdea(LinkRecipe.WeddingOfNewChild, family.CentreId, child.Person.Id));
                }
            }
        }

        ideas.Add(new LinkIdea(LinkRecipe.WeddingOfNewChildren, first.CentreId, second.CentreId));
        return ideas;
    }

    // The nearest ancestors (or the person) for whom new parents can be made.
    private static List<Relative> TopsOf(FamilyCircle circle)
    {
        return circle.Ancestors
            .Where(one => one.Person.Birth.Number != null && !one.Person.OutOfWedlock && (one.Person.FatherId == null || one.Person.MotherId == null))
            .Take(MostTops).ToList();
    }

    private List<LinkIdea> NewAncestors()
    {
        List<(LinkIdea Idea, int Steps)> ideas = new List<(LinkIdea Idea, int Steps)>();
        foreach ((List<Relative> above, List<Relative> below) in new[] { (TopsOf(first), TopsOf(second)), (TopsOf(second), TopsOf(first)) })
        {
            foreach (Relative one in above)
            {
                foreach (Relative other in below.Where(other => other.Person.Id != one.Person.Id && other.Person.FatherId == null && other.Person.MotherId == null))
                {
                    for (int up = 1; up <= MostGenerations; up++)
                    {
                        ideas.Add((new LinkIdea(LinkRecipe.NewAncestors, one.Person.Id, other.Person.Id, up), one.Steps + other.Steps + (2 * up)));
                    }
                }
            }
        }

        return ideas.OrderBy(one => one.Steps).Take(2 * MostTried).Select(one => one.Idea).ToList();
    }

    // Someone of one family is the unknown father or mother of the other person, or of one of their ancestors.
    private List<LinkIdea> Parents()
    {
        List<(LinkIdea Idea, int Steps)> ideas = new List<(LinkIdea Idea, int Steps)>();
        foreach ((FamilyCircle family, FamilyCircle other) in new[] { (first, second), (second, first) })
        {
            foreach (Relative child in other.Ancestors.Where(one => one.Person.Birth.Number != null && family.Find(one.Person.Id) == null))
            {
                foreach (Relative parent in OnlyIn(family, other))
                {
                    string? taken = parent.Person.Sex == Sex.Male ? child.Person.FatherId : child.Person.MotherId;
                    if (taken == null && LinkBuilder.CouldBeParent(parent.Person, child.Person.Birth.Number!.Value, numbers))
                    {
                        ideas.Add((new LinkIdea(LinkRecipe.Parent, parent.Person.Id, child.Person.Id), parent.Steps + child.Steps));
                    }
                }
            }
        }

        return ideas.OrderBy(one => one.Steps).Take(2 * MostTried).Select(one => one.Idea).ToList();
    }

    // New people lead from one person, or from an ancestor of theirs, down to the other one.
    private List<LinkIdea> Lines()
    {
        List<(LinkIdea Idea, int Steps)> ideas = new List<(LinkIdea Idea, int Steps)>();
        foreach ((FamilyCircle family, FamilyCircle other) in new[] { (first, second), (second, first) })
        {
            foreach (Relative end in TopsOf(other))
            {
                foreach (Relative ancestor in family.Ancestors.Where(one => one.Person.Birth.Number < end.Person.Birth.Number))
                {
                    ideas.Add((new LinkIdea(LinkRecipe.Descendants, ancestor.Person.Id, end.Person.Id), ancestor.Steps + end.Steps));
                }
            }
        }

        return ideas.OrderBy(one => one.Steps).Take(MostTried).Select(one => one.Idea).ToList();
    }

    private List<LinkIdea> ChildrenTogether()
    {
        Character one = book.Find(first.CentreId)!;
        Character other = book.Find(second.CentreId)!;
        bool possible = AreLikelyCouple(one, other) && !AreCloseKin(one, other) && WeddingWindow.YearsForChild(one, other, numbers) != null
            && !book.MarriagesOf(one.Id).Exists(marriage => marriage.Joins(other.Id));
        return possible ? new List<LinkIdea> { new LinkIdea(LinkRecipe.ChildTogether, one.Id, other.Id) } : new List<LinkIdea>();
    }

    // One person, or their father or mother, adopts the other one, while they are a child or a young adult.
    private List<LinkIdea> Adoptions()
    {
        List<LinkIdea> ideas = new List<LinkIdea>();
        foreach ((FamilyCircle family, FamilyCircle other) in new[] { (first, second), (second, first) })
        {
            Character child = book.Find(other.CentreId)!;
            bool byParent = false;
            foreach (Relative parent in family.Ancestors.Where(one => one.Steps <= 1 && one.Person.Birth.Number != null))
            {
                if (byParent)
                {
                    break;  // adopted by the father or by the mother: the same brothers and sisters
                }

                double born = child.Birth.Number!.Value;
                bool oldEnough = born - parent.Person.Birth.Number!.Value >= numbers.MarriageAgeMin;
                bool alive = WeddingWindow.DeathOf(parent.Person, numbers) > born;
                if (oldEnough && alive && !child.AllParentIds().Contains(parent.Person.Id))
                {
                    ideas.Add(new LinkIdea(LinkRecipe.Adoption, parent.Person.Id, child.Id));
                    byParent = parent.Steps == 1;
                }
            }
        }

        return ideas;
    }
}
