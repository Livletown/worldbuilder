// NextHolderWindowLaw.cs (subset 3.3 Interface)
//
// WHAT: the part of the Next holder window ("partial class") with the choices:
// the law of succession (SuccessionLaw.cs, subset 1.10), and how long new
// people live and what they are called. Each change shows the new line of
// succession at once.
//
// THE YOUNGEST AGE follows the rule until the user types one: a child may
// inherit (0), but is neither elected nor the eldest of a dynasty (the age at
// which people of the chosen preset marry, 16 for Medieval).
//
// Boxes that the chosen rule does not use are greyed out.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choices of the Next holder window (see the file header).</summary>
public sealed partial class NextHolderWindow
{
    // The words of each choice, in the order of the enums SuccessionRule and
    // SuccessionSexes; the Succession risks window uses them too.
    internal static readonly string[] RuleWords =
    {
        "Eldest child", "Youngest child", "Closest relative", "Brothers and sisters first",
        "Eldest of the dynasty", "Elected in the dynasty", "Elected among everyone", "Someone new",
    };

    internal static readonly string[] SexWords = { "Men and women alike", "Men first", "Men only", "Women first", "Women only" };

    private const string RuleHelp =
        "Eldest child: the eldest and their line, then the next child, then brothers and sisters, uncles and aunts, and so on.\n"
        + "Youngest child: the same, the youngest first.\n"
        + "Closest relative: the fewest steps away in the family tree.\n"
        + "Brothers and sisters first: the holder's generation, then their children's.\n"
        + "Eldest of the dynasty: its oldest living member.\n"
        + "Elected: drawn at random, in the dynasty or among everyone on the map.\n"
        + "Someone new: always a new person, without family.";

    private readonly ComboBox ruleBox = new ComboBox { ItemsSource = RuleWords, SelectedIndex = 0, Width = 230 };
    private readonly ComboBox sexBox = new ComboBox { ItemsSource = SexWords, SelectedIndex = (int)new SuccessionLaw().Sexes, Width = 230 };
    private readonly NumericUpDown ageBox = new NumericUpDown { Minimum = 0, Maximum = 10000, Value = 0, Increment = 1, FormatString = "0", Width = 110 };
    private readonly CheckBox wedlockBox = new CheckBox { Content = "Born out of wedlock too" };
    private readonly CheckBox adoptedBox = new CheckBox { Content = "Adopted children too", IsChecked = new SuccessionLaw().Adopted };
    private readonly ComboBox presetBox = new ComboBox { Width = 230 };
    private bool ageTyped;       // the user chose an age: it stays when the rule changes
    private bool settingTheAge;  // true while the app fills the box itself

    /// <summary>The list of rules (for tests).</summary>
    internal ComboBox RuleBox
    {
        get { return ruleBox; }
    }

    /// <summary>The list "Who" (for tests).</summary>
    internal ComboBox SexBox
    {
        get { return sexBox; }
    }

    /// <summary>The box "Youngest age" (for tests).</summary>
    internal NumericUpDown AgeBox
    {
        get { return ageBox; }
    }

    private SuccessionLaw LawChosen()
    {
        return new SuccessionLaw
        {
            Rule = (SuccessionRule)ruleBox.SelectedIndex,
            Sexes = (SuccessionSexes)sexBox.SelectedIndex,
            OutOfWedlock = wedlockBox.IsChecked == true,
            Adopted = adoptedBox.IsChecked == true,
            YoungestAge = (int)(ageBox.Value ?? 0),
        };
    }

    private NewPeople NewPeopleChosen()
    {
        return new NewPeople(PresetChosen(), session.Names.Library, session.Names.PickedList);
    }

    private LineageSettings PresetChosen()
    {
        return session.Presets.Presets.Find(presetBox.SelectedItem as string)?.Settings ?? LineageSettings.Medieval;
    }

    private Control MakeLawArea()
    {
        ReadPresetNames();
        ruleBox.SelectionChanged += (sender, e) => OnLawChanged();
        sexBox.SelectionChanged += (sender, e) => OnLawChanged();
        presetBox.SelectionChanged += (sender, e) => OnLawChanged();
        wedlockBox.IsCheckedChanged += (sender, e) => OnLawChanged();
        adoptedBox.IsCheckedChanged += (sender, e) => OnLawChanged();
        ageBox.ValueChanged += (sender, e) =>
        {
            if (!settingTheAge)
            {
                ageTyped = true;
                OnLawChanged();
            }
        };

        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(LineageNumbersPanel.Line("Succession", ruleBox, RuleHelp));
        area.Children.Add(LineageNumbersPanel.Line("Who", sexBox,
            "Men first: a son comes before every daughter, even an elder one. Men only: neither women nor those related through them. The same for women.\n"
            + "In a dynasty or an election, only the person counts, not their ancestors: with Men first, a woman comes only when no man can."));
        area.Children.Add(LineageNumbersPanel.Line("Youngest age", ageBox, "How old one must be to take the office. 0: a baby may."));
        StackPanel ticks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        ticks.Children.Add(wedlockBox);
        ticks.Children.Add(adoptedBox);
        area.Children.Add(ticks);
        area.Children.Add(LineageNumbersPanel.Line("New people live like", presetBox,
            "The numbers of a preset of Generate families: how long people live, at what age they have children."));

        // Another list of names gives the new person shown another name at once.
        System.EventHandler namesChanged = (sender, e) => Refresh();
        session.Names.Changed += namesChanged;
        Closed += (sender, e) => session.Names.Changed -= namesChanged;
        area.Children.Add(new NameListChooser(session.Names) { Width = 430, HorizontalAlignment = HorizontalAlignment.Left });
        EnableWhatCounts();
        return area;
    }

    // The presets can be renamed or removed in Generate families while this window is open.
    private void ReadPresetNames()
    {
        IReadOnlyList<string> names = session.Presets.Presets.Names();
        if (presetBox.ItemsSource is IEnumerable<string> before && names.SequenceEqual(before))
        {
            return;
        }

        string? chosen = presetBox.SelectedItem as string;
        presetBox.ItemsSource = names;
        presetBox.SelectedItem = chosen != null && names.Contains(chosen) ? chosen : names.FirstOrDefault();
    }

    private void OnLawChanged()
    {
        SuccessionLaw law = LawChosen();
        if (!ageTyped)
        {
            settingTheAge = true;
            ageBox.Value = law.FollowsBlood ? 0 : PresetChosen().Checked().MarriageAgeMin;
            settingTheAge = false;
        }

        EnableWhatCounts();
        line.SelectedItem = null;  // the first in line of the new law
        Refresh();
    }

    private void EnableWhatCounts()
    {
        SuccessionLaw law = LawChosen();
        wedlockBox.IsEnabled = law.FollowsBlood || law.FollowsDynasty;
        adoptedBox.IsEnabled = law.FollowsBlood;
    }
}
