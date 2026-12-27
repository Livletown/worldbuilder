// RomanNumbers.cs
//
// WHAT: writes a number in Roman numerals (4 gives "IV") and reads the
// small ones back ("IV" gives 4). Used for rulers who share a name:
// Harold I, Harold II (RegnalNumbers.cs).
//
// THE RULE OF WRITING (established): take the largest symbol that still
// fits, again and again: 1000 M, 900 CM, 500 D, 400 CD, 100 C, 90 XC, 50 L,
// 40 XL, 10 X, 9 IX, 5 V, 4 IV, 1 I. So 14 = 10 + 4 = X + IV.
//
// WHY ONLY SMALL NUMBERS ARE READ: a name may end in one capital letter,
// "Henry C" or "Anna M". From 1 to 39 only I, V and X are used, which are
// rare as the first letter of a second name; C, D, L and M are not.

using System;
using System.Text;

namespace Worldbuilder.Model.Characters;

/// <summary>Writes and reads Roman numerals (see the file header).</summary>
public static class RomanNumbers
{
    /// <summary>The largest number written in Roman numerals: there is no symbol for 5,000.</summary>
    public const int Largest = 3999;

    // The largest number read back (see the file header).
    private const int LargestRead = 39;

    // Each value with its symbol, the largest first.
    private static readonly (int Value, string Symbol)[] Symbols =
    {
        (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
        (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
    };

    /// <summary>A number in Roman numerals. Example: 14 gives "XIV".</summary>
    /// <param name="number">The number, from 1 to <see cref="Largest"/>.</param>
    /// <returns>The numerals.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When the number cannot be written so.</exception>
    public static string Write(int number)
    {
        if (number < 1 || number > Largest)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "Roman numerals go from 1 to " + Largest + ".");
        }

        StringBuilder text = new StringBuilder();
        int left = number;
        foreach ((int value, string symbol) in Symbols)
        {
            while (left >= value)
            {
                text.Append(symbol);
                left -= value;
            }
        }

        return text.ToString();
    }

    /// <summary>Reads a word as a Roman numeral from I to XXXIX. Examples: "IV" gives 4; "iv", "IIII" and "C" give null.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The number, or null when the word is not such a numeral.</returns>
    public static int? Read(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        // Writing each number and comparing is slower than reading the
        // symbols, but it accepts only the right spelling, with no more rules.
        for (int number = 1; number <= LargestRead; number++)
        {
            if (Write(number) == word)
            {
                return number;
            }
        }

        return null;
    }
}
