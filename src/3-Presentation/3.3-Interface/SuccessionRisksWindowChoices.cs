// SuccessionRisksWindowChoices.cs (subset 3.3 Interface)
//
// WHAT: the part of the Succession risks window ("partial class") with the
// choices: which warnings, which offices, from what age a ruler is grown up, and
// the law of the offices without one. Each change looks again at once.
//
// THE LAW FOR THE OFFICES WITHOUT ONE is kept by this window, not by the map: an
// office that follows another law gets its own (StateFunction.Law, format 1.36).

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.SuccessionRisks;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choices of the Succession risks window (see the file header).</summary>
public sealed partial class SuccessionRisksWindow
{
    private const string KindsHelp =
        "Second offices: whoever took office already held an office in another state. A vassal and its overlord are two states here. "
        + "Two offices in the same state are not listed, nor two offices that pass on together from one person to the next.\n"
        + "Foreign inheritances: whoever took office ruled or served in another realm, was married to a foreign ruler, or was of another dynasty; "
        + "or the lawful heir or a rival ruled another realm. A state and its vassals are one realm.\n"
        + "Succession crises: no heir, an heir passed over, a child, a cousin or further away, two people with equal claims, a rival whom a slightly "
        + "different law would have chosen, or an empty throne.";

    private readonly ComboBox kindBox = new ComboBox
    {
        ItemsSource = new[] { "Second offices", "Foreign inheritances and crises", "Foreign inheritances", "Succession crises" }, SelectedIndex = 0, Width = 260,
    };

    private readonly CheckBox rulersBox = new CheckBox { Content = "Rulers only", IsChecked = false };

    // "Rulers only" is remembered twice. For second offices, a king who becomes a bishop abroad counts too.
    // For the crises, an appointed bishop who is not the son of the one before would be a false alarm.
    private bool rulersOnlyForSecondOffices;
    private bool rulersOnlyForTheOthers = CheckChoices.Usual.RulersOnly;

    private readonly NumericUpDown ageOfMajorityBox = new NumericUpDown
    {
        Minimum = 0, Maximum = 10000, Value = CheckChoices.Usual.AgeOfMajority, Increment = 1, FormatString = "0", Width = 110,
    };

    private readonly TextBlock usualLawText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private SuccessionLaw usualLaw = CheckChoices.Usual.UsualLaw;

    /// <summary>The list "Look for": second offices (0), foreign inheritances and crises (1), foreign inheritances (2), crises (3) (for tests).</summary>
    internal ComboBox KindBox
    {
        get { return kindBox; }
    }

    /// <summary>The box "Rulers only" (for tests).</summary>
    internal CheckBox RulersBox
    {
        get { return rulersBox; }
    }

    /// <summary>The box "Of age at" (for tests).</summary>
    internal NumericUpDown AgeOfMajorityBox
    {
        get { return ageOfMajorityBox; }
    }

    private CheckChoices ChoicesNow()
    {
        return new CheckChoices(usualLaw, (int)(ageOfMajorityBox.Value ?? 0), rulersBox.IsChecked == true);
    }

    // The warnings of a succession that "Look for" asks for.
    private List<SuccessionWarning> WarningsWanted(Succession one)
    {
        int kind = kindBox.SelectedIndex;
        return kind == 0
            ? new List<SuccessionWarning>(one.SecondOffices)
            : new List<SuccessionWarning>(one.Warnings).FindAll(warning => kind == 1 || warning.IsForeign == (kind == 2));
    }

    private Control MakeChoicesArea()
    {
        kindBox.SelectionChanged += (sender, e) => ChangeKind();
        rulersBox.IsCheckedChanged += (sender, e) => ChangeRulersOnly();
        ageOfMajorityBox.ValueChanged += (sender, e) => Refresh();
        Button change = new Button { Content = "Change..." };
        change.Click += async (sender, e) => await ChangeUsualLawAsync();

        StackPanel first = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24 };
        first.Children.Add(Line("Look for", kindBox, KindsHelp));
        first.Children.Add(Line("Of age at", ageOfMajorityBox, "Whoever comes to office younger is a child: someone must rule for them."));
        first.Children.Add(rulersBox);
        ToolTip.SetTip(rulersBox, "Ticked: only those who took a throne, whatever they held before. Unticked: every office of one seat. In a council, nothing says who took whose seat.");
        StackPanel second = Line("Offices without a law", usualLawText, "An office is judged by its own succession law. This one serves for the offices that have none.");
        second.Children.Insert(2, change);

        StackPanel area = new StackPanel { Spacing = 8 };
        area.Children.Add(first);
        area.Children.Add(second);
        ShowUsualLaw();
        return area;
    }

    // Another choice in "Look for": its own "Rulers only", then the list.
    private void ChangeKind()
    {
        rulersBox.IsChecked = kindBox.SelectedIndex == 0 ? rulersOnlyForSecondOffices : rulersOnlyForTheOthers;  // looks again when it changes
        ShowList();
    }

    private void ChangeRulersOnly()
    {
        bool only = rulersBox.IsChecked == true;
        if (kindBox.SelectedIndex == 0)
        {
            rulersOnlyForSecondOffices = only;
        }
        else
        {
            rulersOnlyForTheOthers = only;
        }

        Refresh();
    }

    private void ShowUsualLaw()
    {
        usualLawText.Text = LawWords.Of(usualLaw);
    }

    private async Task ChangeUsualLawAsync()
    {
        SuccessionLaw? chosen = await SuccessionLawWindow.AskAsync(this, "The offices without a law of their own", usualLaw);
        if (chosen != null)
        {
            usualLaw = chosen;
            ShowUsualLaw();
            Refresh();
        }
    }

    private static StackPanel Line(string label, Control control, string info)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
        line.Children.Add(new InfoButton(info));
        return line;
    }
}
