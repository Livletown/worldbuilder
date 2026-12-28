// SettingsInTime.cs
//
// WHAT: the settings of a country in any year. A setting starts at its number of
// the first year (Society) and goes in a straight line to the next year where it
// is written (Society.Dated), and so on; after the last one it stays.
// Example: wear of power 2 at the start in 1900, and 6 written for 1980: it is 4
// in 1940, and 6 from 1980 on.
//
// EACH SETTING HAS ITS OWN LINE: a year where the wear of power is not written
// changes nothing for it. So adding a year changes no history before something is
// set there (the project owner chose dates he writes, with no drift by chance).
//
// A year before the first year of the country is not used: the settings of the
// start hold there.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Works out the settings of any year (see the file header).</summary>
public sealed class SettingsInTime
{
    private readonly Society society;

    // For each setting that changes: the years where it is written, in order, the start first.
    private readonly Dictionary<string, List<(double Year, double Number)>> lines = new Dictionary<string, List<(double, double)>>(StringComparer.Ordinal);
    private readonly double lastYear;  // from then on, nothing changes
    private Society? afterLast;

    /// <summary>Prepares the lines of a country.</summary>
    /// <param name="society">The country.</param>
    public SettingsInTime(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        this.society = society;
        lastYear = society.Start;
        foreach (DatedSettings settings in DatedEditing.InOrder(society.Dated))
        {
            if (settings.Year <= society.Start)  // the start has its own settings
            {
                continue;
            }

            foreach (KeyValuePair<string, double> written in settings.Numbers.All)
            {
                if (SettingKeys.Read(society, written.Key) is double first)
                {
                    lines.TryAdd(written.Key, new List<(double, double)> { (society.Start, first) });
                    lines[written.Key].Add((settings.Year, written.Value));
                    lastYear = settings.Year;
                }
            }
        }
    }

    /// <summary>The country with the settings of one year.</summary>
    /// <param name="society">The country.</param>
    /// <param name="year">The year.</param>
    /// <returns>The country; its settings of the start are now those of that year.</returns>
    public static Society At(Society society, double year)
    {
        return new SettingsInTime(society).At(year);
    }

    /// <summary>The country with the settings of one year.</summary>
    /// <param name="year">The year.</param>
    /// <returns>The country itself when nothing changes in its history.</returns>
    public Society At(double year)
    {
        if (lines.Count == 0)
        {
            return society;
        }

        if (year < lastYear)
        {
            return WorkOut(year);
        }

        afterLast ??= WorkOut(year);  // the same for all the years that follow
        return afterLast;
    }

    /// <summary>The number of one setting in a year.</summary>
    /// <param name="key">Its key (<see cref="SettingKeys"/>).</param>
    /// <param name="year">The year.</param>
    /// <returns>The number; 0 for a setting the country does not have.</returns>
    public double NumberAt(string key, double year)
    {
        return lines.TryGetValue(key, out List<(double Year, double Number)>? line) ? OnLine(line, year) : SettingKeys.Read(society, key) ?? 0;
    }

    private Society WorkOut(double year)
    {
        Society now = society;
        NumberTable leanings = society.Leanings;
        foreach ((string key, List<(double Year, double Number)> line) in lines)
        {
            double number = OnLine(line, year);
            if (SettingKeys.LeaningIn(key) is string leaning)
            {
                leanings = leanings.With(leaning, number);  // all together: a country may have a thousand of them
            }
            else
            {
                now = SettingKeys.Write(now, key, number);
            }
        }

        return now with { Leanings = leanings };
    }

    private static double OnLine(List<(double Year, double Number)> line, double year)
    {
        int last = line.FindLastIndex(point => point.Year <= year);
        if (last < 0 || last == line.Count - 1)
        {
            return line[Math.Max(0, last)].Number;
        }

        (double fromYear, double from) = line[last];
        (double toYear, double to) = line[last + 1];
        return from + ((to - from) * (year - fromYear) / (toYear - fromYear));
    }
}
