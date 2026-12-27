// RelationMapModes.cs
//
// WHAT: another part of the FunctionMapModes class ("partial class"): the
// RELATIONS map mode (format 1.19, spec 2.5: "select a state, its
// partners are coloured by relation kind"). One mode per States attribute,
// listed last, once a relation or a league names one of its states:
//   - the chosen state ("focus") is drawn in FocusColour;
//   - each partner at the number looked at is drawn in the colour of the
//     kind of the tie (alliance blue, war red...); a partner tied in two
//     ways (an alliance and a personal union) shows both, as stripes;
//   - every other province is grey.
// Which state is chosen is part of the mode's key, so the colours, the
// legend, the status line and exported pictures all follow from the key
// alone: "relations" (nobody chosen yet: all grey) or "relations:" and
// the state's ID. The window (subset 3.3) puts the chosen state in the
// key; the list of modes holds the plain "relations".
//
// WHICH STATE OF A PROVINCE COUNTS (inferred, the owner can change it):
// from the province's own state upward, the first state that is the
// chosen state or one of its partners. So when the kingdom of Runios is
// allied with Westmarch, the duchies inside Westmarch are drawn as allies
// too, unless a duchy has a tie of its own with Runios.
//
// ITEM KEYS (to tell legend lines and named regions apart): "rf:" and the
// chosen state's ID; "rl:", the partner's ID, ":" and the ID of the kind
// (a relation between two) or of the league. Legend lines then read
// "Westmarch: Alliance" and "Estval: Northern League (Alliance)", and the
// names written on the map are the partners' names.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The relations map mode (see the file header).</summary>
public static partial class FunctionMapModes
{
    /// <summary>The key of the relations map mode when no state is chosen yet.</summary>
    public const string RelationsKey = "relations";

    /// <summary>The start of the key of the relations map mode of a chosen state; the state's ID follows.</summary>
    public const string RelationsPrefix = "relations:";

    /// <summary>The start of the item of the chosen state; its ID follows.</summary>
    public const string FocusItemPrefix = "rf:";

    /// <summary>The start of the item of a partner; "partner ID:kind or league ID" follows.</summary>
    public const string PartnerItemPrefix = "rl:";

    /// <summary>The colour of the chosen state on the relations map mode: a light gold, unlike the usual kind colours.</summary>
    public static readonly MapColour FocusColour = new MapColour(255, 213, 79);

    /// <summary>True when a level key is the relations map mode, with or without a chosen state.</summary>
    /// <param name="key">A level key, or null.</param>
    /// <returns>True for "relations" and "relations:...".</returns>
    public static bool IsRelationsKey(string? key)
    {
        return key == RelationsKey || (key != null && key.StartsWith(RelationsPrefix, StringComparison.Ordinal));
    }

    /// <summary>The key of the relations map mode of a chosen state.</summary>
    /// <param name="stateId">The chosen state's ID, or null for "nobody chosen yet".</param>
    /// <returns>"relations:st-..." or "relations".</returns>
    public static string RelationsKeyOf(string? stateId)
    {
        return stateId == null || stateId.Length == 0 ? RelationsKey : RelationsPrefix + stateId;
    }

    /// <summary>The state chosen in a relations key.</summary>
    /// <param name="key">A level key, or null.</param>
    /// <returns>The state's ID, or null (no state chosen, or not a relations key).</returns>
    public static string? FocusOf(string? key)
    {
        if (key == null || !key.StartsWith(RelationsPrefix, StringComparison.Ordinal) || key.Length == RelationsPrefix.Length)
        {
            return null;
        }

        return key.Substring(RelationsPrefix.Length);
    }

    /// <summary>
    /// The state to choose when a province is clicked on the relations map
    /// mode: from the province's own state upward, the first that has a tie
    /// at the number; when none has one, the province's top state.
    /// Example: a click on a duchy of Runios, where only the kingdom has
    /// allies, chooses the kingdom.
    /// </summary>
    /// <param name="states">The States attribute (at the date shown).</param>
    /// <param name="ownStateId">The clicked province's own state, or null.</param>
    /// <param name="book">The relations.</param>
    /// <param name="at">The number looked at.</param>
    /// <returns>The state's ID, or null when the province lies in no state.</returns>
    public static string? FocusForClick(AttributeDefinition states, string? ownStateId, CharacterBook book, double at)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(book);
        if (ownStateId == null || states.FindState(ownStateId) == null)
        {
            return null;
        }

        List<PoliticalState> chain = states.UpperChain(ownStateId);
        foreach (PoliticalState state in chain)
        {
            if (book.TiesAt(state.Id, at).Count > 0)
            {
                return state.Id;
            }
        }

