// ParentMaker.cs
//
// WHAT: the father and mother of someone, made when they are not known, with the
// dates that fit: grown up at the wedding, the wedding before the birth, the
// mother alive at it.
//
// WHICH DYNASTY A NEW PARENT BELONGS TO: the child's, for the parent whose
// dynasty a child joins by the rule of the child's dynasty (Lineage.Rule);
// the other one has none.
//
// ONE PARENT KNOWN: the other one is the known parent's husband or wife who could have had the
// child, else a new one. For a child born out of wedlock the missing parent stays
// unknown: that is what the mark says (LineageSettings.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.Relatives;

/// <summary>Finds or makes parents (see the file header).</summary>
internal sealed class ParentMaker
{
    private readonly LineWorld world;
    private readonly LineageSettings numbers;

    /// <summary>Prepares it.</summary>
    /// <param name="world">The people.</param>
    public ParentMaker(LineWorld world)
    {
        this.world = world;
        numbers = world.Settings.Numbers;
    }

    /// <summary>The two people whose children are this person's brothers and sisters.</summary>
    /// <param name="childId">The person, who has a year of birth.</param>
    /// <returns>Father and mother; null for one who cannot be found or made.</returns>
    public (string? Father, string? Mother) Of(string childId)
    {
        Character child = world.Person(childId);
        Character? father = world.Book.Find(child.FatherId);
        Character? mother = world.Book.Find(child.MotherId);
        foreach (Character? known in new[] { father, mother })
        {
            if (known != null && known.Birth.Number == null)
            {
                world.AddNote(known.ShownName + " has no year of birth: give them one first.");
                return (null, null);
            }
        }

        if (father != null && mother != null)
        {
            return (father.Id, mother.Id);
        }

        if (father == null && mother == null)
        {
            return MakeBoth(child);
        }

        Character parent = father ?? mother!;
        string? other = child.OutOfWedlock ? new HeadFamily(world, parent.Id).SpouseId() : OtherParent(child, parent);
        return father != null ? (father.Id, other) : (other, mother!.Id);
    }

    private (string? Father, string? Mother) MakeBoth(Character child)
    {
        double birth = child.Birth.Number!.Value;
        Lineage? dynasty = world.Book.FindLineage(child.LineageId);
        bool throughMother = dynasty?.Rule == LineageRule.Mother;
        double wedding = birth - world.Random.Between(1, Math.Max(1, world.Settings.FewYears));
        List<CharacterValue> values = MapSpouses.ValuesAt(world.Book, child, null, birth);
        Character father = AliveAt(world.Maker.MakeGrownUp(world.Book, Sex.Male, wedding, throughMother ? null : dynasty?.Id, values), birth);
        Character mother = AliveAt(world.Maker.MakeGrownUp(world.Book, Sex.Female, wedding, throughMother ? dynasty?.Id : null, values), birth);
        world.Add(new[] { father, mother }, PersonMaker.MakeMarriage(father, mother, wedding));
        world.Link(new ParentLink(child.Id, father.Id, mother.Id));
        return (father.Id, mother.Id);
    }

    // The missing parent: a husband or wife of the known one who fits, else a new person.
    private string? OtherParent(Character child, Character known)
    {
        double birth = child.Birth.Number!.Value;
        bool missingIsMother = child.MotherId == null;
        foreach (Marriage marriage in world.Book.MarriagesOf(known.Id))
        {
            Character? spouse = world.Book.Find(marriage.OtherThan(known.Id));
            double? age = spouse?.Birth.Number == null ? null : birth - spouse.Birth.Number.Value;
            bool rightSex = spouse != null && spouse.Sex != (missingIsMother ? Sex.Male : Sex.Female);
            bool rightAge = age >= numbers.MarriageAgeMin && (!missingIsMother || age <= numbers.LastChildAge) && !(spouse!.Death.Number < birth - 1);
            if (rightSex && rightAge)
            {
                return Linked(child, spouse!.Id, missingIsMother);
            }
        }

        double earliest = known.Birth.Number!.Value + numbers.MarriageAgeMin;
        double wedding = Math.Max(birth - world.Random.Between(1, Math.Max(1, world.Settings.FewYears)), earliest);
        if (wedding > birth)
        {
            return null;  // the known parent was a child: nothing sound can be made
        }

        Sex sex = missingIsMother ? Sex.Female : Sex.Male;
        List<CharacterValue> values = MapSpouses.ValuesAt(world.Book, known, null, wedding);
        Character made = AliveAt(world.Maker.MakeGrownUp(world.Book, sex, wedding, null, values), birth);
        world.Add(new[] { made }, PersonMaker.MakeMarriage(known, made, wedding));
        return Linked(child, made.Id, missingIsMother);
    }

    private string Linked(Character child, string parentId, bool isMother)
    {
        world.Link(new ParentLink(child.Id, isMother ? null : parentId, isMother ? parentId : null));
        return parentId;
    }

    private Character AliveAt(Character person, double year)
    {
        return person.Death.Number > year
            ? person
            : person with { Death = new CharacterDate(year + world.Random.Between(1, world.Settings.FewYears * 3), "") };
    }
}
