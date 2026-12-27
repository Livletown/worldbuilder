// MapFamilyPicker.cs (subset 3.3 Interface)
//
// WHAT: "Marry into existing families" in the Generate families window (the
// project owner's request, 0.70.0): the families (dynasties) of the map,
// each with a tick box and how many of its members are free to marry; a
// search box when there are many; the share of the people who look there.
// Nothing is ticked at first: then every spouse from outside is a new person.
//
// WHY A FAMILY WITHOUT FREE MEMBERS IS GREYED, not left out: the user
// would otherwise look for it in vain.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Ticks the map's families that generated people may marry into (see the file header).</summary>
public sealed class MapFamilyPicker : StackPanel
{
    private const int SearchFrom = 8;  // fewer families are seen at once: no search box

    private readonly TextBox search = new TextBox { PlaceholderText = "Search a family" };

    // One box for each family of the map, in the order shown.
    private readonly List<(Lineage Family, CheckBox Box)> boxes = new List<(Lineage Family, CheckBox Box)>();

    /// <summary>Makes the list.</summary>
    /// <param name="book">The map's characters.</param>
    public MapFamilyPicker(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        Spacing = 6;
        Children.Add(InfoButton.Beside(
            new TextBlock { Text = "Marry into existing families", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
            "Tick the families whose free members may marry the people generated. Free: never married, birth year and sex known. "
            + "They must also be of a fitting age and of another family than the person they marry. "
            + "They stay as they are: only the marriage is added. Nothing ticked: every spouse from outside is a new person."));
        List<Lineage> families = new List<Lineage>(book.Lineages);
        families.Sort((first, second) => string.Compare(first.ShownName, second.ShownName, StringComparison.CurrentCultureIgnoreCase));
        if (families.Count == 0)
        {
            Children.Add(new TextBlock { Text = "This map has no dynasty yet.", Opacity = 0.75, TextWrapping = TextWrapping.Wrap });
            return;
        }

        StackPanel lines = new StackPanel();
        foreach (Lineage family in families)
        {
            CheckBox box = new CheckBox { Content = family.FullName };  // the count is added by ShowFree
            boxes.Add((family, box));
            lines.Children.Add(box);
        }

        if (families.Count >= SearchFrom)
        {
            search.TextChanged += (sender, e) => Filter();
            Children.Add(search);
        }

        Children.Add(new ScrollViewer { Content = lines, MaxHeight = 220, HorizontalAlignment = HorizontalAlignment.Stretch });
        Children.Add(MakeTickButtons());
        Children.Add(LineageNumbersPanel.Line("Marry into these families (%)", PercentBox,
            "Of the people who marry someone from outside the families generated, how many look in the families ticked. Whoever finds nobody marries a new person."));
    }

    /// <summary>The box of the share of the people who look in these families.</summary>
    internal TextBox PercentBox { get; } = new TextBox { PlaceholderText = "Who marry into these families (%)", Text = "50", Width = 70 };

    /// <summary>The lineage IDs of the families ticked.</summary>
    /// <returns>A new list.</returns>
    public List<string> Ticked()
    {
        List<string> ids = new List<string>();
        foreach ((Lineage family, CheckBox box) in boxes)
        {
            if (box.IsChecked == true)
            {
                ids.Add(family.Id);
            }
        }

        return ids;
    }

    /// <summary>
    /// Writes beside each family how many of its members could marry; called
    /// at each try, since the marriage age may change.
    /// </summary>
    /// <param name="book">The map's characters.</param>
    /// <param name="marriageAge">The youngest marriage age.</param>
    public void ShowFree(CharacterBook book, int marriageAge)
    {
        List<string> all = new List<string>();
        foreach ((Lineage family, CheckBox _) in boxes)
        {
            all.Add(family.Id);
        }

        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Character person in MapSpouses.UnmarriedMembers(book, all, marriageAge))
        {
            counts[person.LineageId!] = counts.GetValueOrDefault(person.LineageId!) + 1;
        }

        foreach ((Lineage family, CheckBox box) in boxes)
        {
            int count = counts.GetValueOrDefault(family.Id);
            box.Content = family.FullName + (count == 0 ? " (nobody free)" : " (" + count.ToString(CultureInfo.InvariantCulture) + " free)");
            box.IsEnabled = count > 0 || box.IsChecked == true;  // a ticked family can always be unticked
        }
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
                foreach ((Lineage _, CheckBox box) in boxes)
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

    // Shows the families whose name contains the words typed; a tick stays when its line is hidden.
    private void Filter()
    {
        string typed = (search.Text ?? "").Trim();
        foreach ((Lineage family, CheckBox box) in boxes)
        {
            box.IsVisible = family.FullName.Contains(typed, StringComparison.CurrentCultureIgnoreCase);
        }
    }
}
