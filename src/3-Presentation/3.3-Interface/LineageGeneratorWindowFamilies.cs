// LineageGeneratorWindowFamilies.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineageGeneratorWindow class ("partial
// class"): "Marry into existing families" on the left side (the project
// owner's request, 0.70.0):
//   - the families (dynasties) of the map, each with a tick box and how
//     many of its members are free to marry; a search box when there are many;
//   - the share of the people marrying who look for a spouse there;
//   - which relatives may not marry (KinshipChooser.cs).
// Nothing is ticked at first: then every spouse is a new person, as before.
//
// WHY THE FOUNDER'S OWN FAMILY IS NOT IN THE LIST: a marriage always joins
// two different families (LineageGeneratorMatches.cs in subset 1.10), and
// the founder's children usually belong to the founder's family.
//
// WHY A FAMILY WITHOUT FREE MEMBERS IS GREYED, not left out: the user
// would otherwise look for it in vain.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The existing families to marry into, in the Generate family window (see the file header).</summary>
public sealed partial class LineageGeneratorWindow
{
    private const int SearchFrom = 8;  // fewer families are seen at once: no search box

    private readonly TextBox familiesPercent = new TextBox { PlaceholderText = "Who marry into these families (%)", Text = "50", Width = 70 };
    private readonly TextBox familySearch = new TextBox { PlaceholderText = "Search a family" };
    private readonly KinshipChooser kinship = new KinshipChooser(
        "No marriage between the relatives picked below. Unticked, cousins may marry, but never brother and sister, nor uncle and niece.");

    // One box for each family of the map but the founder's, in the order shown.
    private readonly List<(Lineage Family, CheckBox Box)> familyBoxes = new List<(Lineage Family, CheckBox Box)>();

    private Control MakeFamiliesArea()
    {
        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(InfoButton.Beside(
            new TextBlock { Text = "Marry into existing families", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
            "Tick the families whose unmarried members may marry the people generated. Free: never married, birth year and sex known. "
            + "They must also be of a fitting age and of another family than the person they marry. "
            + "They stay as they are: only the marriage is added. Nothing ticked: every spouse is a new person."));

        StackPanel lines = new StackPanel();
        CharacterBook book = session.Editor.Characters;
        List<Lineage> families = new List<Lineage>(book.Lineages);
        families.RemoveAll(family => family.Id == founder.LineageId);
        families.Sort((first, second) => string.Compare(first.ShownName, second.ShownName, StringComparison.CurrentCultureIgnoreCase));
        foreach (Lineage family in families)
        {
            CheckBox box = new CheckBox { Content = family.FullName };  // the count is added by ShowUnmarried
            familyBoxes.Add((family, box));
            lines.Children.Add(box);
        }

        if (families.Count == 0)
        {
            area.Children.Add(new TextBlock { Text = "This map has no other dynasty yet.", Opacity = 0.75, TextWrapping = TextWrapping.Wrap });
            return area;
        }

        if (families.Count >= SearchFrom)
        {
            familySearch.TextChanged += (sender, e) => FilterFamilies();
            area.Children.Add(familySearch);
        }

        area.Children.Add(new ScrollViewer { Content = lines, MaxHeight = 170, HorizontalAlignment = HorizontalAlignment.Stretch });
        area.Children.Add(MakeTickButtons());
        area.Children.Add(LineageNumbersPanel.Line("Marry into these families (%)", familiesPercent,
            "Of the people who marry, how many look for a spouse in the families ticked. Whoever finds nobody marries a new person."));
        area.Children.Add(kinship);
        return area;
    }

    // "Tick all" and "Untick all" act on the families the search shows.
    private Control MakeTickButtons()
    {
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach ((string words, bool ticked) in new[] { ("Tick all", true), ("Untick all", false) })
        {
            Button button = new Button { Content = words };
            button.Click += (sender, e) =>
            {
                foreach ((Lineage _, CheckBox box) in familyBoxes)
                {
                    if (box.IsVisible && box.IsEnabled)
                    {
                        box.IsChecked = ticked;
                    }
                }
            };
            buttons.Children.Add(button);
        }

        return buttons;
    }

    // Writes beside each family how many of its members could marry at the
    // marriage age of the numbers; called at each try, since that age may change.
    private void ShowUnmarried(LineageSettings settings)
    {
        List<string> all = new List<string>();
        foreach ((Lineage family, CheckBox _) in familyBoxes)
        {
            all.Add(family.Id);
        }

        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Character person in LineageGenerator.UnmarriedMembers(session.Editor.Characters, all, settings.MarriageAgeMin))
        {
            counts[person.LineageId!] = counts.GetValueOrDefault(person.LineageId!) + 1;
        }

        foreach ((Lineage family, CheckBox box) in familyBoxes)
        {
            int count = counts.GetValueOrDefault(family.Id);
            box.Content = family.FullName + (count == 0 ? " (nobody free)" : " (" + count.ToString(CultureInfo.InvariantCulture) + " free)");
            box.IsEnabled = count > 0 || box.IsChecked == true;  // a ticked family can always be unticked
        }
    }

    // Shows the families whose name contains the words typed; a tick stays when its line is hidden.
    private void FilterFamilies()
    {
        string typed = (familySearch.Text ?? "").Trim();
        foreach ((Lineage family, CheckBox box) in familyBoxes)
        {
            box.IsVisible = family.FullName.Contains(typed, StringComparison.CurrentCultureIgnoreCase);
        }
    }

    private List<string> TickedFamilies()
    {
        List<string> ids = new List<string>();
        foreach ((Lineage family, CheckBox box) in familyBoxes)
        {
            if (box.IsChecked == true)
            {
                ids.Add(family.Id);
            }
        }

        return ids;
    }

    // The share typed, or null with the problem in words.
    private int? ReadFamiliesPercent(out string? problem)
    {
        problem = null;
        if (int.TryParse((familiesPercent.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int share) && share >= 0 && share <= 100)
        {
            return share;
        }

        problem = "'" + familiesPercent.PlaceholderText + "' must be a whole number from 0 to 100.";
        return null;
    }
}