        return chain[chain.Count - 1].Id;
    }

    /// <summary>
    /// The name a partner's or the chosen state's item stands for: the
    /// state's name. Used for the names written on the map.
    /// </summary>
    /// <param name="itemKey">An item key ("rf:..." or "rl:...").</param>
    /// <param name="states">The States attribute.</param>
    /// <param name="form">Its short or its long name.</param>
    /// <returns>The state's name, or null when the key is not a relations item.</returns>
    public static string? RelationItemStateName(string itemKey, AttributeDefinition states, StateNameForm form)
    {
        ArgumentNullException.ThrowIfNull(itemKey);
        ArgumentNullException.ThrowIfNull(states);
        string? stateId = null;
        if (itemKey.StartsWith(FocusItemPrefix, StringComparison.Ordinal))
        {
            stateId = itemKey.Substring(FocusItemPrefix.Length);
        }
        else if (itemKey.StartsWith(PartnerItemPrefix, StringComparison.Ordinal))
        {
            string rest = itemKey.Substring(PartnerItemPrefix.Length);
            int colon = rest.IndexOf(':', StringComparison.Ordinal);
            stateId = colon < 0 ? rest : rest.Substring(0, colon);
        }

        return stateId == null ? null : StateNameOf(states, stateId, form);
    }

    // The relations mode is listed under a States attribute once a relation
    // or a league member names one of ITS states (a map can have several
    // States attributes; the others would show only grey).
    private static bool HasRelationsMode(AttributeDefinition states, CharacterBook book)
    {
        foreach (StateRelation relation in book.Relations)
        {
            if (states.FindState(relation.FirstStateId) != null || states.FindState(relation.SecondStateId) != null)
            {
                return true;
            }
        }

        foreach (League league in book.Leagues)
        {
            foreach (LeagueMember member in league.Members)
            {
                if (states.FindState(member.StateId) != null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // "relations of Runios", or "relations (click a state)" when nobody is chosen.
    private static string RelationsNameOf(AttributeDefinition? states, string key)
    {
        string? focus = FocusOf(key);
        if (focus == null)
        {
            return "relations (click a state)";
        }

        return "relations of " + (states == null ? "a state" : StateNameOf(states, focus));
    }

    // What a province shows: the chosen state, its partner's ties, or nothing (grey).
    private static List<(string Key, MapColour Colour, string Label)> RelationMeaningOf(AttributeDefinition states, string? ownStateId,
        CharacterBook book, string key, double at)
    {
        List<(string, MapColour, string)> items = new List<(string, MapColour, string)>();
        string? focus = FocusOf(key);
        if (focus == null || ownStateId == null)
        {
            return items;
        }

        List<RelationTie> ties = book.TiesAt(focus, at);
        foreach (PoliticalState state in states.UpperChain(ownStateId))
        {
            if (state.Id == focus)
            {
                items.Add((FocusItemPrefix + focus, FocusColour, StateNameOf(states, focus) + " (the chosen state)"));
                return items;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (RelationTie tie in ties)
            {
                if (tie.PartnerStateId != state.Id)
                {
                    continue;
                }

                string source = tie.League == null ? tie.Kind.Id : tie.League.Id;
                if (seen.Add(source))
                {
                    items.Add((PartnerItemPrefix + state.Id + ":" + source, tie.Kind.Colour, StateNameOf(states, state.Id) + ": " + TieInWords(tie)));
                }
            }

            if (items.Count > 0)
            {
                return items;
            }
        }

        return items;
    }

    /// <summary>
    /// The state the relations mode colours a province by: the nearest state,
    /// from the province's own up, that is the chosen state or tied to it.
    /// </summary>
    /// <param name="chain">The province's own state and those above it (UpperChain).</param>
    /// <param name="book">The relations and leagues.</param>
    /// <param name="key">The mode's key, naming the chosen state.</param>
    /// <param name="at">The number looked at.</param>
    /// <returns>The state, or null when the province is grey or no state is chosen.</returns>
    public static PoliticalState? RelationStateShown(IReadOnlyList<PoliticalState> chain, CharacterBook book, string key, double at)
    {
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentNullException.ThrowIfNull(book);
        string? focus = FocusOf(key);
        if (focus == null)
        {
            return null;
        }

        List<RelationTie> ties = book.TiesAt(focus, at);
        foreach (PoliticalState state in chain)
        {
            if (state.Id == focus || ties.Exists(tie => tie.PartnerStateId == state.Id))
            {
                return state;
            }
        }

        return null;
    }

    // The status line: "Westmarch: Alliance", "Runios (the chosen state)", "no relation".
    private static string RelationInWords(AttributeDefinition states, string? ownStateId, CharacterBook book, string key, double at)
    {
        if (FocusOf(key) == null)
        {
            return "click a province to choose its state";
        }

        List<(string Key, MapColour Colour, string Label)> items = RelationMeaningOf(states, ownStateId, book, key, at);
        if (items.Count == 0)
        {
            return "no relation";
        }

        List<string> labels = items.ConvertAll(item => item.Label);
        return string.Join("; ", labels);
    }

    // "Alliance", or "Northern League (Alliance)" for a tie through a league.
    private static string TieInWords(RelationTie tie)
    {
        return tie.League == null ? tie.Kind.ShownName : tie.League.ShownName + " (" + tie.Kind.ShownName + ")";
    }

    // A state's name for labels: its name, "(no name)", or "(unknown state)" when it is not in this States attribute.
    private static string StateNameOf(AttributeDefinition states, string stateId, StateNameForm form = StateNameForm.Short)
    {
        PoliticalState? state = states.FindState(stateId);
        if (state == null)
        {
            return "(unknown state)";
        }

        string name = state.NameIn(form);
        return name.Length > 0 ? name : "(no name)";
    }
}
