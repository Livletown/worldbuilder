// FamilySetWindowOptions.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilySetWindow class ("partial class"): the
// choices that only several families have:
//   - how many families, and the year of the first weddings;
//   - the share of the people marrying who look for a spouse in another
//     family (0 % = separate families, 100 % = as tangled as possible);
//   - "Avoid consanguinity": no marriage between relatives, up to the
//     kinship picked beside it. Without it cousins may marry, as in many
//     real dynasties, but never brother and sister;
//   - whose family the children join, and the word before the names ("House");
//   - one drop-down list for each category attribute of the characters
//     (culture, religion...): nothing, one choice for everyone, or one
//     drawn for each family;
//   - "Names from": the name list for everyone made (NameListChooser.cs).

using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choices of the Generate families window (see the file header).</summary>
public sealed partial class FamilySetWindow
{
    // The kinships that can be avoided, in words, with their count for
    // FamilySetRequest.AvoidedKinship (see Kinship.cs in subset 1.9).
    private static readonly (string Words, int Generations)[] Kinships =
    {
        ("First cousins and closer", 2),
        ("Second cousins and closer", 3),
        ("Third cousins and closer", 4),
        ("Any common ancestor", int.MaxValue),
    };

    private readonly TextBox familiesBox = new TextBox { PlaceholderText = "Families", Text = "4", Width = 70 };
    private readonly TextBox startBox = new TextBox { PlaceholderText = "First weddings in", Width = 90 };
    private readonly TextBox betweenBox = new TextBox { PlaceholderText = "Who marry into another family (%)", Text = "50", Width = 70 };
    private readonly CheckBox avoidBox = new CheckBox { Content = "No marriages between relatives" };
    private readonly ComboBox kinshipChoice = new ComboBox { Width = 210, IsEnabled = false };
    private readonly ComboBox ruleChoice = new ComboBox { Width = 200, ItemsSource = new[] { "The father's", "The mother's" }, SelectedIndex = 0 };
    private readonly TextBox labelBox = new TextBox { PlaceholderText = "Title of the dynasties", Text = "House", Width = 200 };

    // One drop-down list for each category attribute: 0 = none, 1 = drawn for each family, then its choices.
    private readonly List<(AttributeDefinition Attribute, ComboBox Box)> valueChoices = new List<(AttributeDefinition Attribute, ComboBox Box)>();

    private Control MakeOptionsArea()
    {
        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(new TextBlock { Text = "Families", FontWeight = FontWeight.SemiBold });
        area.Children.Add(LineageNumbersPanel.Line("Number of families (2 to 50)", familiesBox));
        startBox.Text = (CharactersWindow.ShownNumber(session.Editor) ?? 0).ToString(CultureInfo.InvariantCulture);
        area.Children.Add(LineageNumbersPanel.Line("First weddings in (year)", startBox));
        string betweenInfo = "Of the people who marry, how many look for a spouse in another of these families. 0: separate families. 100: as tangled as ages and kinship allow.";
        area.Children.Add(LineageNumbersPanel.Line("Marry another family (%)", betweenBox, betweenInfo));

        List<string> kinships = new List<string>();
        foreach ((string words, int _) in Kinships)
        {
            kinships.Add(words);
        }

        kinshipChoice.ItemsSource = kinships;
        kinshipChoice.SelectedIndex = 1;
        string avoidInfo = "No marriage between the relatives picked below. Unticked, cousins may marry, but never brother and sister.";
        avoidBox.IsCheckedChanged += (sender, e) => kinshipChoice.IsEnabled = avoidBox.IsChecked == true;
        area.Children.Add(InfoButton.Beside(avoidBox, avoidInfo));
        area.Children.Add(LineageNumbersPanel.Line("Relatives who may not marry", kinshipChoice));

        string ruleInfo = "The rule of each new dynasty. The founder is a man for the father's family, a woman for the mother's. When that parent comes from outside, the children join the other parent's family.";
        area.Children.Add(LineageNumbersPanel.Line("Children join the family of", ruleChoice, ruleInfo));
        area.Children.Add(LineageNumbersPanel.Line("Title of the dynasties", labelBox));
        foreach (AttributeDefinition attribute in session.Editor.Characters.CharacterAttributes)
        {
            if (attribute.Kind == AttributeKind.Category && attribute.Choices.Count > 0)
            {
                area.Children.Add(MakeValueLine(attribute));
            }
        }

        area.Children.Add(new NameListChooser(session.Names));
        return area;
    }

    // "Culture": None, Random for each family, Runian, Norman...
    private Control MakeValueLine(AttributeDefinition attribute)
    {
        List<string> items = new List<string> { "None", "Random for each family" };
        foreach (CategoryChoice choice in attribute.Choices)
        {
            items.Add(choice.Name);
        }

        ComboBox box = new ComboBox { Width = 200, ItemsSource = items, SelectedIndex = 0 };
        valueChoices.Add((attribute, box));
        return LineageNumbersPanel.Line(attribute.Name, box);
    }

    // The choices on the left, or null with the problem when a box holds a wrong number.
    private FamilySetRequest? ReadRequest(long seed, out string? problem)
    {
        LineageSettings? settings = numbers.ReadSettings(out problem);
        if (settings == null)
        {
            return null;
        }

        int? count = ReadWhole(familiesBox, FamilySetRequest.FewestFamilies, FamilySetRequest.MostFamilies, ref problem);
        int? share = ReadWhole(betweenBox, 0, 100, ref problem);
        bool startIsNumber = double.TryParse((startBox.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double start) && double.IsFinite(start);
        if (!startIsNumber)
        {
            problem ??= "The year of the first weddings must be a number, for example 1032.";
        }

        if (count == null || share == null || !startIsNumber)
        {
            return null;
        }

        CharacterBook book = session.Editor.Characters;
        return new FamilySetRequest(book, settings, seed, session.Names.Library)
        {
            Families = count.Value,
            Start = start,
            BetweenFamiliesPercent = share.Value,
            AvoidedKinship = avoidBox.IsChecked == true ? Kinships[kinshipChoice.SelectedIndex].Generations : 1,
            Rule = ruleChoice.SelectedIndex == 1 ? LineageRule.Mother : LineageRule.Father,
            Label = (labelBox.Text ?? "").Trim(),
            Values = ReadValues(),
            Colours = LineagesWindow.NewColours(book, count.Value),
            PickedList = session.Names.PickedList,
        };
    }

    // The values picked for the attributes ("None" gives nothing).
    private List<FamilySetValue> ReadValues()
    {
        List<FamilySetValue> values = new List<FamilySetValue>();
        foreach ((AttributeDefinition attribute, ComboBox box) in valueChoices)
        {
            if (box.SelectedIndex == 1)
            {
                values.Add(new FamilySetValue(attribute.Id, null));
            }
            else if (box.SelectedIndex > 1)
            {
                values.Add(new FamilySetValue(attribute.Id, attribute.Choices[box.SelectedIndex - 2].Id));
            }
        }

        return values;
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
}
