// SuccessionRisksWindowChoices.cs (subset 3.3 Interface)
//
// WHAT: the part of the Succession risks window ("partial class") with the
// choices: one year or all of history, which warnings, and the law of
// succession. Each change looks again at once.
//
// ONE LAW FOR ALL THE OFFICES: the map does not keep which law each office
// follows, so the law chosen here is used for all of them.
//
// NO ELECTIONS AND NO "SOMEONE NEW": there, nobody is the heir beforehand, so
// there is nothing to judge. The list therefore stops at "Eldest of the dynasty".
//
// THE YEAR follows the date shown on the map each time that date changes; in
// between, the user may type any other. A map without dates starts at the year
// the last ruler came.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.SuccessionRisks;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choices of the Succession risks window (see the file header).</summary>
public sealed partial class SuccessionRisksWindow
{
    private const string KindsHelp =
        "Foreign inheritances: the heir rules or serves in another realm, is the heir of two realms, is married to a foreign ruler, or is of another dynasty; "
        + "or a rival rules another realm. A state and its vassals are one realm.\n"
        + "Succession crises: no heir, a child, a cousin or further away, two people with equal claims, or a rival whom a slightly different law would choose. "
        + "In history also: an heir passed over, or an empty throne.";

    private readonly ComboBox whenBox = new ComboBox { ItemsSource = new[] { "One year", "All of history" }, SelectedIndex = 0, Width = 200 };
    private readonly NumericUpDown yearBox = new NumericUpDown { Increment = 1, FormatString = "0.##", Width = 200 };
    private readonly ComboBox kindBox = new ComboBox { ItemsSource = new[] { "Both", "Foreign inheritances", "Succession crises" }, SelectedIndex = 0, Width = 200 };
    private readonly CheckBox rulersBox = new CheckBox { Content = "Rulers only", IsChecked = CheckChoices.Usual.RulersOnly };
    private readonly ComboBox lawBox = new ComboBox { SelectedIndex = 0, Width = 200 };
    private readonly ComboBox whoBox = new ComboBox { ItemsSource = NextHolderWindow.SexWords, SelectedIndex = (int)CheckChoices.Usual.Law.Sexes, Width = 200 };
    private readonly NumericUpDown ageOfMajorityBox = new NumericUpDown
    {
        Minimum = 0, Maximum = 10000, Value = CheckChoices.Usual.AgeOfMajority, Increment = 1, FormatString = "0", Width = 200,
    };

    private readonly CheckBox bornOutsideBox = new CheckBox { Content = "Born out of wedlock too" };
    private readonly CheckBox adoptedToo = new CheckBox { Content = "Adopted children too", IsChecked = CheckChoices.Usual.Law.Adopted };
    private bool yearStarted;      // the year has had its first value
    private double? dateFollowed;  // the date shown on the map when the year was last taken from it
    private double lastYear;       // the year looked at while the box is empty (the user is typing another one)

    /// <summary>The list "Look at": one year (0) or all of history (1) (for tests).</summary>
    internal ComboBox WhenBox
    {
        get { return whenBox; }
    }

    /// <summary>The box "Year" (for tests).</summary>
    internal NumericUpDown YearBox
    {
        get { return yearBox; }
    }

    /// <summary>The list "Look for": both (0), foreign inheritances (1), crises (2) (for tests).</summary>
    internal ComboBox KindBox
    {
        get { return kindBox; }
    }

    /// <summary>The list "Who" (for tests).</summary>
    internal ComboBox WhoBox
    {
        get { return whoBox; }
    }

    private bool RulersOnlyChosen
    {
        get { return rulersBox.IsChecked == true; }
    }

    // The year to look at, or null for all of history.
    private double? YearChosen()
    {
        lastYear = (double)(yearBox.Value ?? (decimal)lastYear);
        return whenBox.SelectedIndex == 1 ? null : lastYear;
    }

    private CheckChoices ChoicesNow()
    {
        SuccessionLaw law = new SuccessionLaw
        {
            Rule = (SuccessionRule)lawBox.SelectedIndex,
            Sexes = (SuccessionSexes)whoBox.SelectedIndex,
            OutOfWedlock = bornOutsideBox.IsChecked == true,
            Adopted = adoptedToo.IsChecked == true,
        };
        return new CheckChoices(law, (int)(ageOfMajorityBox.Value ?? 0), RulersOnlyChosen);
    }

