// ParliamentLook.cs
//
// WHAT: how the PARLIAMENT VIEW of one function looks (format 1.23): the
// drawing of its seats, one dot per seat, that the project owner asked
// for ("a customisable parliament view, linked to functions having
// several seats, with its own legend and map mode"). Example: the
// "Council of Ten" drawn as a half circle, its seats coloured by each
// member's Faith.
//   - Layout: the shape of the seats: "hemicycle" (a half circle, as in
//     most parliaments), "horseshoe" (three quarters of a circle),
//     "circle" (a round table) or "rows" (straight benches, like a
//     classroom or a court);
//   - Rows: how many rows of seats (0 = chosen by the app for the number
//     of seats);
//   - SeatShape: "round" or "square" dots;
//   - ColourBy: the "parliament mode", what colours the seats, written
//     like a map mode key: "person" (each member's own colour), "lineage"
//     (each member's house), "value:" and a character attribute's ID (each
//     member's value, "value:at-faith"), or "" for the app's choice (the
//     first character attribute shown, else the lineages).
//
// WHY ON THE FUNCTION (subset 1.9) AND NOT IN THE MAP'S LOOK: the look
// belongs to one function ("the Senate is a half circle by party, the
// court is two rows by house"), so it travels with the function when
// states and characters are exported to a friend's map (part S12).
//
// WHY TEXTS AND NOT ENUMS: a newer app may add a layout ("benches facing
// each other"). An older app then keeps the unknown text unchanged when it
// saves (the owner's file rules, CLAUDE.md) and draws a half circle
// meanwhile (ParliamentSeats in subset 1.11).

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// How the parliament view of one function looks (see the file header).
/// Example: <c>ParliamentLook.Default with { Layout = ParliamentLook.RowsLayout, Rows = 3 }</c>.
/// </summary>
public sealed record ParliamentLook
{
    /// <summary>The "half circle" layout (the default).</summary>
    public const string Hemicycle = "hemicycle";

    /// <summary>The "three quarters of a circle" layout.</summary>
    public const string Horseshoe = "horseshoe";

    /// <summary>The "round table" layout.</summary>
    public const string Circle = "circle";

    /// <summary>The "straight benches" layout.</summary>
    public const string RowsLayout = "rows";

    /// <summary>Round seats (the default).</summary>
    public const string RoundSeats = "round";

    /// <summary>Square seats.</summary>
    public const string SquareSeats = "square";

    /// <summary>The "parliament mode" colouring each member in their own colour.</summary>
    public const string ByPerson = "person";

    /// <summary>The "parliament mode" colouring each member by their lineage.</summary>
    public const string ByLineage = "lineage";

    /// <summary>The start of a "parliament mode" colouring by a character attribute; the attribute's ID follows.</summary>
    public const string ByValuePrefix = "value:";

    /// <summary>The most rows a user may ask for.</summary>
    public const int MostRows = 50;

    /// <summary>The look of a function nobody customised: a half circle, rows chosen by the app, round seats, the app's colouring.</summary>
    public static readonly ParliamentLook Default = new ParliamentLook();

    private readonly string layout = Hemicycle;
    private readonly int rows;
    private readonly string seatShape = RoundSeats;
    private readonly string colourBy = "";

    /// <summary>The layout's name, such as "hemicycle" (an unknown name from a newer app is kept as it is).</summary>
    /// <exception cref="ArgumentException">When set to an empty text.</exception>
    public string Layout
    {
        get { return layout; }
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            layout = value.Trim();
        }
    }

    /// <summary>How many rows of seats: 0 lets the app choose, else 1 to <see cref="MostRows"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When set below 0 or above <see cref="MostRows"/>.</exception>
    public int Rows
    {
        get { return rows; }
        init
        {
            if (value < 0 || value > MostRows)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "A parliament has 0 (automatic) to " + MostRows + " rows.");
            }

            rows = value;
        }
    }

    /// <summary>The seats' shape: "round" or "square" (an unknown name from a newer app is kept, drawn round).</summary>
    /// <exception cref="ArgumentException">When set to an empty text.</exception>
    public string SeatShape
    {
        get { return seatShape; }
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            seatShape = value.Trim();
        }
    }

    /// <summary>The "parliament mode": "person", "lineage", "value:&lt;attribute ID&gt;", or "" for the app's choice.</summary>
    /// <exception cref="ArgumentNullException">When set to null.</exception>
    public string ColourBy
    {
        get { return colourBy; }
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            colourBy = value.Trim();
        }
    }

    /// <summary>Fields written by a newer app version inside "parliament", kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>True when nothing differs from <see cref="Default"/> (the file then leaves "parliament" out).</summary>
    public bool IsDefault
    {
        get
        {
            return layout == Hemicycle && rows == 0 && seatShape == RoundSeats && colourBy.Length == 0 && Extras.Count == 0;
        }
    }

    /// <summary>The "parliament mode" key colouring by a character attribute. Example: <c>ByValueOf("at-faith")</c> is "value:at-faith".</summary>
    /// <param name="attributeId">The character attribute's ID.</param>
    /// <returns>The key.</returns>
    public static string ByValueOf(string attributeId)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        return ByValuePrefix + attributeId;
    }

    /// <summary>The character attribute ID in a "value:..." key, or null for another key.</summary>
    /// <param name="key">A "parliament mode" key.</param>
    /// <returns>The ID, or null.</returns>
    public static string? AttributeIdOf(string? key)
    {
        if (key == null || !key.StartsWith(ByValuePrefix, StringComparison.Ordinal) || key.Length == ByValuePrefix.Length)
        {
            return null;
        }

        return key.Substring(ByValuePrefix.Length);
    }
}
