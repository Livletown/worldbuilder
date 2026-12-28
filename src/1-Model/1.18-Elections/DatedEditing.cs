// DatedEditing.cs
//
// WHAT: the changes of the settings written for some years (DatedSettings.cs): add,
// move and remove a year, write a setting in a year or take it back, and follow the
// parties, the traits and the values that go away or are copied.
//
// WHY CHANGES ARE FOUND BY COMPARING (Written): a page of the window shows the
// country as it is in 1980, and changes it as it would change any country. What
// differs is what the user wanted for 1980. So the pages need not know how a year
// is kept.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Changes the settings written for some years (see the file header).</summary>
public static class DatedEditing
{
    /// <summary>A country with one more year, where nothing is written yet: its history stays the same.</summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year; one that is there already changes nothing.</param>
    /// <returns>The new country.</returns>
    public static Society WithYear(Society society, double year)
    {
        ArgumentNullException.ThrowIfNull(society);
        return Find(society, year) != null ? society : society with { Dated = InOrder(new List<DatedSettings>(society.Dated) { new DatedSettings(year) }) };
    }

    /// <summary>A country without the settings of one year.</summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year.</param>
    /// <returns>The new country.</returns>
    public static Society WithoutYear(Society society, double year)
    {
        ArgumentNullException.ThrowIfNull(society);
        return Find(society, year) == null ? society : society with { Dated = new List<DatedSettings>(society.Dated).FindAll(one => one.Year != year) };
    }

    /// <summary>A country where the settings of one year hold for another year.</summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year.</param>
    /// <param name="to">The other year; when it is taken, nothing changes.</param>
    /// <returns>The new country.</returns>
    public static Society MoveYear(Society society, double year, double to)
    {
        ArgumentNullException.ThrowIfNull(society);
        return Find(society, year) == null || Find(society, to) != null
            ? society
            : society with { Dated = InOrder(new List<DatedSettings>(society.Dated).ConvertAll(one => one.Year == year ? one with { Year = to } : one)) };
    }

    /// <summary>The settings written for a year.</summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year.</param>
    /// <returns>The settings, or null when the year is not in the list.</returns>
    public static DatedSettings? Find(Society society, double? year)
    {
        ArgumentNullException.ThrowIfNull(society);
        return new List<DatedSettings>(society.Dated).Find(one => one.Year == year);
    }

    /// <summary>The year to propose for new settings: in the middle of the longest time without one.</summary>
    /// <param name="society">The country.</param>
    /// <returns>A year of the history. Example: 1950 for a country from 1900 to 2000 without any.</returns>
    public static double FreeYear(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<double> years = new List<double> { society.Start };
        foreach (DatedSettings settings in InOrder(society.Dated))
        {
            if (settings.Year > society.Start && settings.Year < society.End)
            {
                years.Add(settings.Year);
            }
        }

        years.Add(society.End);
        int widest = 1;
        for (int i = 1; i < years.Count; i++)
        {
            widest = years[i] - years[i - 1] > years[widest] - years[widest - 1] ? i : widest;
        }

        double middle = (years[widest - 1] + years[widest]) / 2;
        double rounded = Math.Round(middle);
        return rounded > years[widest - 1] && rounded < years[widest] ? rounded : middle;
    }

    /// <summary>
    /// Changes the settings of one year: those that the change makes different are written for that year.
    /// </summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year; it must be in the list, or nothing changes.</param>
    /// <param name="change">Receives the country as it is in that year, and gives it changed.</param>
    /// <returns>The new country.</returns>
    public static Society Written(Society society, double year, Func<Society, Society> change)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(change);
        if (Find(society, year) is not DatedSettings settings)
        {
            return society;
        }

        Society before = SettingsInTime.At(society, year);
        Society after = change(before);
        NumberTable numbers = settings.Numbers;
        foreach (string key in KeysOf(before, after))
        {
            double? number = SettingKeys.Read(after, key);
            if (number != null && number != SettingKeys.Read(before, key))
            {
                numbers = numbers.With(key, number.Value);
            }
        }

