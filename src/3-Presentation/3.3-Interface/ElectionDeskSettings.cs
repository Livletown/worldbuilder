// ElectionDeskSettings.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionDesk class ("partial class"): the year whose
// settings are shown and changed. The pages Changes, Parties and Opinion share it.
//
// WHY HERE: a page only says "show the country" and "change it like this". Whether
// that is the country of the first year or that of 1980 is decided in one place, so
// all the settings change with time in the same way.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The year of the settings (see the file header).</summary>
internal sealed partial class ElectionDesk
{
    private double? settingsYear;
    private List<double> knownYears = new List<double>();  // the years of the country the last time it was followed
    private (Society Country, double Year, Society Then)? worked;  // the last country worked out, so that a page is not made again for nothing

    /// <summary>Raised when the settings of another year are to be shown.</summary>
    public event EventHandler? SettingsYearChanged;

    /// <summary>The year whose settings are shown; null for those of the start. A year that is gone counts as the start.</summary>
    public double? SettingsYear
    {
        get { return Society != null && DatedEditing.Find(Society, settingsYear) != null ? settingsYear : null; }
    }

    /// <summary>The open country with the settings of <see cref="SettingsYear"/>; null when there is none.</summary>
    public Society? SocietyThen
    {
        get
        {
            if (Society is not Society society || SettingsYear is not double year)
            {
                return Society;
            }

            if (worked == null || !ReferenceEquals(worked.Value.Country, society) || worked.Value.Year != year)
            {
                worked = (society, year, SettingsInTime.At(society, year));
            }

            return worked.Value.Then;
        }
    }

    /// <summary>Shows the settings of a year.</summary>
    /// <param name="year">One of the years of the country, or null for the start.</param>
    public void ShowSettingsOf(double? year)
    {
        settingsYear = year;
        SettingsYearChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Adds a year for settings, in the middle of the longest time without one, and shows it.</summary>
    public void AddSettingsYear()
    {
        if (Society is Society society)
        {
            double year = DatedEditing.FreeYear(society);
            Change("Add year of settings", now => DatedEditing.WithYear(now, year));
            ShowSettingsOf(year);
        }
    }

    /// <summary>Gives the settings of the year shown to another year.</summary>
    /// <param name="to">The other year.</param>
    public void MoveSettingsYear(double to)
    {
        if (Society is Society society && SettingsYear is double year)
        {
            if (to <= society.Start || DatedEditing.Find(society, to) != null)
            {
                Say(to <= society.Start ? "The first year has its own settings: From the start." : "There are settings for " + NumberField.Write(to) + " already.");
                Refused?.Invoke(this, EventArgs.Empty);  // the box shows its own year again
                return;
            }

            settingsYear = to;  // before the change: the pages are made again during it
            Change("Move year of settings", now => DatedEditing.MoveYear(now, year, to));
            ShowSettingsOf(SettingsYear ?? year);
        }
    }

    /// <summary>Removes the year shown, with its settings.</summary>
    public void RemoveSettingsYear()
    {
        if (SettingsYear is double year)
        {
            Change("Remove year of settings", now => DatedEditing.WithoutYear(now, year));
            ShowSettingsOf(null);
        }
    }

    /// <summary>Changes settings of the year shown, in one undo step.</summary>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Receives the country as it is in that year, and gives it changed.</param>
    public void ChangeSettings(string name, Func<Society, Society> change)
    {
        double? year = SettingsYear;
        Change(year == null ? name : name + " in " + NumberField.Write(year.Value), now => WithSettings(now, year, change));
    }

    /// <summary>Shows the history with other settings in the year shown, without changing the map.</summary>
    /// <param name="change">As in <see cref="ChangeSettings"/>.</param>
    public void TrySettings(Func<Society, Society> change)
    {
        double? year = SettingsYear;
        Try(now => WithSettings(now, year, change));
    }

    /// <summary>
    /// Follows the country after a change made anywhere, Undo included. When the year shown is gone and another one has
    /// taken its place (undoing a move), that one is shown: without this, the page would go back to the start, and the
    /// next slider would change the whole history.
    /// </summary>
    public void FollowYears()
    {
        List<double> now = Society == null ? new List<double>() : new List<DatedSettings>(Society.Dated).ConvertAll(one => one.Year);
        if (settingsYear is double shown && !now.Contains(shown))
        {
            List<double> isNew = now.FindAll(year => !knownYears.Contains(year));
            settingsYear = now.Count == knownYears.Count && isNew.Count == 1 ? isNew[0] : null;
        }

        knownYears = now;
    }

    /// <summary>Whether one setting is set in the year shown.</summary>
    /// <param name="key">Its key.</param>
    /// <returns>True when it is; always at the start.</returns>
    public bool IsWritten(string key)
    {
        return SettingsYear is not double year || DatedEditing.Find(Society!, year)!.Numbers.Has(key);
    }

    /// <summary>
    /// Sets settings in the year shown, with the number they have there; when all of them are set already, takes them
    /// back: they follow the years before and after again.
    /// </summary>
    /// <param name="keys">Their keys.</param>
    public void SetOrTakeBack(IReadOnlyCollection<string> keys)
    {
        if (SettingsYear is double year)
        {
            bool areSet = keys.All(IsWritten);
            string words = (areSet ? "Take back settings of " : "Set settings in ") + NumberField.Write(year);
            Change(words, now => areSet ? DatedEditing.Forget(now, year, keys.Contains) : DatedEditing.Keep(now, year, keys));
        }
    }

    private static Society WithSettings(Society society, double? year, Func<Society, Society> change)
    {
        return year == null ? change(society) : DatedEditing.Written(society, year.Value, change);
    }
}
