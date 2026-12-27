// SuccessionLawBoxes.cs (subset 3.3 Interface)
//
// WHAT: the boxes in which one chooses a law of succession (SuccessionLaw.cs,
// subset 1.9): the rule, who counts, the youngest age and two ticks. The Next
// holder window and the Succession law window both hold them.
//
// THE YOUNGEST AGE follows the rule until the user types one: a child may
// inherit (0), but is neither elected nor the eldest of a dynasty.
//
// Boxes that the chosen rule does not use are greyed out.

using System;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choice of a law of succession (see the file header).</summary>
internal sealed class SuccessionLawBoxes : StackPanel
{
    private const string RuleHelp =
        "Eldest child: the eldest and their line, then the next child, then brothers and sisters, uncles and aunts, and so on.\n"
        + "Youngest child: the same, the youngest first.\n"
        + "Closest relative: the fewest steps away in the family tree.\n"
        + "Brothers and sisters first: the holder's generation, then their children's.\n"
        + "Eldest of the dynasty: its oldest living member.\n"
        + "Elected: drawn at random, in the dynasty or among everyone on the map.\n"
        + "Someone new: always a new person, without family.";

    private readonly Func<int> adultAge;
    private readonly CheckBox wedlockBox = new CheckBox { Content = "Born out of wedlock too" };
    private readonly CheckBox adoptedBox = new CheckBox { Content = "Adopted children too" };
    private ExtraFields extras = ExtraFields.None;  // what a newer app wrote in the law shown
    private bool ageTyped;  // the user chose another age than the usual one of the rule: it stays when the rule changes
    private bool filling;   // true while the app fills the boxes itself

    /// <summary>Creates the boxes, on the usual law.</summary>
    /// <param name="adultAge">The youngest age proposed when the rule does not follow the family.</param>
    public SuccessionLawBoxes(Func<int> adultAge)
    {
        ArgumentNullException.ThrowIfNull(adultAge);
        this.adultAge = adultAge;
        Spacing = 6;
        Children.Add(LineageNumbersPanel.Line("Succession", RuleBox, RuleHelp));
        Children.Add(LineageNumbersPanel.Line("Who", SexBox,
            "Men first: a son comes before every daughter, even an elder one. Men only: neither women nor those related through them. The same for women.\n"
            + "In a dynasty or an election, only the person counts, not their ancestors: with Men first, a woman comes only when no man can."));
        Children.Add(LineageNumbersPanel.Line("Youngest age", AgeBox, "How old one must be to take the office. 0: a baby may."));
        StackPanel ticks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        ticks.Children.Add(wedlockBox);
        ticks.Children.Add(adoptedBox);
        Children.Add(ticks);
        Show(null);

        RuleBox.SelectionChanged += (sender, e) => OnChoice();
        SexBox.SelectionChanged += (sender, e) => OnChoice();
        wedlockBox.IsCheckedChanged += (sender, e) => OnChoice();
        adoptedBox.IsCheckedChanged += (sender, e) => OnChoice();
        AgeBox.ValueChanged += (sender, e) =>
        {
            ageTyped = ageTyped || !filling;
            OnChoice();
        };
    }

    /// <summary>Tells that the user chose something else.</summary>
    public event EventHandler? Changed;

    /// <summary>The list of rules.</summary>
    public ComboBox RuleBox { get; } = new ComboBox { ItemsSource = LawWords.Rules, Width = 230 };

    /// <summary>The list "Who".</summary>
    public ComboBox SexBox { get; } = new ComboBox { ItemsSource = LawWords.Sexes, Width = 230 };

    /// <summary>The box "Youngest age".</summary>
    public NumericUpDown AgeBox { get; } = new NumericUpDown { Minimum = 0, Maximum = 10000, Increment = 1, FormatString = "0", Width = 110 };

    /// <summary>The law chosen in the boxes.</summary>
    public SuccessionLaw Law
    {
        get
        {
            return new SuccessionLaw
            {
                Rule = (SuccessionRule)RuleBox.SelectedIndex,
                Sexes = (SuccessionSexes)SexBox.SelectedIndex,
                OutOfWedlock = wedlockBox.IsChecked == true,
                Adopted = adoptedBox.IsChecked == true,
                YoungestAge = (int)(AgeBox.Value ?? 0),
                Extras = extras,
            };
        }
    }

    /// <summary>Fills the boxes; this is not told by Changed.</summary>
    /// <param name="law">A saved law, or null for the usual one.</param>
    public void Show(SuccessionLaw? law)
    {
        SuccessionLaw shown = law ?? new SuccessionLaw();
        filling = true;
        RuleBox.SelectedIndex = (int)shown.Rule;
        SexBox.SelectedIndex = (int)shown.Sexes;
        wedlockBox.IsChecked = shown.OutOfWedlock;
        adoptedBox.IsChecked = shown.Adopted;
        AgeBox.Value = shown.YoungestAge;
        extras = shown.Extras;
        ageTyped = law != null && law.YoungestAge != UsualAge(law);
        filling = false;
        EnableWhatCounts();
    }

    /// <summary>Puts the youngest age of the rule again, unless one was typed (the adult age may have changed).</summary>
    public void FollowRule()
    {
        if (ageTyped)
        {
            return;
        }

        filling = true;
        AgeBox.Value = UsualAge(Law);
        filling = false;
    }

    private int UsualAge(SuccessionLaw law)
    {
        return law.FollowsBlood ? 0 : adultAge();
    }

    private void OnChoice()
    {
        if (filling)
        {
            return;
        }

        FollowRule();
        EnableWhatCounts();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void EnableWhatCounts()
    {
        SuccessionLaw law = Law;
        wedlockBox.IsEnabled = law.FollowsBlood || law.FollowsDynasty;
        adoptedBox.IsEnabled = law.FollowsBlood;
    }
}
