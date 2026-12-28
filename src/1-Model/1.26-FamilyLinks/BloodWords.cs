// BloodWords.cs
//
// WHAT: the word for any blood relative, however far: "great-grandmother",
// "second cousin", "first cousin once removed".
//
// HOW COUSINS ARE COUNTED (established, the usual English way): people who share
// grandparents are first cousins, great-grandparents second cousins, and so on; "once
// removed" means that one of them stands one generation further from the shared ancestor.
//
// WHY NOT KinWords (1.9): it says "cousin" and "distant relative", which is enough
// for a line of succession. Here the user chooses between a second and a third cousin.

using System;
using System.Globalization;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>Names blood relatives (see the file header).</summary>
public static class BloodWords
{
    private static readonly string[] Ordinals = { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth" };

    /// <summary>
    /// The word for a relative. Example: <c>BloodWords.Of(1, 2, Sex.Male)</c> is "nephew":
    /// one step up from the person to a parent, then two steps down.
    /// </summary>
    /// <param name="up">Steps up from the person to the shared ancestor.</param>
    /// <param name="down">Steps down from there to the relative.</param>
    /// <param name="sex">The sex of the relative.</param>
    /// <returns>The word.</returns>
    public static string Of(int up, int down, Sex sex)
    {
        if (up == 0)
        {
            return down == 1 ? BySex(sex, "son", "daughter", "child") : Greats(down - 2) + BySex(sex, "grandson", "granddaughter", "grandchild");
        }

        if (down == 0)
        {
            return up == 1 ? BySex(sex, "father", "mother", "parent") : Greats(up - 2) + BySex(sex, "grandfather", "grandmother", "grandparent");
        }

        if (up == 1)
        {
            return down == 1 ? BySex(sex, "brother", "sister", "brother or sister") : Greats(down - 2) + BySex(sex, "nephew", "niece", "nephew or niece");
        }

        if (down == 1)
        {
            return Greats(up - 2) + BySex(sex, "uncle", "aunt", "uncle or aunt");
        }

        int degree = Math.Min(up, down) - 1;
        string ordinal = degree <= Ordinals.Length ? Ordinals[degree - 1] : degree.ToString(CultureInfo.InvariantCulture) + "th";
        int removed = Math.Abs(up - down);
        string away = removed switch
        {
            0 => "",
            1 => " once removed",
            2 => " twice removed",
            _ => " " + removed.ToString(CultureInfo.InvariantCulture) + " times removed",
        };
        return ordinal + " cousin" + away;
    }

    /// <summary>One of three words, by sex.</summary>
    /// <param name="sex">The sex.</param>
    /// <param name="male">The word for a man.</param>
    /// <param name="female">The word for a woman.</param>
    /// <param name="unknown">The word when it is not known.</param>
    /// <returns>The word.</returns>
    internal static string BySex(Sex sex, string male, string female, string unknown)
    {
        return sex == Sex.Male ? male : sex == Sex.Female ? female : unknown;
    }

    // "great-great-" for 2. Beyond 4, the number is written: "5-times-great-".
    private static string Greats(int count)
    {
        if (count > 4)
        {
            return count.ToString(CultureInfo.InvariantCulture) + "-times-great-";
        }

        string words = "";
        for (int i = 0; i < count; i++)
        {
            words += "great-";
        }

        return words;
    }
}
