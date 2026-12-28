// LinkBuilderAncestors.cs
//
// WHAT: another part of the LinkBuilder class ("partial class"): the links that go through
// parents.
//   - LinkParent: someone of the map becomes the father or mother of someone whose
//     father or mother is not known;
//   - Descend: a line of new people from an ancestor down to someone without known parents;
//   - ShareAncestors: new parents (or grandparents...) for one person, from whom the other descends.
//
// HOW A LINE OF PEOPLE IS SPREAD OVER THE YEARS (Descend): from 950 to 1040 are 90 years;
// with about 29 years for a generation, that is 3 births: a child in 980, a grandchild in 1010,
// then the person of the map in 1040. "29" is not fixed: it follows the marriage ages of the settings.
//
// SONS OR DAUGHTERS: in most dynasties children join their father's. A line that ends in another
// dynasty must therefore end with a daughter, who marries into it; and a line that stays in its dynasty with a son.

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>Links through parents (see the file header).</summary>
internal sealed partial class LinkBuilder
{
    /// <summary>True when someone's age and death allow them to be the parent of a person born in a year.</summary>
    /// <param name="parent">The parent, with a year of birth.</param>
    /// <param name="birth">When the child is born.</param>
    /// <param name="numbers">The ages.</param>
    /// <returns>True or false.</returns>
    public static bool CouldBeParent(Character parent, double birth, Generators.LineageSettings numbers)
    {
        double age = birth - parent.Birth.Number!.Value;
        double lastYear = parent.Death.Number ?? double.PositiveInfinity;
        bool alive = parent.Sex == Sex.Male ? lastYear >= birth - 1 : lastYear >= birth;  // a father may die before the birth
        return age > numbers.MarriageAgeMin && age <= numbers.LastChildAge && alive;
    }

    // Someone becomes the father or mother of a person, and the other parent is found or made.
    private bool LinkParent(string parentId, string childId)
    {
        Character parent = world.Person(parentId);
        Character child = world.Person(childId);
        double birth = child.Birth.Number!.Value;
        bool isFather = parent.Sex == Sex.Male;
        string? taken = isFather ? child.FatherId : child.MotherId;
        if (parent.Sex == Sex.Unknown || taken != null || !CouldBeParent(parent, birth, numbers))
        {
            return false;
        }

        string? other = isFather ? child.MotherId : child.FatherId;
        CharacterBook before = world.Book;
        world.Link(new ParentLink(childId, isFather ? parentId : null, isFather ? null : parentId));
        if (child.OutOfWedlock)
        {
            return true;  // the mark says that the parents were not married: no wedding is made
        }

        return other == null ? BothKnown(parents.Of(childId)) : MarriedBefore(before, parentId, other, birth);
    }

    private static bool BothKnown((string? Father, string? Mother) couple)
    {
        return couple.Father != null && couple.Mother != null;
    }

    // The two parents are married, or can marry before the birth. "before" is the book without the new
    // link: with it, the child would count as a wedding that was not written down (WeddingWindow.cs).
    private bool MarriedBefore(CharacterBook before, string oneId, string otherId, double birth)
    {
        foreach (Marriage marriage in world.Book.MarriagesOf(oneId))
        {
            if (marriage.Joins(otherId))
            {
                return !(marriage.Married.Number > birth) && !(marriage.Divorced.Number < birth - 1);
            }
        }

        Character one = world.Person(oneId);
        Character other = world.Person(otherId);
        if (other.Birth.Number == null || one.Sex == other.Sex
            || Kinship.AreCloseKin(Kinship.AncestorsOf(world.Book, oneId, int.MaxValue), Kinship.AncestorsOf(world.Book, otherId, int.MaxValue)))
        {
            return false;
        }

        PossibleYears? years = WeddingWindow.Between(before, one, other, numbers).Years;
        if (years == null || years.First >= birth)
        {
            return false;
        }

        double wedding = Math.Min(birth - 1, Math.Max(years.First, birth - world.Random.Between(1, Math.Max(1, world.Settings.FewYears))));
        world.Marry(Generators.PersonMaker.MakeMarriage(one, other, wedding));
        return true;
    }

