// NumberTable.cs
//
// WHAT: a grid of numbers saved with an election system: a number under a key
// made of one, two or three IDs. Example: the chance that a Catholic becomes
// a Protestant stands under "|tv-catholic|tv-protestant". A key that is not
// there counts as 0.
//
// WHY NOT A TABLE WITH ROWS AND COLUMNS: values and parties come and go while
// the user works. With keys, adding one changes nothing, and removing one
// only drops the keys that name it (Without).
//
// A table is never changed: With and Without give a new one. The two share
// most of their memory (ImmutableSortedDictionary), so undo steps stay small.
// The keys are sorted, so the same table is always written the same way.
//
// ONE KIND OF TABLE KEEPS ITS ZEROS (EmptyWithZeros): the settings written for one
// year (DatedSettings.cs). There, "0 from 1950 on" is not the same as "nothing is
// written for 1950".

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Worldbuilder.Model.Elections;

/// <summary>
/// Numbers under keys made of IDs (see the file header).
/// Example: <c>NumberTable.Empty.With(NumberTable.Key("pa-1", "tv-2"), 3)</c>.
/// </summary>
public sealed class NumberTable
{
    /// <summary>A table with nothing in it: every number is 0.</summary>
    public static readonly NumberTable Empty = new NumberTable(ImmutableSortedDictionary.Create<string, double>(StringComparer.Ordinal), false);

    /// <summary>The same, for a table where 0 is written like any other number (see the file header).</summary>
    public static readonly NumberTable EmptyWithZeros = new NumberTable(Empty.numbers, true);

    // Between the IDs of a key. No ID made by the app contains it.
    private const char Separator = '|';

    private readonly ImmutableSortedDictionary<string, double> numbers;

    private readonly bool keepsZeros;

    private NumberTable(ImmutableSortedDictionary<string, double> numbers, bool keepsZeros)
    {
        this.numbers = numbers;
        this.keepsZeros = keepsZeros;
    }

    /// <summary>The keys and their numbers, in the order of the keys. Numbers that are 0 are not there, unless the table keeps them.</summary>
    public IReadOnlyDictionary<string, double> All
    {
        get { return numbers; }
    }

    /// <summary>Makes a key. Example: <c>Key("a", "b")</c> is "a|b". An empty part means "whoever it is".</summary>
    /// <param name="parts">The IDs, in the order the table asks for.</param>
    /// <returns>The key.</returns>
    public static string Key(params string[] parts)
    {
        return string.Join(Separator, parts);
    }

    /// <summary>The number under a key.</summary>
    /// <param name="key">A key made by <see cref="Key"/>.</param>
    /// <returns>The number, or 0 when none is written.</returns>
    public double Of(string key)
    {
        return numbers.TryGetValue(key, out double number) ? number : 0;
    }

    /// <summary>Whether a number is written under a key.</summary>
    /// <param name="key">A key made by <see cref="Key"/>.</param>
    /// <returns>True when it is.</returns>
    public bool Has(string key)
    {
        return numbers.ContainsKey(key);
    }

    /// <summary>A copy with nothing written under one key.</summary>
    /// <param name="key">A key made by <see cref="Key"/>.</param>
    /// <returns>The copy.</returns>
    public NumberTable WithoutKey(string key)
    {
        return new NumberTable(numbers.Remove(key), keepsZeros);
    }

    /// <summary>A copy with one number changed.</summary>
    /// <param name="key">A key made by <see cref="Key"/>.</param>
    /// <param name="number">The new number; 0 removes the key, unless the table keeps zeros.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="ArgumentException">When the number is not finite.</exception>
    public NumberTable With(string key, double number)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!double.IsFinite(number))
        {
            throw new ArgumentException("A number of a table must be a finite number.", nameof(number));
        }

        if (numbers.TryGetValue(key, out double old) && old == number)
        {
            return this;  // who compares the tables then sees that nothing changed (Likings.cs)
        }

        return new NumberTable(number == 0 && !keepsZeros ? numbers.Remove(key) : numbers.SetItem(key, number), keepsZeros);
    }

    /// <summary>A copy without the numbers whose key names an ID (its value or party was removed).</summary>
    /// <param name="id">The ID.</param>
    /// <returns>The copy.</returns>
    public NumberTable Without(string id)
    {
        ImmutableSortedDictionary<string, double> kept = numbers;
        foreach (string key in numbers.Keys)
        {
            if (Array.IndexOf(key.Split(Separator), id) >= 0)
            {
                kept = kept.Remove(key);
            }
        }

        return new NumberTable(kept, keepsZeros);
    }

    /// <summary>A copy where some IDs are replaced by others in every key.</summary>
    /// <param name="newIds">The new ID of each old one; the IDs that are not there stay.</param>
    /// <returns>The copy.</returns>
    public NumberTable WithNewIds(IReadOnlyDictionary<string, string> newIds)
    {
        ArgumentNullException.ThrowIfNull(newIds);
        ImmutableSortedDictionary<string, double> renamed = Empty.numbers;
        foreach (KeyValuePair<string, double> number in numbers)
        {
            string[] parts = Array.ConvertAll(number.Key.Split(Separator), id => newIds.TryGetValue(id, out string? newId) ? newId : id);
            renamed = renamed.SetItem(Key(parts), number.Value);
        }

        return new NumberTable(renamed, keepsZeros);
    }

    /// <summary>A copy that keeps only the numbers that hold for everybody (the first part of the key is empty).</summary>
    /// <returns>The copy.</returns>
    public NumberTable ForEverybodyOnly()
    {
        ImmutableSortedDictionary<string, double> kept = numbers;
        foreach (string key in numbers.Keys)
        {
            if (key.Length == 0 || key[0] != Separator)
            {
                kept = kept.Remove(key);
            }
        }

        return new NumberTable(kept, keepsZeros);
    }
}
