// KinshipChooser.cs (subset 3.3 Interface)
//
// WHAT: "No marriages between relatives" and, below it, up to which kinship
// ("Second cousins and closer"). Without the tick cousins may marry, as in
// many real dynasties, but never brother and sister.
//
// WHY ITS OWN CONTROL: both windows that generate people use it: Generate
// families (FamilySetWindowOptions.cs) and Generate family
// (LineageGeneratorWindowFamilies.cs).

using System.Collections.Generic;
using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses which relatives may not marry (see the file header).</summary>
public sealed class KinshipChooser : StackPanel
{
    // The kinships that can be avoided, in words, with their count in
    // generations up to the shared ancestor (see Kinship.cs in subset 1.9).
    private static readonly (string Words, int Generations)[] Kinships =
    {
        ("First cousins and closer", 2),
        ("Second cousins and closer", 3),
        ("Third cousins and closer", 4),
        ("Any common ancestor", int.MaxValue),
    };

    private readonly CheckBox avoidBox = new CheckBox { Content = "No marriages between relatives" };
    private readonly ComboBox kinshipChoice = new ComboBox { Width = 210, IsEnabled = false };

    /// <summary>Makes the two lines, unticked, with second cousins picked for when it is ticked.</summary>
    /// <param name="info">The explanation behind the "i" of the tick box.</param>
    public KinshipChooser(string info)
    {
        Spacing = 6;
        List<string> kinships = new List<string>();
        foreach ((string words, int _) in Kinships)
        {
            kinships.Add(words);
        }

        kinshipChoice.ItemsSource = kinships;
        kinshipChoice.SelectedIndex = 1;
        avoidBox.IsCheckedChanged += (sender, e) => kinshipChoice.IsEnabled = avoidBox.IsChecked == true;
        Children.Add(InfoButton.Beside(avoidBox, info));
        Children.Add(LineageNumbersPanel.Line("Relatives who may not marry", kinshipChoice));
    }

    /// <summary>The choice in generations up to the shared ancestor: 1 when unticked (only brother and sister), 3 for second cousins...</summary>
    public int AvoidedKinship
    {
        get { return avoidBox.IsChecked == true ? Kinships[kinshipChoice.SelectedIndex].Generations : 1; }
    }
}