    // New people between an ancestor and a person without known parents.
    private bool Descend(string ancestorId, string personId)
    {
        double from = world.BirthOf(ancestorId);
        double years = world.BirthOf(personId) - from;
        int births = BirthsIn(years);
        if (births <= 1)
        {
            return false;  // for one birth, nobody new is needed: that is LinkParent
        }

        string current = ancestorId;
        for (int i = 1; i < births; i++)
        {
            double target = from + (years * i / births);
            double next = from + (years * (i + 1) / births);
            int around = Math.Min(3, world.Settings.FewYears);
            Sex sex = SexInLine(world.Person(current), world.Person(personId), isLast: i == births - 1);
            Character? child = new HeadFamily(world, current).AddChild(sex, new BirthYears(target - around, target + around), next + 1);
            if (child?.FatherId == null || child.MotherId == null)
            {
                return false;
            }

            current = child.Id;
        }

        return LinkParent(current, personId);
    }

    // How many births fill these years, each parent at a possible age; 0 when no number does.
    private int BirthsIn(double years)
    {
        double generation = ((numbers.MarriageAgeMin + numbers.MarriageAgeMax) / 2.0) + (2 * world.Settings.FewYears) - 2;
        int usual = Math.Max(1, (int)Math.Round(years / generation));
        foreach (int births in new[] { usual, usual + 1, usual - 1 })
        {
            if (births >= 1 && years / births >= numbers.MarriageAgeMin + 2 && years / births <= numbers.LastChildAge - 2)
            {
                return births;
            }
        }

        return 0;
    }

    // See the file header.
    private Sex SexInLine(Character parent, Character end, bool isLast)
    {
        Lineage? dynasty = world.Book.FindLineage(end.LineageId);
        if (dynasty == null)
        {
            return world.Random.Chance(50) ? Sex.Male : Sex.Female;
        }

        Sex keepsDynasty = dynasty.Rule == LineageRule.Mother ? Sex.Female : Sex.Male;
        Sex leavesIt = keepsDynasty == Sex.Male ? Sex.Female : Sex.Male;
        return isLast && parent.LineageId != dynasty.Id ? leavesIt : keepsDynasty;
    }

    // New ancestors some generations above one person; the other one descends from them too.
    private bool ShareAncestors(string oneId, string otherId, int up)
    {
        string below = oneId;
        for (int i = 1; i < up; i++)
        {
            Character person = world.Person(below);
            (string? father, string? mother) = parents.Of(below);
            if (father == null || mother == null)
            {
                return false;
            }

            // The parent who has no known parents themselves: the one just made, or one of the two.
            bool throughMother = person.FatherId != null || (person.MotherId == null && world.Random.Chance(30));
            below = throughMother ? mother : father;
        }

        Character top = world.Person(below);
        if (top.FatherId != null || top.MotherId != null)
        {
            return false;
        }

        (string? ancestor, string? wife) = parents.Of(below);
        if (ancestor == null || wife == null)
        {
            return false;
        }

        double birth = world.BirthOf(otherId);
        bool sameCouple = BirthsIn(birth - world.BirthOf(ancestor)) == 1;
        return sameCouple ? ShareParents(ancestor, wife, otherId) : Descend(ancestor, otherId);
    }

    // The couple just made has one child more, a person of the map: their dates are moved to make it possible.
    private bool ShareParents(string father, string mother, string childId)
    {
        Character child = world.Person(childId);
        double birth = child.Birth.Number!.Value;
        double? wedding = world.Book.MarriagesOf(mother).Find(marriage => marriage.Joins(father))?.Married.Number;
        if (child.FatherId != null || child.MotherId != null || child.OutOfWedlock || wedding == null || wedding >= birth)
        {
            return false;
        }

        foreach (string parentId in new[] { father, mother })
        {
            Character parent = world.Person(parentId);
            double born = Math.Max(parent.Birth.Number!.Value, birth - numbers.LastChildAge);
            double dies = Math.Max(parent.Death.Number!.Value, birth + world.Settings.FewYears);
            if (wedding - born < numbers.MarriageAgeMin)
            {
                return false;  // too young at the wedding
            }

            world.Change(parent with { Birth = new CharacterDate(born, ""), Death = new CharacterDate(dies, "") });
        }

        world.Link(new ParentLink(childId, father, mother));
        return true;
    }
}
