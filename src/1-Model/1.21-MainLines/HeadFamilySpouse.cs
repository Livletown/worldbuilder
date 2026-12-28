// HeadFamilySpouse.cs
//
// WHAT: another part of the HeadFamily class ("partial class"): finds or makes the
// husband or wife of a head.
//
// THE COUPLE: the first husband or wife on the map who could have had a child
// at the right time; else another one, if the head has none. A head who was
// married on the map and has no fitting spouse gets another one only when the
// earlier ones are dead by then.
//
// WHERE THEY COME FROM: a share of them belong to a dynasty (SpouseChoices.cs):
// someone free who exists already (SpouseFinder.cs), else a new member of one.
//
// THE WEDDING IS TIMED FOR THE HEIR: a king who needs a son of six in 1120
// marries early enough, but not so early that his wife is too old in 1114.

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>Makes the family of one head (see HeadFamily.cs).</summary>
internal sealed partial class HeadFamily
{
    // A marriage of the book in which a child can be born (in the years given, when some are).
    private ParentPair? PairOnTheMap(BirthYears? years)
    {
        foreach (Marriage marriage in world.Book.MarriagesOf(headId))
        {
            Character? spouse = world.Book.Find(marriage.OtherThan(headId));
            if (spouse?.Birth.Number == null || spouse.Id == world.StaysChildless || (spouse.Sex != Sex.Unknown && spouse.Sex == Head.Sex))
            {
                continue;
            }

            ParentPair pair = PairOf(spouse);
            BirthYears together = YearsOf(pair);
            double first = Math.Max(together.First, years?.First ?? together.First);
            double last = Math.Min(together.Last, years?.Last ?? together.Last);
            if (Math.Ceiling(first) <= Math.Floor(last))
            {
                return pair;
            }
        }

        return null;
    }

    // A new husband or wife, or null when the head is still married then or dies too young.
    private ParentPair? NewPair(BirthYears? childYears)
    {
        double birth = world.BirthOf(headId);
        double earliest = birth + numbers.MarriageAgeMin;
        double death = Head.Death.Number ?? (birth + numbers.LifespanMax);
        double married = birth + world.Random.Between(numbers.MarriageAgeMin, numbers.MarriageAgeMax);
        if (childYears != null)
        {
            married = Math.Min(married, childYears.Last - 1);
            if (!HeadIsMother)
            {
                // A wife is at most MarriageAgeMax at the wedding: later than this, she can still have the child.
                married = Math.Max(married, childYears.First - (numbers.LastChildAge - numbers.MarriageAgeMax));
            }
        }

        married = Math.Max(married, earliest);
        foreach (Marriage before in world.Book.MarriagesOf(headId))
        {
            Character? spouse = world.Book.Find(before.OtherThan(headId));
            double? over = before.Divorced.Number ?? spouse?.Death.Number;
            if (over == null)
            {
                return null;  // still married, as far as the map says
            }

            married = Math.Max(married, over.Value + 1);
        }

        if (married >= death || married > world.LastYear || (childYears != null && married >= childYears.Last))
        {
            return null;
        }

        Sex sex = HeadIsMother ? Sex.Male : Sex.Female;
        bool fromDynasty = world.Spouses.Dynasties.IsWanted(world.Random);
        Character? free = fromDynasty ? world.Spouses.Free(world, Head, sex, married, childYears) : null;
        if (free != null)
        {
            world.Marry(PersonMaker.MakeMarriage(Head, free, married));
            return PairOf(free);
        }

        Character made = NewSpouse(sex, married, fromDynasty);
        if (childYears != null && made.Death.Number <= childYears.Last)
        {
            made = made with { Death = new CharacterDate(childYears.Last + world.Settings.FewYears, "") };  // alive for the child needed
        }

        world.Add(new[] { made }, PersonMaker.MakeMarriage(Head, made, married));
        return PairOf(made);
    }

    // Someone new, whose dynasty is made too when it is a new one.
    private Character NewSpouse(Sex sex, double married, bool fromDynasty)
    {
        SpouseOrigin origin = fromDynasty ? world.Spouses.Dynasties.Choose(world.Book, Head, married, world.Random, world.DyingOut) : SpouseOrigin.Nowhere;
        if (origin.Made != null)
        {
            world.Add(origin.Made);
        }

        world.AddNote(origin.Note);
        return world.Maker.MakeGrownUp(world.Book, sex, married, origin.DynastyId, origin.Values ?? MapSpouses.ValuesAt(world.Book, Head, null, married));
    }

    private ParentPair PairOf(Character spouse)
    {
        Character father = HeadIsMother ? spouse : Head;
        Character mother = HeadIsMother ? Head : spouse;
        return new ParentPair(father, LastYearOf(father), mother, mother.Birth.Number!.Value, LastYearOf(mother));
    }

    private double LastYearOf(Character person)
    {
        return person.Death.Number ?? (person.Birth.Number!.Value + numbers.LifespanMax);
    }

    // From the wedding to the mother's last child, or to the first death.
    private BirthYears YearsOf(ParentPair pair)
    {
        Marriage? marriage = world.Book.MarriagesOf(headId).Find(one => one.Joins(OtherOf(pair).Id));
        double youngest = Math.Max(pair.MotherBirth, pair.Father.Birth.Number!.Value) + numbers.MarriageAgeMin;
        double first = Math.Max(youngest, marriage?.Married.Number ?? youngest) + 1;
        double last = Math.Min(pair.MotherBirth + numbers.LastChildAge, Math.Min(pair.MotherDeath, pair.FatherDeath));
        return new BirthYears(first, Math.Min(last, marriage?.Divorced.Number ?? last));
    }
}
