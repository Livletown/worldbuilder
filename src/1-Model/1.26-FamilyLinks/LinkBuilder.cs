// LinkBuilder.cs
//
// WHAT: one attempt at making an idea (LinkMaker.cs says how attempts work): the weddings, the
// child together and the adoption. New ancestors, parents and descendants are in
// the other part of this class, LinkBuilderAncestors.cs.
//
// EVERY METHOD ANSWERS true WHEN IT WORKED. When it did not, the people already made
// stay in the world: the whole attempt is thrown away.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.Relatives;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>Makes one idea in one world (see the file header).</summary>
internal sealed partial class LinkBuilder
{
    private readonly LineWorld world;
    private readonly LineageSettings numbers;
    private readonly ParentMaker parents;
    private readonly double? year;

    /// <summary>Prepares one attempt.</summary>
    /// <param name="world">The people; they are changed.</param>
    /// <param name="year">The year chosen for the wedding or the birth, or null.</param>
    public LinkBuilder(LineWorld world, double? year)
    {
        this.world = world;
        this.year = year;
        numbers = world.Settings.Numbers;
        parents = new ParentMaker(world);
    }

    /// <summary>Makes the idea.</summary>
    /// <param name="idea">The idea; its people are in the world and have a year of birth.</param>
    /// <returns>False when this attempt failed.</returns>
    public bool Build(LinkIdea idea)
    {
        switch (idea.Recipe)
        {
            case LinkRecipe.Wedding:
                return Marry(idea.OneId, idea.OtherId);
            case LinkRecipe.WeddingOfNewChild:
                return NewSpouseFor(idea.OtherId, idea.OneId, asSibling: false);
            case LinkRecipe.WeddingOfNewSibling:
                return NewSpouseFor(idea.OtherId, idea.OneId, asSibling: true);
            case LinkRecipe.WeddingOfNewChildren:
                return MarryNewChildren(idea.OneId, idea.OtherId);
            case LinkRecipe.ChildTogether:
                return AddChildTogether(idea.OneId, idea.OtherId);
            case LinkRecipe.Parent:
                return LinkParent(idea.OneId, idea.OtherId);
            case LinkRecipe.Descendants:
                return Descend(idea.OneId, idea.OtherId);
            case LinkRecipe.NewAncestors:
                return ShareAncestors(idea.OneId, idea.OtherId, idea.Up);
            case LinkRecipe.Adoption:
                return Adopt(idea.OneId, idea.OtherId);
            default:
                throw new InvalidOperationException("Unknown way to link two people.");
        }
    }

    // Marries two people in the year chosen, else early in the years possible.
    private bool Marry(string oneId, string otherId)
    {
        Character one = world.Person(oneId);
        Character other = world.Person(otherId);
        PossibleYears? years = WeddingWindow.Between(world.Book, one, other, numbers).Years;
        double? wedding = YearIn(years, numbers.MarriageAgeMax - numbers.MarriageAgeMin);
        if (wedding == null)
        {
            return false;
        }

        world.Marry(PersonMaker.MakeMarriage(one, other, wedding.Value));
        return true;
    }

    // A new child, or a new brother or sister, of someone marries a person of the map.
    private bool NewSpouseFor(string personId, string familyOfId, bool asSibling)
    {
        Character person = world.Person(personId);
        string? parent = asSibling ? parents.Of(familyOfId).Father : familyOfId;
        if (person.Sex == Sex.Unknown || parent == null)
        {
            return false;
        }

        // About the same age.
        int apart = numbers.MarriageAgeMax - numbers.MarriageAgeMin;
        double birth = person.Birth.Number!.Value;
        Character? made = NewChild(parent, person.Sex == Sex.Male ? Sex.Female : Sex.Male, birth - apart, birth + apart);
        return made != null && Marry(made.Id, personId);
    }

    private bool MarryNewChildren(string oneId, string otherId)
    {
        bool sonOfOne = world.Random.Chance(50);
        Character? first = NewChild(oneId, sonOfOne ? Sex.Male : Sex.Female, double.NegativeInfinity, double.PositiveInfinity);
        return first != null && NewSpouseFor(first.Id, otherId, asSibling: false);
    }

    // A child with both parents, born between two years, who lives long enough to marry.
    private Character? NewChild(string parentId, Sex? sex, double from, double until)
    {
        HeadFamily family = new HeadFamily(world, parentId);
        BirthYears possible = family.ChildYears();
        double first = Math.Max(from, possible.First);
        double last = Math.Min(until, possible.Last);
        if (Math.Ceiling(first) > Math.Floor(last))
        {
            return null;
        }

        Character? child = family.AddChild(sex, new BirthYears(first, last), first + numbers.MarriageAgeMax);
        return child?.FatherId != null && child.MotherId != null ? child : null;
    }

    private bool AddChildTogether(string oneId, string otherId)
    {
        Character one = world.Person(oneId);
        Character other = world.Person(otherId);
        double? birth = BirthYearIn(WeddingWindow.YearsForChild(one, other, numbers), one.Sex == Sex.Female ? oneId : otherId);
        if (birth == null || one.Sex == other.Sex || one.Sex == Sex.Unknown || other.Sex == Sex.Unknown)
        {
            return false;
        }

        (string father, string mother) = one.Sex == Sex.Male ? (oneId, otherId) : (otherId, oneId);
        Sex sex = world.Random.Chance(50) ? Sex.Male : Sex.Female;
        double death = birth.Value + world.Random.Between(numbers.LifespanMin, numbers.LifespanMax);
        Character child = world.Maker.MakeDecidedChild(world.Book, father, mother, sex, birth.Value, death);
        world.Add(new[] { child with { OutOfWedlock = true } });
        return true;
    }

    // The adoptive parent is an ordinary change of the book here; LinkMaker writes it in the additions.
    private bool Adopt(string parentId, string childId)
    {
        world.Adopt(new AdoptionLink(childId, parentId));
        return true;
    }

    // Like YearIn, but at least a year from the mother's other children, unless the user chose the year.
    private double? BirthYearIn(PossibleYears? years, string motherId)
    {
        double? drawn = YearIn(years, numbers.MarriageAgeMax - numbers.MarriageAgeMin);
        if (drawn == null || year != null)
        {
            return drawn;
        }

        List<Character> children = world.Book.ChildrenOf(motherId, adoptive: false);
        for (double birth = drawn.Value; birth <= years!.Last; birth++)
        {
            if (!children.Exists(child => child.Birth.Number is double other && Math.Abs(other - birth) <= 1))
            {
                return birth;
            }
        }

        return null;  // this attempt drew too late a year: the next one draws another
    }

    // The year chosen when it is possible; else one drawn among the first possible years.
    private double? YearIn(PossibleYears? years, int spread)
    {
        if (years == null)
        {
            return null;
        }

        if (year != null)
        {
            return year >= years.First && year <= years.Last ? year : null;
        }

        return world.Random.Between((int)years.First, (int)Math.Min(years.Last, years.First + spread));
    }
}
