// SettingKeys.cs
//
// WHAT: gives a key to every setting of a country that may change with time, and
// reads or writes the setting of that key:
//   "swings", "turnout"...              a level, the turnout, the polls, the growth
//   "leaning|party|value"               who likes which party (or goes to vote)
//   "move|trait|given|from|to"          the chance of changing, in percent
//   "pull|trait"                        how much people follow the crowd
//
// WHAT CANNOT CHANGE, and why: the people at the start, their first shares, the
// size of the groups and the length of a cycle describe the start or the counting
// itself; how long an age lasts belongs to the ages. The laws have their reforms.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>The keys of the settings that may change with time (see the file header).</summary>
public static class SettingKeys
{
    /// <summary>One plain setting of a country.</summary>
    /// <param name="Key">Its key, also written in the file.</param>
    /// <param name="Name">Its name on the screen.</param>
    /// <param name="Read">Reads it.</param>
    /// <param name="Write">Gives the country with another number.</param>
    public sealed record PlainSetting(string Key, string Name, Func<Society, double> Read, Func<Society, double, Society> Write);

    private const string Leaning = "leaning";
    private const string Move = "move";
    private const string Pull = "pull";

    /// <summary>The key of the wear of power.</summary>
    public const string WearOfPower = "wearOfPower";

    /// <summary>The key of the swings.</summary>
    public const string Swings = "swings";

    /// <summary>The key of the surprises.</summary>
    public const string Surprises = "surprises";

    /// <summary>The key of the local touch.</summary>
    public const string LocalTouch = "localDifferences";

    /// <summary>The key of the turnout.</summary>
    public const string Turnout = "turnout";

    /// <summary>The key of the number of institutes.</summary>
    public const string Institutes = "institutes";

    /// <summary>The key of the lean of the institutes.</summary>
    public const string PollSlant = "pollSlant";

    /// <summary>The key of the number of people asked in a poll.</summary>
    public const string PollSample = "pollSample";

    /// <summary>The key of the growth of the population.</summary>
    public const string Growth = "growth";

    /// <summary>The settings that are one number for the whole country, in the order of the page Opinion.</summary>
    public static readonly IReadOnlyList<PlainSetting> Plain = new List<PlainSetting>
    {
        new PlainSetting(Swings, "Swings", society => society.Swings, (society, number) => society with { Swings = number }),
        new PlainSetting(Surprises, "Surprises", society => society.Surprises, (society, number) => society with { Surprises = number }),
        new PlainSetting(WearOfPower, "Wear of power", society => society.WearOfPower, (society, number) => society with { WearOfPower = number }),
        new PlainSetting(LocalTouch, "Local touch", society => society.LocalDifferences, (society, number) => society with { LocalDifferences = number }),
        new PlainSetting(Turnout, "Turnout", society => society.Turnout, (society, number) => society with { Turnout = number }),
        new PlainSetting(Institutes, "Institutes", society => society.Institutes, (society, number) => society with { Institutes = Whole(number) }),
        new PlainSetting(PollSlant, "Lean", society => society.PollSlant, (society, number) => society with { PollSlant = number }),
        new PlainSetting(PollSample, "Each asks", society => society.PollSample, (society, number) => society with { PollSample = Whole(number) }),
        new PlainSetting(Growth, "Growth", society => society.Growth, (society, number) => society with { Growth = number }),
    };

    /// <summary>The key of a leaning.</summary>
    /// <param name="leaningKey">Its key in <see cref="Society.Leanings"/>: "party|value".</param>
    /// <returns>The key.</returns>
    public static string OfLeaning(string leaningKey)
    {
        return NumberTable.Key(Leaning, leaningKey);
    }

    /// <summary>The key of a chance of changing.</summary>
    /// <param name="traitId">The trait.</param>
    /// <param name="moveKey">Its key in <see cref="Trait.Moves"/>: "given|from|to".</param>
    /// <returns>The key.</returns>
    public static string OfMove(string traitId, string moveKey)
    {
        return NumberTable.Key(Move, traitId, moveKey);
    }

    /// <summary>The key of how much people follow the crowd.</summary>
    /// <param name="traitId">The trait.</param>
    /// <returns>The key.</returns>
    public static string OfPull(string traitId)
    {
        return NumberTable.Key(Pull, traitId);
    }

    /// <summary>The key in <see cref="Society.Leanings"/> that a key stands for.</summary>
    /// <param name="key">A key of a setting.</param>
    /// <returns>"party|value", or null when it is no leaning.</returns>
    public static string? LeaningIn(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.StartsWith(Leaning + "|", StringComparison.Ordinal) ? key.Substring(Leaning.Length + 1) : null;
    }

    /// <summary>The trait whose changes a key is about.</summary>
    /// <param name="key">A key of a setting.</param>
    /// <returns>The trait's ID, or null when it is neither a chance of changing nor a pull.</returns>
    public static string? TraitIn(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        string[] parts = key.Split('|');
        return parts.Length > 1 && (parts[0] == Move || parts[0] == Pull) ? parts[1] : null;
    }

    /// <summary>The number a country has under a key.</summary>
    /// <param name="society">The country.</param>
    /// <param name="key">The key.</param>
    /// <returns>The number; null when the country has no such setting (written by a newer app, or about a trait that is gone).</returns>
    public static double? Read(Society society, string key)
    {
        ArgumentNullException.ThrowIfNull(society);
        if (LeaningIn(key) is string leaning)
        {
            return society.Leanings.Of(leaning);
        }

        if (TraitIn(key) is string traitId)
        {
            Trait? trait = society.FindTrait(traitId);
            return trait == null ? null : IsPull(key) ? trait.Pull : trait.Moves.Of(MoveIn(key, traitId));
        }

        return FindPlain(key)?.Read(society);
    }

    /// <summary>A country with another number under a key.</summary>
    /// <param name="society">The country.</param>
    /// <param name="key">The key.</param>
    /// <param name="number">The number.</param>
    /// <returns>The country; the same one when it has no such setting.</returns>
    public static Society Write(Society society, string key, double number)
    {
        ArgumentNullException.ThrowIfNull(society);
        if (LeaningIn(key) is string leaning)
        {
            return society with { Leanings = society.Leanings.With(leaning, number) };
        }

        if (TraitIn(key) is string traitId)
        {
            return society.FindTrait(traitId) is Trait trait
                ? SocietyEditing.WithTrait(society, IsPull(key) ? trait with { Pull = number } : trait with { Moves = trait.Moves.With(MoveIn(key, traitId), number) })
                : society;
        }

        return FindPlain(key)?.Write(society, number) ?? society;
    }

    /// <summary>The plain setting of a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The setting, or null.</returns>
    public static PlainSetting? FindPlain(string key)
    {
        return new List<PlainSetting>(Plain).Find(one => one.Key == key);
    }

    private static bool IsPull(string key)
    {
        return key.StartsWith(Pull + "|", StringComparison.Ordinal);
    }

    private static string MoveIn(string key, string traitId)
    {
        int start = Move.Length + traitId.Length + 2;  // the two separators
        return key.Length > start ? key.Substring(start) : "";
    }

    private static int Whole(double number)
    {
        return (int)Math.Round(number);
    }
}
