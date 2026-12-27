// HeirMaker.cs
//
// WHAT: makes up a new person who takes an office, when the family has
// nobody left (or when the user prefers someone new).
//
// WHO THEY ARE depends on the law of succession:
//   - a rule of the family tree: a child of the holder who left, unknown until
//     now, when the dates allow one. The other parent is a husband or wife of
//     the holder who could have had the child, else is not known;
//   - else, or when no child was possible (the holder died a child, or their
//     birth year is unknown): a relative of the same dynasty whose parents are
//     not known;
//   - an election among everyone, or "someone new": a person without dynasty.
//
// THEIR DATES come from the same numbers as the generated families
// (LineageSettings): the parents' marriage ages, the mother's last child, the
// lifespan. The new person is always alive when they take the office, and old
// enough for the law. For a father too, the mother's "last child" age is the
// limit (inferred: it keeps the generations at a usual length).
// They get the holder's values (culture, faith...), so that their name comes
// from the right list.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Generators;

/// <summary>What new people are made from: how long they live and what they are called.</summary>
/// <param name="Settings">The numbers of a preset, such as Medieval.</param>
/// <param name="Names">The name lists of this computer.</param>
/// <param name="PickedList">The name list picked by hand, or null to let the app choose.</param>
public sealed record NewPeople(LineageSettings Settings, NameLibrary Names, NameList? PickedList);

/// <summary>Makes a new holder (see the file header).</summary>
internal sealed class HeirMaker
{
    private readonly CharacterBook book;
    private readonly Vacancy vacancy;
    private readonly SuccessionLaw law;
    private readonly NewPeople newPeople;
    private readonly LineageSettings settings;
    private readonly SeededRandom random;

    /// <summary>Prepares the maker for one vacancy.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="vacancy">The seat to fill.</param>
    /// <param name="law">The law of succession.</param>
    /// <param name="newPeople">How long new people live and what they are called.</param>
    /// <param name="random">The random numbers.</param>
    public HeirMaker(CharacterBook book, Vacancy vacancy, SuccessionLaw law, NewPeople newPeople, SeededRandom random)
    {
        this.book = book;
        this.vacancy = vacancy;
        this.law = law;
        this.newPeople = newPeople;
        settings = newPeople.Settings.Checked();
        this.random = random;
    }

    /// <summary>Makes the new holder.</summary>
    /// <returns>The person, not yet in the book, and why they have no name ("" when they have one).</returns>
    public (Character Person, string NameProblem) Make()
    {
        Sex sex = law.Sexes switch
        {
            SuccessionSexes.MenFirst or SuccessionSexes.MenOnly => Sex.Male,
            SuccessionSexes.WomenFirst or SuccessionSexes.WomenOnly => Sex.Female,
            _ => random.Chance(50) ? Sex.Male : Sex.Female,
        };
        Character person = (law.FollowsBlood ? MakeChild(sex) : null) ?? MakeGrownUp(sex);
        GeneratedName name = NamePicker.FirstName(newPeople.Names, book, person, vacancy.At, random, pickedList: newPeople.PickedList);
        return name.Name == null ? (person, name.Reason) : (person with { Name = name.Name }, "");
    }

    // A child of the holder, or null when the dates allow none.
    private Character? MakeChild(Sex sex)
    {
        Character holder = vacancy.Before;
        if (holder.Birth.Number == null)
        {
            return null;
        }

        double first = holder.Birth.Number.Value + settings.MarriageAgeMin;
        double last = Math.Min(LastBirthFor(holder), vacancy.At - law.YoungestAge);
        Character? otherParent = null;
        foreach (Marriage marriage in book.MarriagesOf(holder.Id))
        {
            Character? spouse = book.Find(marriage.OtherThan(holder.Id));
            if (spouse?.Birth.Number == null || spouse.Sex == holder.Sex)
            {
                continue;
            }

            double firstTogether = Math.Max(first, Math.Max(spouse.Birth.Number.Value + settings.MarriageAgeMin, marriage.Married.Number ?? double.NegativeInfinity));
            double lastTogether = Math.Min(last, Math.Min(LastBirthFor(spouse), marriage.Divorced.Number ?? double.PositiveInfinity));
            if (Math.Ceiling(firstTogether) <= Math.Floor(lastTogether))
            {
                (first, last, otherParent) = (firstTogether, lastTogether, spouse);
                break;
            }
        }

        if (Math.Ceiling(first) > Math.Floor(last))
        {
            return null;
        }

        double birth = random.Between((int)Math.Ceiling(first), (int)Math.Floor(last));

        // When the holder's sex is not known, a husband says that they are the mother.
        bool holderIsMother = holder.Sex == Sex.Female || (holder.Sex == Sex.Unknown && otherParent?.Sex == Sex.Male);
        string? fatherId = holderIsMother ? otherParent?.Id : holder.Id;
        string? motherId = holderIsMother ? holder.Id : otherParent?.Id;
        return MakePerson(sex, birth) with
        {
            FatherId = fatherId,
            MotherId = motherId,
            LineageId = LineageInheritance.LineageOfChild(book, fatherId, motherId, birth),
            Values = MapSpouses.ValuesAt(book, holder, otherParent, birth),
        };
    }

    // The last year in which someone can have a child.
    private double LastBirthFor(Character parent)
    {
        double tooOld = parent.Birth.Number!.Value + settings.LastChildAge;
        return Math.Min(tooOld, parent.Death.Number ?? double.PositiveInfinity);
    }

    // Someone whose parents are not known, old enough to rule.
    private Character MakeGrownUp(Sex sex)
    {
        int youngest = Math.Max(settings.MarriageAgeMin, law.YoungestAge);
        int age = random.Between(youngest, Math.Max(youngest, settings.MarriageAgeMax));
        return MakePerson(sex, Math.Floor(vacancy.At) - age) with
        {
            LineageId = law.FollowsBlood || law.FollowsDynasty ? vacancy.Before.LineageId : null,
            Values = MapSpouses.ValuesAt(book, vacancy.Before, null, vacancy.At),
        };
    }

    // Dates only: alive at least a year after taking the office.
    private Character MakePerson(Sex sex, double birth)
    {
        int ageThen = (int)Math.Ceiling(vacancy.At - birth);
        int shortest = Math.Max(settings.LifespanMin, ageThen + 1);
        int life = random.Between(shortest, Math.Max(shortest, settings.LifespanMax));
        return new Character(StableIds.NewCharacterId(), "")
        {
            Sex = sex,
            Birth = new CharacterDate(birth, ""),
            Death = new CharacterDate(birth + life, ""),
        };
    }
}