        return ReferenceEquals(numbers, settings.Numbers) ? society : Put(society, settings with { Numbers = numbers });
    }

    /// <summary>
    /// A country where some settings are written for one year with the number they have then. So they do not begin
    /// to move towards a later year before this one.
    /// </summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year; it must be in the list, or nothing changes.</param>
    /// <param name="keys">The keys of the settings (<see cref="SettingKeys"/>).</param>
    /// <returns>The new country. Example: wear of power stays 2 until 1950, then goes to 6 in 1980.</returns>
    public static Society Keep(Society society, double year, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(keys);
        if (Find(society, year) is not DatedSettings settings)
        {
            return society;
        }

        Society then = SettingsInTime.At(society, year);
        NumberTable numbers = settings.Numbers;
        foreach (string key in keys)
        {
            if (!numbers.Has(key) && SettingKeys.Read(then, key) is double number)
            {
                numbers = numbers.With(key, number);
            }
        }

        return ReferenceEquals(numbers, settings.Numbers) ? society : Put(society, settings with { Numbers = numbers });
    }

    /// <summary>A country where some settings of one year are no longer written: they follow the years around again.</summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year.</param>
    /// <param name="isOne">True for the key of a setting to take back.</param>
    /// <returns>The new country.</returns>
    public static Society Forget(Society society, double year, Predicate<string> isOne)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(isOne);
        if (Find(society, year) is not DatedSettings settings)
        {
            return society;
        }

        NumberTable numbers = settings.Numbers;
        foreach (string key in settings.Numbers.All.Keys)
        {
            numbers = isOne(key) ? numbers.WithoutKey(key) : numbers;
        }

        return numbers.All.Count == settings.Numbers.All.Count ? society : Put(society, settings with { Numbers = numbers });
    }

    /// <summary>The settings without those that name something removed (a party, a trait, a value).</summary>
    /// <param name="dated">The settings.</param>
    /// <param name="id">The ID of what is removed.</param>
    /// <returns>The settings that stay.</returns>
    public static IReadOnlyList<DatedSettings> Without(IReadOnlyList<DatedSettings> dated, string id)
    {
        return ChangeEach(dated, numbers => numbers.Without(id));
    }

    /// <summary>The settings with other IDs.</summary>
    /// <param name="dated">The settings.</param>
    /// <param name="newIds">The new ID of each old one.</param>
    /// <returns>The new settings.</returns>
    public static IReadOnlyList<DatedSettings> WithNewIds(IReadOnlyList<DatedSettings> dated, IReadOnlyDictionary<string, string> newIds)
    {
        return ChangeEach(dated, numbers => numbers.WithNewIds(newIds));
    }

    /// <summary>The settings where a second party is liked as a first one.</summary>
    /// <param name="dated">The settings.</param>
    /// <param name="partyId">The first party.</param>
    /// <param name="copyId">The second one.</param>
    /// <returns>The new settings.</returns>
    public static IReadOnlyList<DatedSettings> WithCopyOfParty(IReadOnlyList<DatedSettings> dated, string partyId, string copyId)
    {
        ArgumentNullException.ThrowIfNull(partyId);
        string start = SettingKeys.OfLeaning(partyId) + "|";
        return ChangeEach(dated, numbers =>
        {
            NumberTable more = numbers;
            foreach ((string key, double number) in numbers.All)
            {
                more = key.StartsWith(start, StringComparison.Ordinal) ? more.With(SettingKeys.OfLeaning(copyId) + "|" + key.Substring(start.Length), number) : more;
            }

            return more;
        });
    }

    /// <summary>
    /// The settings once the chances of changing of a trait vary with another trait, or no longer do: what was
    /// written for everybody is kept, and copied to each value (as <see cref="SocietyEditing.MovesVaryingWith"/> does).
    /// </summary>
    /// <param name="dated">The settings.</param>
    /// <param name="traitId">The trait whose chances they are.</param>
    /// <param name="with">The other trait, or null.</param>
    /// <returns>The new settings.</returns>
    public static IReadOnlyList<DatedSettings> WithMovesVarying(IReadOnlyList<DatedSettings> dated, string traitId, Trait? with)
    {
        string everybody = SettingKeys.OfMove(traitId, "|");  // the value given is empty
        string all = SettingKeys.OfMove(traitId, "");
        return ChangeEach(dated, numbers =>
        {
            NumberTable changed = numbers;
            foreach ((string key, double number) in numbers.All)
            {
                if (key.StartsWith(everybody, StringComparison.Ordinal))
                {
                    foreach (TraitValue given in with?.Values ?? new List<TraitValue>())
                    {
                        changed = changed.With(SettingKeys.OfMove(traitId, given.Id + "|" + key.Substring(everybody.Length)), number);
                    }
                }
                else if (key.StartsWith(all, StringComparison.Ordinal))
                {
                    changed = changed.WithoutKey(key);
                }
            }

            return changed;
        });
    }

    /// <summary>The settings in the order of their years.</summary>
    /// <param name="dated">The settings.</param>
    /// <returns>The same ones, sorted.</returns>
    public static List<DatedSettings> InOrder(IReadOnlyList<DatedSettings> dated)
    {
        List<DatedSettings> sorted = new List<DatedSettings>(dated);
        sorted.Sort((one, other) => one.Year.CompareTo(other.Year));
        return sorted;
    }

    private static IReadOnlyList<DatedSettings> ChangeEach(IReadOnlyList<DatedSettings> dated, Func<NumberTable, NumberTable> change)
    {
        ArgumentNullException.ThrowIfNull(dated);
        return dated.Count == 0 ? dated : new List<DatedSettings>(dated).ConvertAll(one => one with { Numbers = change(one.Numbers) });
    }

    private static Society Put(Society society, DatedSettings settings)
    {
        return society with { Dated = new List<DatedSettings>(society.Dated).ConvertAll(one => one.Year == settings.Year ? settings : one) };
    }

    // Every setting that one of the two countries has.
    private static HashSet<string> KeysOf(Society before, Society after)
    {
        HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (SettingKeys.PlainSetting plain in SettingKeys.Plain)
        {
            keys.Add(plain.Key);
        }

        foreach (Society one in new[] { before, after })
        {
            foreach (string leaning in one.Leanings.All.Keys)
            {
                keys.Add(SettingKeys.OfLeaning(leaning));
            }

            foreach (Trait trait in one.Traits)
            {
                keys.Add(SettingKeys.OfPull(trait.Id));
                foreach (string move in trait.Moves.All.Keys)
                {
                    keys.Add(SettingKeys.OfMove(trait.Id, move));
                }
            }
        }

        return keys;
    }
}
