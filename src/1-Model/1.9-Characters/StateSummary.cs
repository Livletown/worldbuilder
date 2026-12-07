// StateSummary.cs
//
// WHAT: what the STATE PANEL (the card floating in the map's top-right
// corner, 0.39.0) says about one state at one number on the history's
// scale. Example, for Burgundy in 1100:
//     Burgundy                       (its name, colour and flag come from elsewhere)
//     Substates: 2   Leagues: Northern League
//     Ruler: Duke of Burgundy
//       Philip "the Bold", alive, 38, since 1090, House Valois,
//       married to Margaret
//       Faith: Catholic                (a ruler attribute the user chose)
//     Political system: Monarchy       (a state attribute the user chose)
//     Council of Ten: 8 of 10 seats    (functions of several seats, 0.42.0:
//                                       each opens its parliament view)
// The attributes shown are those whose IDs the map's look lists
// (MapLook.StatePanelAttributes, subset 1.8): state attributes and
// character attributes in one list, since their IDs never collide.
//
// WHY HERE (subset 1.9) AND NOT IN THE WINDOW: everything it reads lives in
// the book of characters (functions, holdings, lineages, marriages, state
// attributes) or in the States attribute (1.3); keeping the reading here
// lets tests check it without a window, as for the map modes. The window
// (3.3, StatePanel.cs) only draws the result.
//
// WHICH STATE (inferred, written in the version report): the state of the
// first selected province, on the level of the States map mode shown (the
// same state the map draws for it there, StateShownOnLevel); on the
// "Rulers", "Rulers' lineages" and "Rulers' <attribute>" modes the top
// state's, whose ruler colours the province there (FunctionMapModes); on
// any other map mode the province's own state. See StateFor.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>One "name: value" line of the state panel, with the value's colour when it has one.</summary>
/// <param name="AttributeId">The attribute's ID.</param>
/// <param name="Name">The attribute's name, such as "Political system".</param>
/// <param name="Value">The value in words, such as "Monarchy", or "(none)".</param>
/// <param name="Colour">The value's colour (a category's choice, a number on its scale), or null.</param>
public sealed record SummaryLine(string AttributeId, string Name, string Value, MapColour? Colour);

/// <summary>One holder of a state's head-of-state function, as the state panel shows them.</summary>
/// <param name="CharacterId">The character's ID.</param>
/// <param name="Name">The name to show.</param>
/// <param name="Colour">The character's own colour (CharacterColours), for the round badge.</param>
/// <param name="LifeInWords">"alive, 38", "dead (aged 60)", ... (LifeSpan.InWords).</param>
/// <param name="Since">The number the holding started at, or null when it holds from the start.</param>
/// <param name="LineageId">The character's lineage ID, or null.</param>
/// <param name="LineageName">"House Valois", or null.</param>
/// <param name="LineageColour">The lineage's colour, or null.</param>
/// <param name="Spouses">The names of the spouses at that number (married, not divorced, alive).</param>
/// <param name="Lines">The character attributes the user chose, in the order of the book.</param>
public sealed record RulerSummary(string CharacterId, string Name, MapColour Colour, string LifeInWords, double? Since,
    string? LineageId, string? LineageName, MapColour? LineageColour, IReadOnlyList<string> Spouses, IReadOnlyList<SummaryLine> Lines);

/// <summary>One function of several seats of a state, as the state panel lists it (0.42.0: it opens the parliament view).</summary>
/// <param name="FunctionId">The function's ID.</param>
/// <param name="Name">The name to show, such as "Council of Ten".</param>
/// <param name="Seats">Its number of seats.</param>
/// <param name="Filled">How many are held at the number.</param>
public sealed record AssemblySummary(string FunctionId, string Name, int Seats, int Filled);

/// <summary>What the state panel says about one state (see the file header).</summary>
public sealed class StateSummary
{
    /// <summary>Most rulers shown (co-rulers beyond it are counted in <see cref="MoreRulers"/>).</summary>
    public const int MostRulers = 3;

    private StateSummary(PoliticalState state)
    {
        State = state;
    }

    /// <summary>The state.</summary>
    public PoliticalState State { get; }

    /// <summary>The name of its head-of-state function, such as "King of Runios", or null when it has none.</summary>
    public string? HeadFunctionName { get; private set; }

    /// <summary>The holders of the head-of-state function at the number (at most <see cref="MostRulers"/>).</summary>
    public IReadOnlyList<RulerSummary> Rulers { get; private set; } = new List<RulerSummary>();

    /// <summary>How many more co-rulers there are beyond the ones in <see cref="Rulers"/>.</summary>
    public int MoreRulers { get; private set; }

    /// <summary>The number of states directly under it.</summary>
    public int SubstateCount { get; private set; }

    /// <summary>The names of the leagues it is a member of at the number.</summary>
    public IReadOnlyList<string> Leagues { get; private set; } = new List<string>();

    /// <summary>The state attributes the user chose, in the order of the book.</summary>
    public IReadOnlyList<SummaryLine> Lines { get; private set; } = new List<SummaryLine>();

    /// <summary>
    /// The state's functions of several seats (a council, a senate), in the
    /// order of the book, each opening its parliament view (0.42.0). The
    /// head-of-state function is listed too when it has several seats.
    /// </summary>
    public IReadOnlyList<AssemblySummary> Assemblies { get; private set; } = new List<AssemblySummary>();

