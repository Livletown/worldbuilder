// HistoryNotes.cs
//
// WHAT: the history texts of one map (format 1.25): one RichText per
// history date, found by the date's ID, and one for "before the first
// date" (the starting values' time), found by BeforeFirstDate.
//
// WHY BY THE DATE'S ID: a date's label and number may be changed later
// ("Year 1066" becomes "Year 1067"); its ID never changes, so the text
// stays with its date. The order of the texts is the order of the dates
// (subset 1.4), which this class does not need to know.
//
// TEXTS OF DATES THAT NO LONGER EXIST are kept (subset README): Ctrl+Z
// on a deleted date, or a friend's older app, may bring the date back.
//
// Never changed in place: With gives a new object, and undo keeps the old.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// The history texts of a map, one per date (see the file header).
/// Example: <c>HistoryNotes.Empty.With("dt-1", new RichText("A dry year."))</c>.
/// </summary>
public sealed class HistoryNotes
{
    /// <summary>
    /// The key of the text "before the first date". Date IDs always start
    /// with "dt-" (StableIds), so this key can never be a date's ID.
    /// </summary>
    public const string BeforeFirstDate = "start";

    /// <summary>No texts at all.</summary>
    public static readonly HistoryNotes Empty = new HistoryNotes(new SortedDictionary<string, RichText>(StringComparer.Ordinal));

    // The texts by key, sorted by key so that files are always written in
    // the same order (same map, same file, on every computer).
    private readonly SortedDictionary<string, RichText> notes;

    private HistoryNotes(SortedDictionary<string, RichText> notes)
    {
        this.notes = notes;
    }

    /// <summary>Creates the texts from pairs of key and text; texts that hold nothing (no letters, no field of a newer app) are left out.</summary>
    /// <param name="notes">Pairs of a key (a date ID or <see cref="BeforeFirstDate"/>) and its text; a key given twice keeps the last.</param>
    /// <returns>The texts.</returns>
    public static HistoryNotes From(IEnumerable<KeyValuePair<string, RichText>> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        SortedDictionary<string, RichText> copy = new SortedDictionary<string, RichText>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, RichText> pair in notes)
        {
            ArgumentException.ThrowIfNullOrEmpty(pair.Key);
            ArgumentNullException.ThrowIfNull(pair.Value);
            if (pair.Value.HoldsNothing)
            {
                copy.Remove(pair.Key);
            }
            else
            {
                copy[pair.Key] = pair.Value;
            }
        }

        return new HistoryNotes(copy);
    }

    /// <summary>How many texts there are (texts that hold nothing are never kept).</summary>
    public int Count => notes.Count;

    /// <summary>Every text with its key, sorted by key (not by date: subset 1.4 knows the dates' order).</summary>
    public IReadOnlyList<KeyValuePair<string, RichText>> All => new List<KeyValuePair<string, RichText>>(notes);

    /// <summary>The text of a date.</summary>
    /// <param name="key">A date's ID, or <see cref="BeforeFirstDate"/>.</param>
    /// <returns>Its text; the empty text when it has none.</returns>
    public RichText Find(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return notes.TryGetValue(key, out RichText? text) ? text : RichText.Empty;
    }

    /// <summary>A copy where one date has another text (a text that holds nothing, such as RichText.Empty, removes the date's text).</summary>
    /// <param name="key">A date's ID, or <see cref="BeforeFirstDate"/>.</param>
    /// <param name="text">The new text.</param>
    /// <returns>The changed texts.</returns>
    public HistoryNotes With(string key, RichText text)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(text);
        SortedDictionary<string, RichText> copy = new SortedDictionary<string, RichText>(notes, StringComparer.Ordinal);
        if (text.HoldsNothing)
        {
            copy.Remove(key);
        }
        else
        {
            copy[key] = text;
        }

        return new HistoryNotes(copy);
    }

    /// <summary>The key of the text shown with a date.</summary>
    /// <param name="dateId">A date's ID, or null for the starting values (before the first date).</param>
    /// <returns>The date's ID, or <see cref="BeforeFirstDate"/>.</returns>
    public static string KeyOf(string? dateId)
    {
        return dateId ?? BeforeFirstDate;
    }
}
