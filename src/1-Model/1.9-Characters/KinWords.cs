// KinWords.cs
//
// WHAT: says in words what one person is to another: "son", "sister",
// "nephew", "cousin", "wife"... Used by the "Next holder" window, so that one
// sees why somebody comes before somebody else.
//
// HOW: the nearest ancestor of both is found (the fewest steps up from the one
// and down to the other); the two numbers of steps give the word. For
// example 1 up and 2 down is a nephew or a niece. Adopted children count as
// children, as in Kinship.cs.

using System;

namespace Worldbuilder.Model.Characters;

/// <summary>Names the family tie between two people (see the file header).</summary>
public static class KinWords
{
    /// <summary>
    /// What a person is to another one.
    /// Example: <c>KinWords.Of(book, hugh, robert)</c> is "son" when Robert is Hugh's father.
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="person">The person described; they may be new, but their parents must be in the book.</param>
    /// <param name="other">The person they are related to.</param>
    /// <returns>A word or two, or "" when no family tie is known.</returns>
    public static string Of(CharacterBook book, Character person, Character other)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(other);
        (int Up, int Down)? nearest = Kinship.NearestWay(book, other, person);
        if (nearest != null)
        {
            return Word(nearest.Value.Up, nearest.Value.Down, person.Sex);
        }

        foreach (Marriage marriage in book.MarriagesOf(other.Id))
        {
            if (marriage.Joins(person.Id))
            {
                return BySex(person.Sex, "husband", "wife", "spouse");
            }
        }

        return "";
    }

    /// <summary>
    /// A person as the lines of succession write them.
    /// Example: "Hugh, son, aged 23", or "Ada, no family tie".
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="person">The person described; they may be new, but their parents must be in the book.</param>
    /// <param name="other">The person they are related to.</param>
    /// <param name="at">The number at which the age is given.</param>
    /// <returns>The words.</returns>
    public static string Describe(CharacterBook book, Character person, Character other, double at)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(other);
        string kin = Of(book, person, other);
        if (kin.Length == 0)
        {
            bool sameDynasty = person.LineageId != null && person.LineageId == other.LineageId;
            kin = sameDynasty ? "of the same dynasty" : "no family tie";
        }

        double? age = LifeSpan.AgeAt(person, at);
        return book.WholeNameOf(person) + ", " + kin + (age == null ? "" : ", aged " + CharacterDate.NumberText(Math.Floor(age.Value)));
    }

    // "up" steps from the other person to the shared ancestor, then "down" steps to the person.
    private static string Word(int up, int down, Sex sex)
    {
        switch (up, down)
        {
            case (0, 1):
                return BySex(sex, "son", "daughter", "child");
            case (0, 2):
                return BySex(sex, "grandson", "granddaughter", "grandchild");
            case (0, 3):
                return BySex(sex, "great-grandson", "great-granddaughter", "great-grandchild");
            case (1, 0):
                return BySex(sex, "father", "mother", "parent");
            case (2, 0):
                return BySex(sex, "grandfather", "grandmother", "grandparent");
            case (1, 1):
                return BySex(sex, "brother", "sister", "brother or sister");
            case (1, 2):
                return BySex(sex, "nephew", "niece", "nephew or niece");
            case (1, 3):
                return BySex(sex, "great-nephew", "great-niece", "great-nephew or niece");
            case (2, 1):
                return BySex(sex, "uncle", "aunt", "uncle or aunt");
            case (2, 2):
                return "cousin";
        }

        if (up == 0)
        {
            return "descendant";
        }

        return down == 0 ? "ancestor" : "distant relative";
    }

    private static string BySex(Sex sex, string male, string female, string unknown)
    {
        return sex == Sex.Male ? male : sex == Sex.Female ? female : unknown;
    }
}
