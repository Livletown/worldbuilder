// LineageGeneratorWindowSettings.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineageGeneratorWindow class ("partial
// class"): the left side, with
//   - the presets and the numbers of the generator (LineageNumbersPanel.cs,
//     shared with the window that makes several families);
//   - the founder's birth when it is not known (the generator needs a start);
//   - the lineage given to new spouses (none by default, spec 5.2);
//   - the families of the map to marry into (LineageGeneratorWindowFamilies.cs);
//   - "Names from": the name list for everyone made (NameListChooser.cs).

using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The settings side of the Generate family window (see the file header).</summary>
public sealed partial class LineageGeneratorWindow
{
    private readonly LineageNumbersPanel numbers;
    private readonly ComboBox spouseLineage = new ComboBox { Width = 200 };
    private readonly TextBox founderBirth = new TextBox { PlaceholderText = "Founder born in", Width = 90 };
    private readonly List<string?> spouseLineageIds = new List<string?>();

    /// <summary>The presets and numbers on the left (used by tests).</summary>
    internal LineageNumbersPanel Numbers
    {
        get { return numbers; }
    }

    private Control MakeSettingsArea()
    {
        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(numbers);
        if (founder.Birth.Number == null)
        {
            double shown = CharactersWindow.ShownNumber(session.Editor) ?? 0;
            founderBirth.Text = shown.ToString(CultureInfo.InvariantCulture);
            area.Children.Add(LineageNumbersPanel.Line(founder.ShownName + " has no birth year; born in", founderBirth));
        }

        area.Children.Add(MakeFamiliesArea());  // LineageGeneratorWindowFamilies.cs
        area.Children.Add(MakeSpouseLineageLine());
        area.Children.Add(new NameListChooser(session.Names));
        return area;
    }

    // "New spouses' lineage": None, or one of the map's lineages.
    private Control MakeSpouseLineageLine()
    {
        spouseLineageIds.Add(null);
        List<string> lineageNames = new List<string> { "None" };
        foreach (Lineage lineage in session.Editor.Characters.Lineages)
        {
            spouseLineageIds.Add(lineage.Id);
            lineageNames.Add(lineage.FullName);
        }

        spouseLineage.ItemsSource = lineageNames;
        spouseLineage.SelectedIndex = 0;
        return LineageNumbersPanel.Line("New spouses' dynasty", spouseLineage);
    }

    // The founder's birth typed in the box (used only when the founder has
    // none; it is part of what remakes a family, so a wrong one is said).
    private double? ReadFounderBirth(out string? problem)
    {
        problem = null;
        if (founder.Birth.Number != null)
        {
            return founder.Birth.Number;
        }

        string typed = (founderBirth.Text ?? "").Trim();
        if (double.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number))
        {
            return number;
        }

        problem = "The founder's birth year must be a number, for example 1032.";
        return null;
    }

    private string? SpouseLineageId()
    {
        int index = spouseLineage.SelectedIndex;
        return index >= 0 && index < spouseLineageIds.Count ? spouseLineageIds[index] : null;
    }
}
