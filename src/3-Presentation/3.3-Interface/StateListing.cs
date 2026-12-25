// StateListing.cs (subset 3.3 Interface)
//
// WHAT: the states of a States attribute (format 1.12) as the lists show
// them: one row per state, with the state it lies under at the date shown
// and the kind of that link ("under France (vassal)"), the short list of
// the side panel, and how a state's place is told in words
// ("Dijon, a substate of Burgundy, a vassal of France").
//
// WHY THE GROUP ROWS ARE REUSED: a state list looks and works like a group
// list (star, colour, name, search, sort, favourites, last used, hidden),
// and the project owner plans as many states as groups (thousands). So the
// rows are GroupRows, and the searchable list is the same control
// (ObjectBrowser, subset 3.5) with the same rules (GroupListing.cs). Only where the
// rows come from differs. No window here, so the rules can be tested.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One line of a state's link history: its date (null for the start) and its words.</summary>
/// <param name="DateId">The date the link starts at, or null for the start.</param>
/// <param name="Text">The words, such as "From Year 1477: substate of France".</param>
public sealed record StateLinkLine(string? DateId, string Text);

/// <summary>The states of a States attribute as the lists show them (see the file header).</summary>
public static class StateListing
{
    /// <summary>One row per state, in the order they were made; "LargerName" holds its upper state and link kind.</summary>
    /// <param name="attribute">A States attribute, as it is at the date shown.</param>
    /// <returns>The rows.</returns>
    public static List<GroupRow> RowsOf(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        List<GroupRow> rows = new List<GroupRow>();
        for (int i = 0; i < attribute.States.Count; i++)
        {
            PoliticalState state = attribute.States[i];
            rows.Add(new GroupRow(state.Id, state.Name, state.Colour.ToHex(), UpperText(attribute, state), state.Favourite, state.LastUsed, i,
                TagList.ToText(state.Tags), state.Hidden));
        }

        return rows;
    }

    /// <summary>The rows matching a search, in an order (the same rules as groups, GroupListing.Arrange).</summary>
    /// <param name="rows">The rows from <see cref="RowsOf"/>.</param>
    /// <param name="search">The text typed (may be empty).</param>
    /// <param name="order">The order chosen.</param>
    /// <returns>The rows kept, favourites first.</returns>
    public static List<GroupRow> Arrange(IEnumerable<GroupRow> rows, string search, GroupOrder order)
    {
        return GroupListing.Arrange(rows, search, order);
    }

    /// <summary>The side panel's short list: favourites, recently used and the current state (or all of a few).</summary>
    /// <param name="attribute">A States attribute.</param>
    /// <param name="currentId">The state shown now (always in the list), or null.</param>
    /// <param name="showHidden">True to keep hidden states (View > Show hidden).</param>
    /// <returns>The rows, each once; "(none)" is not in it.</returns>
    public static List<GroupRow> ShortList(AttributeDefinition attribute, string? currentId, bool showHidden)
    {
        List<GroupRow> rows = RowsOf(attribute);
        if (!showHidden)
        {
            rows = GroupListing.WithoutHidden(rows, currentId);
        }

        return GroupListing.ShortListOf(rows, currentId);
    }

    /// <summary>
    /// Where a state lies, in words, from the state up to its top state.
    /// Example: "Dijon, a substate of Burgundy, a vassal of France".
    /// </summary>
    /// <param name="attribute">A States attribute, as it is at the date shown.</param>
    /// <param name="stateId">The state.</param>
    /// <returns>The words; empty when there is no such state.</returns>
    public static string PlaceInWords(AttributeDefinition attribute, string stateId)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        ArgumentNullException.ThrowIfNull(stateId);
        List<PoliticalState> chain = attribute.UpperChain(stateId);
        List<string> parts = new List<string>();
        for (int i = 0; i < chain.Count; i++)
        {
            string name = NameOf(chain[i]);
            if (i == 0)
            {
                parts.Add(name);
                continue;
            }

            LinkKind? kind = chain[i - 1].KindId == null ? null : attribute.FindLinkKind(chain[i - 1].KindId!);
            string kindName = kind == null || kind.Name.Length == 0 ? "part" : kind.Name.ToLowerInvariant();
            parts.Add(ArticleFor(kindName) + " " + kindName + " of " + name);
        }

        return string.Join(", ", parts);
    }

    /// <summary>
    /// A state's links through history, one line each: the start first,
    /// then each dated change in date order. Example:
    /// "At the start: vassal of France", "From Year 1477: substate of France".
    /// </summary>
    /// <param name="stored">The stored States attribute (with its dated changes, not the one at a date).</param>
    /// <param name="timeline">The map's dates.</param>
    /// <param name="stateId">The state.</param>
    /// <returns>The lines; empty when there is no such state.</returns>
    public static List<StateLinkLine> LinkHistory(AttributeDefinition stored, Timeline timeline, string stateId)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(timeline);
        List<StateLinkLine> lines = new List<StateLinkLine>();
        PoliticalState? state = stored.FindState(stateId);
        if (state == null)
        {
            return lines;
        }

        lines.Add(new StateLinkLine(null, "At the start: " + LinkInWords(stored, state.UpperId, state.KindId)));
        List<KeyValuePair<HistoryDate, StateLinkChange>> dated = new List<KeyValuePair<HistoryDate, StateLinkChange>>();
        foreach (StateLinkChange change in state.LinkChanges)
        {
            HistoryDate? date = timeline.Find(change.DateId);
            if (date != null)
            {
                dated.Add(new KeyValuePair<HistoryDate, StateLinkChange>(date, change));
            }
        }

        dated.Sort((first, second) => first.Key.Order.CompareTo(second.Key.Order));
        foreach (KeyValuePair<HistoryDate, StateLinkChange> entry in dated)
        {
            lines.Add(new StateLinkLine(entry.Key.Id, "From " + entry.Key.Label + ": " + LinkInWords(stored, entry.Value.UpperId, entry.Value.KindId)));
        }

        return lines;
    }

    // "vassal of France", or "under no state (independent)".
    private static string LinkInWords(AttributeDefinition attribute, string? upperId, string? kindId)
    {
        PoliticalState? upper = upperId == null ? null : attribute.FindState(upperId);
        if (upper == null)
        {
            return "under no state (independent)";
        }

        LinkKind? kind = kindId == null ? null : attribute.FindLinkKind(kindId);
        string kindName = kind == null || kind.Name.Length == 0 ? "part" : kind.Name.ToLowerInvariant();
        return kindName + " of " + NameOf(upper);
    }

    /// <summary>A state's name, or a placeholder for an empty one.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The name to show.</returns>
    public static string NameOf(PoliticalState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Name.Length > 0 ? state.Name : "(a state without a name)";
    }

    // "France (vassal)" for a state under France as a vassal; empty for a top state.
    private static string UpperText(AttributeDefinition attribute, PoliticalState state)
    {
        PoliticalState? upper = state.UpperId == null ? null : attribute.FindState(state.UpperId);
        if (upper == null)
        {
            return "";
        }

        LinkKind? kind = state.KindId == null ? null : attribute.FindLinkKind(state.KindId);
        return kind == null || kind.Name.Length == 0 ? NameOf(upper) : NameOf(upper) + " (" + kind.Name + ")";
    }

    // "an" before a vowel, "a" otherwise: good enough for English kind names
    // ("an ally", "a vassal"); a name such as "union" reads "an union", a
    // small price for not needing a dictionary.
    private static string ArticleFor(string word)
    {
        return word.Length > 0 && "aeiou".IndexOf(word[0]) >= 0 ? "an" : "a";
    }
}
