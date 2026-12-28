// YearsBar.cs (subset 3.3 Interface)
//
// WHAT: the line that says for which year the settings under it hold:
//   "From the start | 1950 | [1980] x | + Year"
// The year shown is a box: another year can be typed in it, and the cross removes it.
//
// WHY A LINE OF YEARS, and not a second box beside each setting: with fifteen traits
// and eight parties there are hundreds of settings. One line changes all of them at
// once, and takes no room before a first year is added (only a small button beside
// the names of the pages: ElectionsWindow.cs).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the line of the years (see the file header).</summary>
internal static class YearsBar
{
    /// <summary>What the years are, behind the "i".</summary>
    public const string Explanation = "Settings can change through the history. Add a year, then set what is different in that year: the app goes there little by little, year after year, and stays there afterwards.\n\n"
        + "Example: wear of power is 2 at the start, in 1900, and 6 in 1980. It is then 4 in 1940.\n\n"
        + "Set only what changes. What is pale is not set in that year: it follows the years before and after. The tick box beside each setting says the same. To keep something as it was until 1950, tick it in 1950: it changes only after that.\n\n"
        + "The years are the same for the pages Changes, Parties and Opinion. The laws have their own reforms, in the page Elections.";

    /// <summary>The whole line, for a page of the Elections window.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <returns>The line; null when the country has no year yet.</returns>
    public static Control? Of(ElectionDesk desk)
    {
        if (desk.Society is not Society society || society.Dated.Count == 0)
        {
            return null;
        }

        WrapPanel line = Buttons(society, desk.SettingsYear, desk.ShowSettingsOf);
        if (desk.SettingsYear is double shown)
        {
            // The limits hold the year itself: a history made shorter must not move its settings.
            NumberField box = new NumberField("SettingsYear", shown, Math.Min(society.Start, shown), Math.Max(society.End, shown), desk.MoveSettingsYear) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 2) };
            ToolTip.SetTip(box, "The year whose settings are shown. Type another one to move them there.");
            Button cross = CrossButton("Remove this year and its settings", desk.RemoveSettingsYear);
            int place = 1 + DatedEditing.InOrder(society.Dated).FindIndex(one => one.Year == shown);
            line.Children[place] = new StackPanel { Orientation = Orientation.Horizontal, Children = { box, cross }, Margin = new Thickness(0, 0, 4, 0) };
        }

        if (desk.SettingsYear <= society.Start)
        {
            line.Children.Add(new TextBlock { Text = "Before the history begins: not used.", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        }

        // Together, so that the "i" is never alone on a second line.
        InfoButton info = new InfoButton(Explanation) { VerticalAlignment = VerticalAlignment.Center };
        line.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { AddButton(desk), info } });
        return line;
    }

    /// <summary>One button for the start and one for each year.</summary>
    /// <param name="society">The country.</param>
    /// <param name="shown">The year shown, or null for the start.</param>
    /// <param name="show">Called with the year to show.</param>
    /// <returns>The buttons.</returns>
    public static WrapPanel Buttons(Society society, double? shown, Action<double?> show)
    {
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(YearButton("From the start", "The settings of the first year, " + NumberField.Write(society.Start), null));
        foreach (DatedSettings settings in DatedEditing.InOrder(society.Dated))
        {
            line.Children.Add(YearButton(NumberField.Write(settings.Year), InWords(society, settings), settings.Year));
        }

        return line;

        RadioButton YearButton(string words, string tip, double? year)
        {
            RadioButton button = new RadioButton { Name = "SettingsOf:" + words, Content = words, GroupName = "SettingsOf", IsChecked = shown == year, Classes = { "tool" }, Margin = new Thickness(0, 2, 4, 2) };
            ToolTip.SetTip(button, tip);
            button.Click += (sender, e) => show(year);
            return button;
        }
    }

    /// <summary>The button that adds a year.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <returns>The button.</returns>
    public static Button AddButton(ElectionDesk desk)
    {
        Button add = new Button { Name = "AddSettingsYear", Content = "+ Year", VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(add, "Other settings from a year on: the app goes there little by little");
        add.Click += (sender, e) => desk.AddSettingsYear();
        return add;
    }

    /// <summary>What is set in a year, in a few words. Example: "1980: Wear of power, 3 likings".</summary>
    /// <param name="society">The country.</param>
    /// <param name="settings">The settings of the year.</param>
    /// <returns>The words.</returns>
    public static string InWords(Society society, DatedSettings settings)
    {
        List<string> words = new List<string>();
        int likings = 0;
        List<string> traits = new List<string>();
        foreach (string key in settings.Numbers.All.Keys)
        {
            likings += SettingKeys.LeaningIn(key) != null ? 1 : 0;
            if (society.FindTrait(SettingKeys.TraitIn(key)) is Trait trait && !traits.Contains(trait.Name))
            {
                traits.Add(trait.Name);
            }

            if (SettingKeys.FindPlain(key) is SettingKeys.PlainSetting plain)
            {
                words.Add(plain.Name);
            }
        }

        if (traits.Count > 0)
        {
            words.Add("changes of " + string.Join(", ", traits));
        }

        if (likings > 0)
        {
            words.Add(CountWords.Of(likings, "liking"));
        }

        string year = NumberField.Write(settings.Year) + ": ";
        return settings.Year <= society.Start ? year + "before the history begins, so not used"
            : words.Count == 0 ? year + "nothing is set yet" : year + string.Join(", ", words);
    }

    private static Button CrossButton(string tip, Action click)
    {
        Button button = Look.UiIcon.ButtonWith("Close", tip, 11);
        button.Name = "RemoveSettingsYear";
        button.Click += (sender, e) => click();
        return button;
    }
}
