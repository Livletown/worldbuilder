// ParentMaker.cs
//
// WHAT: the father and mother of someone, made when they are not known, with the
// dates that fit: grown up at the wedding, the wedding before the birth, the
// mother alive at it.
//
// WHICH DYNASTY A NEW PARENT BELONGS TO: the child's, for the parent whose
// dynasty a child joins by the rule of the child's dynasty (Lineage.Rule). A
// mother who marries into it may come from another one (SpouseChoices.cs). A new
// father has none then: his other children would join his dynasty, not their brother's.
//
// ONE PARENT KNOWN: the other one is the known parent's husband or wife of that time who could have
// had the child, else a new one. For a child born out of wedlock the missing parent stays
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
                world.AddNote(world.Book.ShortNameOf(known) + " has no year of birth: give them one first.");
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
        world.Add(new[] { father });
        Character mother = throughMother
            ? world.Maker.MakeGrownUp(world.Book, Sex.Female, wedding, dynasty!.Id, values)
            : NewMother(father, wedding, values);
        mother = NotTooOld(AliveAt(mother, birth), birth);
        world.Add(new[] { mother }, PersonMaker.MakeMarriage(father, mother, wedding));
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
            bool marriedThen = !(marriage.Married.Number > birth) && !(marriage.Divorced.Number < birth - 1);
            if (rightSex && rightAge && marriedThen)
            {
                return Linked(child, spouse!.Id, missingIsMother);
            }

            // Still married to someone else then: a second husband or wife at the same time would be wrong.
            bool weddingBefore = !(marriage.Married.Number > birth);
            double? over = marriage.Divorced.Number ?? spouse?.Death.Number;
            if (weddingBefore && !(over < birth))
            {
                world.AddNote(world.Book.ShortNameOf(known) + " was married to " + (spouse == null ? "someone" : world.Book.ShortNameOf(spouse)) + ", who cannot be the other parent of " + world.Book.ShortNameOf(child)
                    + " by the years written: check them.");
                return null;
            }
        }

        double earliest = known.Birth.Number!.Value + numbers.MarriageAgeMin;
        double wedding = Math.Max(birth - world.Random.Between(1, Math.Max(1, world.Settings.FewYears)), Math.Max(earliest, FreeFrom(known, birth)));
        if (wedding > birth)
        {
            return null;  // the known parent was a child: nothing sound can be made
        }

        Sex sex = missingIsMother ? Sex.Female : Sex.Male;
        List<CharacterValue> values = MapSpouses.ValuesAt(world.Book, known, null, wedding);
        Character made = missingIsMother && known.LineageId != null && known.LineageId == child.LineageId
            ? NewMother(known, wedding, values)
            : world.Maker.MakeGrownUp(world.Book, sex, wedding, child.LineageId == known.LineageId ? null : child.LineageId, values);
        made = AliveAt(made, birth);
        made = missingIsMother ? NotTooOld(made, birth) : made;
        double? next = NextWedding(known, birth);
        if (made.Death.Number > next)
        {
            made = made with { Death = new CharacterDate(next.Value, "") };  // the known parent married again on the map
        }

        world.Add(new[] { made }, PersonMaker.MakeMarriage(known, made, wedding));
        return Linked(child, made.Id, missingIsMother);
    }

    // A new mother, from another dynasty when the choices say so.
    private Character NewMother(Character father, double wedding, IReadOnlyList<CharacterValue> values)
    {
        SpouseDynasties dynasties = world.Spouses.Dynasties;
        SpouseOrigin origin = father.LineageId != null && dynasties.IsWanted(world.Random)
            ? dynasties.Choose(world.Book, father, wedding, world.Random)
            : SpouseOrigin.Nowhere;
        if (origin.Made != null)
        {
            world.Add(origin.Made);
        }

        world.AddNote(origin.Note);
        return world.Maker.MakeGrownUp(world.Book, Sex.Female, wedding, origin.DynastyId, origin.Values ?? values);
    }

    private Character NotTooOld(Character mother, double childBirth)
    {
        double earliest = childBirth - numbers.LastChildAge;
        return mother.Birth.Number < earliest ? mother with { Birth = new CharacterDate(earliest, "") } : mother;
    }

    // The year after the end of the last marriage before a number.
    private double FreeFrom(Character person, double before)
    {
        double free = double.NegativeInfinity;
        foreach (Marriage marriage in world.Book.MarriagesOf(person.Id))
        {
            double? over = marriage.Divorced.Number ?? world.Book.Find(marriage.OtherThan(person.Id))?.Death.Number;
            free = over < before ? Math.Max(free, over.Value) : free;
        }

        return free;
    }

    private double? NextWedding(Character person, double after)
    {
        double? next = null;
        foreach (Marriage marriage in world.Book.MarriagesOf(person.Id))
        {
            double? wedding = marriage.Married.Number;
            next = wedding > after && !(wedding >= next) ? wedding : next;
        }

        return next;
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
