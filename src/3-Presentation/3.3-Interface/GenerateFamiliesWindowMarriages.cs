// GenerateFamiliesWindowMarriages.cs (subset 3.3 Interface)
//
// WHAT: another part of the GenerateFamiliesWindow class ("partial class"):
// "Marriages", the second part of the choices: who marries whom.
//   - between the families generated: the share of the people marrying who
//     look there (0 % = separate families, 100 % = as tangled as possible),
//     and "Mix the ancestors": prefer spouses who bring other ancestors;
//   - with families already in the map (MapFamilyPicker.cs);
//   - which relatives may not marry (KinshipChooser.cs), and the dynasty of
//     new spouses from outside (none by default).
// It also reads all the choices of the window into one request.

using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Who marries whom, in the Generate families window (see the file header).</summary>
public sealed partial class GenerateFamiliesWindow
{
    private readonly MapFamilyPicker mapFamilies;
    private readonly TextBox betweenBox = new TextBox { PlaceholderText = "Who marry into another family (%)", Width = 70 };
    private readonly CheckBox mixBox = new CheckBox { Content = "Mix the ancestors" };
    private readonly KinshipChooser kinship = new KinshipChooser(
        "No marriage between the relatives picked below. Unticked, cousins may marry, but never brother and sister, nor uncle and niece. "
        + "With few families, avoiding distant cousins leaves nobody to marry after some generations.");
    private readonly ComboBox spouseLineage = new ComboBox { Width = 200 };
    private readonly List<string?> spouseLineageIds = new List<string?>();

    private Control[] MakeMarriagesPart()
    {
        betweenBox.Text = "50";  // with ancestors: see SuggestForAncestors
        return new[]
        {
            new TextBlock { Text = "Between the families generated", FontWeight = FontWeight.SemiBold },
            LineageNumbersPanel.Line("Marry another family (%)", betweenBox,
                "Of the people who marry, how many look for a spouse in another of the families generated here. 0: separate families. 100: as tangled as ages and kinship allow."),
            InfoButton.Beside(mixBox,
                "People prefer a spouse who descends from other ancestors than they do, so that the last generation shares as many ancestors as possible; two branches of one family may then marry too. "
                + "Each generation at most doubles the ancestors: 4 need 3 generations, 8 need 4."),
            mapFamilies,
            new TextBlock { Text = "Limits", FontWeight = FontWeight.SemiBold },
            kinship,
            MakeSpouseLineageLine(),
        };
    }

    // "New spouses' dynasty": None, or one of the map's lineages.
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

    // All the choices of the window, or null with the problem when a box holds a wrong number.
    private FamilySetRequest? ReadRequest(long seed, out string? problem)
    {
        LineageSettings? settings = numbers.ReadSettings(out problem);
        if (settings == null)
        {
            return null;
        }

        int most = FamilySetRequest.MostFamilies;
        int? count = ReadWhole(familiesBox, 0, most, ref problem);
        int? between = ReadWhole(betweenBox, 0, 100, ref problem);
        int? intoMap = ReadWhole(mapFamilies.PercentBox, 0, 100, ref problem);
        double? start = ReadYear(startBox, "The year of the first weddings", ref problem);
        double? born = ReadYear(ancestorBirth, "The ancestors' birth year", ref problem);
        if (count == null || between == null || intoMap == null || start == null || born == null)
        {
            return null;
        }

        if (count + ancestorIds.Count == 0 || count + ancestorIds.Count > most)
        {
            problem = "Ancestors and new families together must be from 1 to " + most + ".";
            return null;
        }

        CharacterBook book = session.Editor.Characters;
        return new FamilySetRequest(book, settings, seed, session.Names.Library)
        {
            AncestorIds = new List<string>(ancestorIds),
            AncestorBirthIfUnknown = born.Value,
            Families = count.Value,
            Start = start.Value,
            BetweenFamiliesPercent = between.Value,
            MixAncestors = mixBox.IsChecked == true,
            MapFamilyIds = mapFamilies.Ticked(),
            MapFamiliesPercent = intoMap.Value,
            AvoidedKinship = kinship.AvoidedKinship,
            SpouseLineageId = spouseLineageIds[spouseLineage.SelectedIndex],
            Rule = ruleChoice.SelectedIndex == 1 ? LineageRule.Mother : LineageRule.Father,
            Label = (labelBox.Text ?? "").Trim(),
            Values = ReadValues(),
            Colours = LineagesWindow.NewColours(book, count.Value + ancestorIds.Count),
            PickedList = session.Names.PickedList,
        };
    }

    // A whole number between two bounds, or null; the first problem met is kept.
    private static int? ReadWhole(TextBox box, int min, int max, ref string? problem)
    {
        if (int.TryParse((box.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) && number >= min && number <= max)
        {
            return number;
        }

        problem ??= "'" + box.PlaceholderText + "' must be a whole number from " + min + " to " + max + ".";
        return null;
    }

    // A year, or null; the first problem met is kept.
    private static double? ReadYear(TextBox box, string what, ref string? problem)
    {
        if (double.TryParse((box.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double year) && double.IsFinite(year))
        {
            return year;
        }

        problem ??= what + " must be a number, for example 1032.";
        return null;
    }
}
