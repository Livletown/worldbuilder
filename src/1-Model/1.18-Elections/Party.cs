// Party.cs
//
// WHAT: one party (or faction, or candidate's camp) that people can vote for.
// How much each group likes it stands in the society (Society.Leanings).
//
// TWO NAMES, as states have (1.3 StateNames.cs): "Union of the Valish People" and
// "UVP". The short one is shown where there is little room: over a column, beside a
// line of the chart, in a sentence with several parties. Here the LONG name is the
// one that must be there, because most parties have only that one, and because the
// maps made before format 1.40 already hold it.
//
// From and Until: a party that is founded or dissolved during the history
// can only be voted for between the two years. A country may have hundreds of
// parties in its history, but only a few at the same time.
//
// Replaces: the parties it comes from. "Labour and the Greens merged into the Left
// in 1950" is one party whose two forerunners end in 1950 (PartyReplacement.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>One party (see the file header).</summary>
/// <param name="Id">A unique ID ("pa-...").</param>
/// <param name="Name">Its long name, such as "Liberals" or "Union of the Valish People".</param>
public sealed record Party(string Id, string Name)
{
    private readonly IReadOnlyList<string> tags = new List<string>();

    /// <summary>Its short name, such as "UVP"; "" when it has none (format 1.40).</summary>
    public string ShortName { get; init; } = "";

    /// <summary>What to write where there is little room: the short name, or the long one when there is no short one.</summary>
    public string NameInShort
    {
        get { return ShortName.Length > 0 ? ShortName : Name; }
    }

    /// <summary>Both names, where one learns what the short one means: "Union of the Valish People (UVP)".</summary>
    public string BothNames
    {
        get { return ShortName.Length > 0 && ShortName != Name ? Name + " (" + ShortName + ")" : Name; }
    }

    /// <summary>Its colour in the pictures.</summary>
    public MapColour Colour { get; init; } = ElectionColours.At(0);

    /// <summary>The year it is founded (included), or null: it is there from the start.</summary>
    public double? From { get; init; }

    /// <summary>The year it is dissolved (excluded), or null: never.</summary>
    public double? Until { get; init; }

    /// <summary>The IDs of the parties it comes from: none for a party that is really new (format 1.40).</summary>
    public IReadOnlyList<string> Replaces { get; init; } = new List<string>();

    /// <summary>Its tags, to find it again in the list of parties (format 1.40).</summary>
    public IReadOnlyList<string> Tags
    {
        get
        {
            return tags;
        }

        init
        {
            tags = TagList.Clean(value);
        }
    }

    /// <summary>Free notes about it ("" for none, format 1.40).</summary>
    public string Notes { get; init; } = "";

    /// <summary>
    /// The party of another country whose luck it has, or null for a luck of its own: the parties of a
    /// copied country have new IDs, but must live the same history (format 1.40).
    /// </summary>
    public string? LuckOf { get; init; }

    /// <summary>The word its luck comes from.</summary>
    public string LuckId
    {
        get { return LuckOf ?? Id; }
    }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>
    /// The first letters of the words that begin with a capital: "UVP" for "Union of the Valish People". It is
    /// only an idea for the user, never saved by itself.
    /// </summary>
    /// <param name="name">A long name.</param>
    /// <returns>The letters; "" when there would be only one.</returns>
    public static string InitialsOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string initials = "";
        foreach (string word in name.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries))
        {
            initials += char.IsUpper(word[0]) ? word[0].ToString() : "";
        }

        return initials.Length > 1 ? initials : "";
    }

    /// <summary>Whether people can vote for it in a year.</summary>
    /// <param name="year">The year.</param>
    /// <returns>True from its foundation until its end.</returns>
    public bool ExistsAt(double year)
    {
        return (From == null || From.Value <= year) && (Until == null || year < Until.Value);
    }
}
