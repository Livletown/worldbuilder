// FunctionsWindowFilter.cs (subset 3.3 Interface)
//
// WHAT: the part of the Functions window ("partial class") that decides
// which holders the table shows, and in which order
// (FunctionsWindowHolders.cs draws them):
//   - Filtered: the holders whose name contains the searched text, and
//     who hold the function at some time between the two years typed;
//   - Sorted: by name, by start (time order) or by end, possibly reversed.
// Kept apart so the table's drawing and its choices each stay short.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Which holders the Functions window's table shows, in which order (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    // The holders that match the name search and the years (an unreadable year is no limit).
    private List<Holding> Filtered(CharacterBook book, List<Holding> all)
    {
        string search = WithoutMarks(searchText).Trim();
        double lowest = CharacterDate.TryReadNumber(fromText, out double? from) && from != null ? from.Value : double.NegativeInfinity;
        double highest = CharacterDate.TryReadNumber(toText, out double? to) && to != null ? to.Value : double.PositiveInfinity;
        List<Holding> kept = new List<Holding>();
        foreach (Holding holding in all)
        {
            Character? holder = book.Find(holding.CharacterId);

            // The name alone counts too: "Charles Karling" finds Charles “The Bold” Karling when his name is typed so.
            bool nameMatches = search.Length == 0
                || WithoutMarks(NameOf(book, holding)).Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || (holder != null && holder.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase));

            // Held from Start (included) to End (excluded), and never after the holder's death
            // (Holding.cs): it meets [lowest, highest] when it starts no later than highest and
            // ends after lowest. A missing number is no limit.
            double start = holding.Start ?? double.NegativeInfinity;
            double end = Math.Min(holding.End ?? double.PositiveInfinity, holder?.Death.Number ?? double.PositiveInfinity);
            bool yearsMatch = start <= highest && end > lowest;
            if (nameMatches && yearsMatch)
            {
                kept.Add(holding);
            }
        }

        return kept;
    }

    // A text without the quotation marks of nicknames, so that they never matter in a search.
    private static string WithoutMarks(string text)
    {
        return text.Replace("\"", "").Replace("“", "").Replace("”", "");
    }

    // The holder's name for sorting by name ("Harold 9" for Harold IX), "" for a person no longer in the map.
    private static string SortNameOf(CharacterBook book, Holding holding)
    {
        Character? holder = book.Find(holding.CharacterId);
        return holder == null ? "" : book.SortNameOf(holder, holding.FunctionId);
    }

    // The holder's whole name in this office, "" for a person no longer in the map.
    private static string NameOf(CharacterBook book, Holding holding)
    {
        Character? holder = book.Find(holding.CharacterId);
        return holder == null ? "" : book.WholeNameOf(holder, holding.FunctionId);
    }

    // The lines in the chosen order; ties keep time order (the list comes in time order).
    private List<Holding> Sorted(CharacterBook book, List<Holding> holdings)
    {
        List<Holding> timeOrder = new List<Holding>(holdings);
        List<Holding> sorted = new List<Holding>(holdings);
        sorted.Sort((a, b) =>
        {
            int compared = order switch
            {
                HolderOrder.Name => ObjectListing.CompareNames(SortNameOf(book, a), SortNameOf(book, b)),
                HolderOrder.End => (a.End ?? double.PositiveInfinity).CompareTo(b.End ?? double.PositiveInfinity),
                _ => 0,  // Start: the list already comes in time order
            };
            return compared != 0 ? compared : timeOrder.IndexOf(a).CompareTo(timeOrder.IndexOf(b));
        });
        if (reversed)
        {
            sorted.Reverse();
        }

        return sorted;
    }
}
