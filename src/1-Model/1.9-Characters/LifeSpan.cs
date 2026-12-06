// LifeSpan.cs
//
// WHAT: who is alive, and how old, at a number on the history's scale
// (spec 1.2: "the app knows who is alive and how old at the date shown").
//
// THE RULES (spec 1.2, the "rough data still works" part):
//   - alive from the birth number on (included) until the death number
//     (excluded): someone who dies in 1080 is no longer alive at 1080;
//   - no birth number: alive at every number before the death;
//   - no death number: alive at every number from the birth on;
//   - neither: alive at every number.
// A text without a number ("long ago") gives no number, so it counts as unknown.
// Age is known only when the birth number is: age = number - birth.

using System;

namespace Worldbuilder.Model.Characters;

/// <summary>Who is alive and how old at a given number (see the file header).</summary>
public static class LifeSpan
{
    /// <summary>
    /// Whether a character is alive at a number.
    /// Example: born 1032, died 1080: alive at 1032 and 1079, not at 1031 nor 1080.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="at">The number, on the history's scale.</param>
    /// <returns>True when alive at that number.</returns>
    public static bool IsAliveAt(Character character, double at)
    {
        ArgumentNullException.ThrowIfNull(character);
        double? born = character.Birth.Number;
        double? died = character.Death.Number;
        bool bornAlready = born == null || born.Value <= at;
        bool notDeadYet = died == null || at < died.Value;
        return bornAlready && notDeadYet;
    }

    /// <summary>
    /// A character's age at a number: number minus birth number.
    /// Example: born 1032, at 1066: 34.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="at">The number, on the history's scale.</param>
    /// <returns>The age, or null when the birth number is unknown or the number comes before the birth.</returns>
    public static double? AgeAt(Character character, double at)
    {
        ArgumentNullException.ThrowIfNull(character);
        double? born = character.Birth.Number;
        if (born == null || at < born.Value)
        {
            return null;
        }

        return at - born.Value;
    }

    /// <summary>
    /// Says in words how a character is at a number, for the family tree and lists.
    /// Example: "alive, 34", "not yet born", "dead (aged 48)", "alive".
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="at">The number, on the history's scale.</param>
    /// <returns>A short text.</returns>
    public static string InWords(Character character, double at)
    {
        ArgumentNullException.ThrowIfNull(character);
        if (IsAliveAt(character, at))
        {
            double? age = AgeAt(character, at);
            return age == null ? "alive" : "alive, " + CharacterDate.NumberText(Math.Floor(age.Value));
        }

        double? born = character.Birth.Number;
        if (born != null && at < born.Value)
        {
            return "not yet born";
        }

        double? died = character.Death.Number;
        if (born != null && died != null)
        {
            return "dead (aged " + CharacterDate.NumberText(Math.Floor(died.Value - born.Value)) + ")";
        }

        return "dead";
    }
}