    // The warnings of a succession that "Look for" asks for.
    private List<SuccessionWarning> WarningsWanted(Succession one)
    {
        int kind = kindBox.SelectedIndex;
        return new List<SuccessionWarning>(one.Warnings).FindAll(warning => kind == 0 || warning.IsForeign == (kind == 1));
    }

    // Takes the year from the date shown on the map, when that date has changed.
    private void FollowDateShown()
    {
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        if (!yearStarted)
        {
            yearStarted = true;
            dateFollowed = shown;  // before the box: changing it comes back here
            yearBox.Value = AsYear(shown ?? LastAccession());
        }
        else if (shown != null && shown != dateFollowed)
        {
            dateFollowed = shown;
            yearBox.Value = AsYear(shown.Value);
        }

        dateFollowed = shown;
    }

    // The latest year in which a ruler came to office; 0 when no reign has a first year.
    private double LastAccession()
    {
        double? latest = null;
        CharacterBook book = session.Editor.Characters;
        foreach (Holding holding in book.Holdings)
        {
            if (holding.Start != null && book.FindFunction(holding.FunctionId)?.IsHeadOfState == true)
            {
                latest = Math.Max(latest ?? holding.Start.Value, holding.Start.Value);
            }
        }

        return latest ?? 0;
    }

    // The box counts in "decimal", which holds smaller numbers than the dates may be.
    private static decimal AsYear(double number)
    {
        return (decimal)Math.Clamp(number, -1e15, 1e15);
    }

    private Control MakeChoicesArea()
    {
        lawBox.ItemsSource = NextHolderWindow.RuleWords[..((int)SuccessionRule.EldestOfDynasty + 1)];
        lawBox.SelectedIndex = (int)CheckChoices.Usual.Law.Rule;
        foreach (ComboBox box in new[] { whenBox, lawBox, whoBox })
        {
            box.SelectionChanged += (sender, e) => OnChoice();
        }

        foreach (CheckBox box in new[] { rulersBox, bornOutsideBox, adoptedToo })
        {
            box.IsCheckedChanged += (sender, e) => OnChoice();
        }

        yearBox.ValueChanged += (sender, e) => OnChoice();
        ageOfMajorityBox.ValueChanged += (sender, e) => OnChoice();
        kindBox.SelectionChanged += (sender, e) => ShowFound();  // the same result, shown otherwise

        StackPanel left = new StackPanel { Spacing = 6 };
        left.Children.Add(Line("Look at", whenBox, "One year: what if every ruler left office then? All of history: each time a ruler left office."));
        left.Children.Add(Line("Year", yearBox, "It follows the date shown on the map. You can type another one."));
        left.Children.Add(Line("Look for", kindBox, KindsHelp));
        left.Children.Add(rulersBox);
        StackPanel right = new StackPanel { Spacing = 6 };
        right.Children.Add(Line("Succession", lawBox, "The same law is used for every office: the map does not keep which law each one follows. Elections have no heir, so they are not listed."));
        right.Children.Add(Line("Who", whoBox, "Men first: a son comes before every daughter. Men only: neither women nor those related through them. The same for women."));
        right.Children.Add(Line("Of age at", ageOfMajorityBox, "A younger heir is a child: someone must rule for them."));
        StackPanel ticks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        ticks.Children.Add(bornOutsideBox);
        ticks.Children.Add(adoptedToo);
        right.Children.Add(ticks);

        StackPanel area = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 32 };
        area.Children.Add(left);
        area.Children.Add(right);
        return area;
    }

    private static Control Line(string label, Control control, string info)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 90, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
        line.Children.Add(new InfoButton(info));
        return line;
    }

    private void OnChoice()
    {
        yearBox.IsEnabled = whenBox.SelectedIndex != 1;
        SuccessionRule rule = (SuccessionRule)lawBox.SelectedIndex;
        adoptedToo.IsEnabled = rule != SuccessionRule.EldestOfDynasty;  // in a dynasty, only the person counts
        Refresh();
    }
}