    /// <summary>
    /// The state the panel shows for a province (see the file header).
    /// Example: Dijon (a substate of Burgundy, a vassal of France) on the
    /// "top states" mode gives France's ID (Burgundy, a vassal drawn in its
    /// own colour, stops there: then Burgundy's); on the rulers' modes the
    /// top state's too; on any other mode, Dijon's.
    /// </summary>
    /// <param name="states">The States attribute.</param>
    /// <param name="ownStateId">The province's own state's ID, or null when it has none.</param>
    /// <param name="shownLevelKey">The level key of the map mode shown ("depth-1", "state-value:1:at-7", ...), or null.</param>
    /// <returns>The state's ID, or null when the province has no known state.</returns>
    public static string? StateFor(AttributeDefinition states, string? ownStateId, string? shownLevelKey)
    {
        ArgumentNullException.ThrowIfNull(states);
        if (ownStateId == null || states.FindState(ownStateId) == null)
        {
            return null;
        }

        int level;
        bool onLevel = StateLevels.TryReadLevel(shownLevelKey, out level)
            || FunctionMapModes.TryReadStateValueKey(shownLevelKey, out _, out level);
        if (IsRulersMode(shownLevelKey))
        {
            // The rulers' modes colour each province by its top state's ruler.
            onLevel = true;
            level = 0;
        }

        if (!onLevel)
        {
            return ownStateId;
        }

        PoliticalState? shown = states.StateShownOnLevel(ownStateId, level);
        return shown == null ? ownStateId : shown.Id;
    }

    // True for "Rulers", "Rulers' lineages" and "Rulers' <attribute>".
    private static bool IsRulersMode(string? key)
    {
        return key == FunctionMapModes.RulersKey || key == FunctionMapModes.RulersLineageKey || FunctionMapModes.IsRulerValueKey(key);
    }

    /// <summary>
    /// Reads what the panel says about a state at a number.
    /// Example: <c>StateSummary.Make(states, "st-burgundy", book, 1100, look.StatePanelAttributes)</c>.
    /// </summary>
    /// <param name="states">The States attribute (as it is at the date shown).</param>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="book">The book of characters.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <param name="chosenIds">The IDs of the attributes the user chose to show (state and character attributes).</param>
    /// <returns>The summary, or null when the state does not exist.</returns>
    public static StateSummary? Make(AttributeDefinition states, string stateId, CharacterBook book, double at, IReadOnlyCollection<string> chosenIds)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(stateId);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(chosenIds);
        PoliticalState? state = states.FindState(stateId);
        if (state == null)
        {
            return null;
        }

        HashSet<string> chosen = new HashSet<string>(chosenIds, StringComparer.Ordinal);
        StateSummary summary = new StateSummary(state);
        summary.SubstateCount = states.StatesDirectlyUnder(stateId).Count;
        summary.Leagues = LeagueNames(book, stateId, at);
        summary.Lines = StateLines(book, stateId, at, chosen);
        summary.Assemblies = AssembliesOf(book, stateId, at);
        StateFunction? head = book.HeadOf(stateId);
        if (head != null)
        {
            summary.HeadFunctionName = head.ShownName;
            List<Character> holders = book.HoldersAt(head.Id, at);
            List<RulerSummary> rulers = new List<RulerSummary>();
            for (int i = 0; i < holders.Count && i < MostRulers; i++)
            {
                rulers.Add(RulerSummaries.Make(holders[i], head.Id, book, at, chosen));
            }

            summary.Rulers = rulers;
            summary.MoreRulers = holders.Count - rulers.Count;
        }

        return summary;
    }

    // The functions of several seats, with how many seats are held at the number.
    private static List<AssemblySummary> AssembliesOf(CharacterBook book, string stateId, double at)
    {
        List<AssemblySummary> assemblies = new List<AssemblySummary>();
        foreach (StateFunction function in book.FunctionsOf(stateId))
        {
            if (function.Seats > 1)
            {
                assemblies.Add(new AssemblySummary(function.Id, function.ShownName, function.Seats, book.HoldersAt(function.Id, at).Count));
            }
        }

        return assemblies;
    }

    // The names of the leagues the state belongs to at the number.
    private static List<string> LeagueNames(CharacterBook book, string stateId, double at)
    {
        List<string> names = new List<string>();
        foreach (League league in book.LeaguesOf(stateId))
        {
            if (league.HasMemberAt(stateId, at))
            {
                names.Add(league.Name.Length > 0 ? league.Name : "(no name)");
            }
        }

        return names;
    }

    // One line per chosen state attribute, in the order of the book.
    private static List<SummaryLine> StateLines(CharacterBook book, string stateId, double at, HashSet<string> chosen)
    {
        List<SummaryLine> lines = new List<SummaryLine>();
        foreach (AttributeDefinition attribute in book.StateAttributes)
        {
            if (chosen.Contains(attribute.Id))
            {
                lines.Add(LineOf(attribute, book.StateValueAt(stateId, attribute.Id, at)));
            }
        }

        return lines;
    }

    /// <summary>The line of one attribute and its value (the value's words and colour).</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value, or null for none.</param>
    /// <returns>The line.</returns>
    public static SummaryLine LineOf(AttributeDefinition attribute, AttributeValue? value)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
        MapColour? colour = value == null || attribute.Kind == AttributeKind.Text ? null : AttributeColours.ColourOf(attribute, value);
        return new SummaryLine(attribute.Id, name, AttributeColours.Describe(attribute, value), colour);
    }
}
