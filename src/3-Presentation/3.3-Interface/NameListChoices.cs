// NameListChoices.cs (subset 3.3 Interface)
//
// WHAT: the items of the drop-down lists where a lineage or a value of a
// category attribute is given a list of names (format 1.17): "(no list)",
// then every list of this computer, and, when the map names a list that
// is not on this computer, that name marked "(not on this computer)", so
// it is kept unless the user picks another one (spec 5.3: a map opened
// where the list is missing still works).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Items of the "Name list" drop-down lists (see the file header).</summary>
public static class NameListChoices
{
    /// <summary>One item: the list's name ("" for none) and the words shown.</summary>
    /// <param name="ListName">The list's name, or "" for "no list".</param>
    /// <param name="Words">What the drop-down list shows.</param>
    public sealed record Item(string ListName, string Words)
    {
        /// <summary>The words shown (Avalonia shows an item's ToString()).</summary>
        /// <returns>The words.</returns>
        public override string ToString()
        {
            return Words;
        }
    }

    /// <summary>The items: no list, the lists of this computer, and the current one if missing.</summary>
    /// <param name="listNames">The lists of this computer, in order.</param>
    /// <param name="current">The list named now ("" for none).</param>
    /// <param name="noListWords">The words of the first item, which names no list.</param>
    /// <returns>The items, the one that names no list first.</returns>
    public static List<Item> Items(IEnumerable<string> listNames, string current, string noListWords = "(no list)")
    {
        List<Item> items = new List<Item> { new Item("", noListWords) };
        bool found = current.Length == 0;
        foreach (string name in listNames)
        {
            items.Add(new Item(name, name));
            found = found || string.Equals(name, current, StringComparison.OrdinalIgnoreCase);
        }

        if (!found)
        {
            items.Add(new Item(current, current + " (not on this computer)"));
        }

        return items;
    }

    /// <summary>The position of the list named now in the items (0, "no list", when not found).</summary>
    /// <param name="items">The items from Items.</param>
    /// <param name="current">The list named now.</param>
    /// <returns>The index.</returns>
    public static int IndexOf(List<Item> items, string current)
    {
        int index = items.FindIndex(item => string.Equals(item.ListName, current, StringComparison.OrdinalIgnoreCase));
        return Math.Max(0, index);
    }

    /// <summary>The list's name of a selected item ("" for none or nothing selected).</summary>
    /// <param name="selected">The drop-down list's selected item.</param>
    /// <returns>The name.</returns>
    public static string ListOf(object? selected)
    {
        return selected is Item item ? item.ListName : "";
    }
}
