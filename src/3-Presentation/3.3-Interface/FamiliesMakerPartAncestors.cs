// FamiliesMakerPartAncestors.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamiliesMakerPart class ("partial class"):
// the first part of the choices, "Ancestors" or "Families": who begins the families.
//   - people of the map (the project owner's request, 0.77.0): each one
//     begins a family with their spouse, and the descendants of all of them
//     marry each other, like the lords of an oligarchy (not in "Families
//     married at random");
//   - and/or NEW families, whose founders are made up: how many, from which
//     year, whose family the children join, and one drop-down list for each
//     category attribute (culture, religion...): nothing, one choice for
//     everyone, or one drawn for each family.
//
// Adding or taking out an ancestor makes the families again at once: the old
// preview would show families of people who are no longer in the list.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Who begins the families, in "Generate people" (see the file header).</summary>
internal sealed partial class FamiliesMakerPart
{
    private readonly List<string> ancestorIds;
    private readonly PeoplePicker ancestorPicker;
    private IReadOnlyList<FoundedDynasty> foundedBefore = new List<FoundedDynasty>();  // the dynasties the ancestors found in the preview
    private readonly CheckBox giveDynasty = new CheckBox { Content = "Found a dynasty for those without one", IsChecked = true };
    private readonly TextBox ancestorBirth = new TextBox { PlaceholderText = "Ancestors born in", Width = 90 };
    private readonly TextBox familiesBox = new TextBox { PlaceholderText = "New families", Width = 70 };
    private readonly TextBox startBox = new TextBox { PlaceholderText = "First weddings in", Width = 90 };
    private readonly ComboBox ruleChoice = new ComboBox { Width = 200, ItemsSource = new[] { "The father's", "The mother's" }, SelectedIndex = 0 };
    private Control ancestorBirthLine = new Panel();
    private int ancestorsSuggestedFor;  // see SuggestForAncestors
    private string suggestedStart = "";

    // One drop-down list for each category attribute: 0 = none, 1 = drawn for each family, then its choices.
    private readonly List<(AttributeDefinition Attribute, ComboBox Box)> valueChoices = new List<(AttributeDefinition Attribute, ComboBox Box)>();

    private Control[] MakeAncestorsPart()
    {
        double shown = CharactersWindow.ShownNumber(session.Editor) ?? 0;
        familiesBox.Text = atRandom ? "4" : "0";
        ancestorBirth.Text = shown.ToString(CultureInfo.InvariantCulture);
        ancestorBirthLine = LineageNumbersPanel.Line("Ancestors without a birth year were born in", ancestorBirth);
        List<Control> part = new List<Control>();
        if (!atRandom)
        {
            part.Add(InfoButton.Beside(new TextBlock { Text = "Ancestors from the map", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
                "Each one begins a family, with their husband or wife if they have one. With two ancestors or more, their descendants marry each other, "
                + "so that after some generations everyone descends from several of them. Two ancestors married to each other begin one family. "
                + "Children they already have stay as they are."));
            part.Add(ancestorPicker);
            part.Add(InfoButton.Beside(giveDynasty,
                "An ancestor who has no dynasty, and whose husband or wife has none, founds a new one with a name from your name lists. Their descendants already on the map join it too, except those who belong to a dynasty. Unticked, their descendants have no dynasty."));
            part.Add(ancestorBirthLine);
            part.Add(new TextBlock { Text = "New families", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        }

        part.Add(atRandom
            ? LineageNumbersPanel.Line("New families (1 to 50)", familiesBox, "Families whose founders are made up. They marry each other.")
            : LineageNumbersPanel.Line("New families (0 to 50)", familiesBox, "Families whose founders are made up. They marry each other and the ancestors' families."));
        part.Add(LineageNumbersPanel.Line("First weddings in (year)", startBox));
        string ruleInfo = "The rule of each new dynasty. New founders are men for the father's family, women for the mother's. When that parent comes from outside, the children join the other parent's family.";
        part.Add(LineageNumbersPanel.Line("Children join the family of", ruleChoice, ruleInfo));
        foreach (AttributeDefinition attribute in session.Editor.Characters.CharacterAttributes)
        {
            if (attribute.Kind == AttributeKind.Category && attribute.Choices.Count > 0)
            {
                part.Add(MakeValueLine(attribute));
            }
        }

        ShowUndatedLine();
        return part.ToArray();
    }

    /// <summary>Adds ancestors and makes the families again (the "Add people..." button, after the choice).</summary>
    /// <param name="characterIds">The people's IDs; nothing happens when there are none.</param>
    internal void AddAncestors(IReadOnlyList<string> characterIds)
    {
        ancestorPicker.Add(characterIds);
    }

    private void AncestorsChanged()
    {
        // The slots of another ancestor's family mean other people.
        locked.Clear();
        family = null;
        families = null;
        foundedBefore = new List<FoundedDynasty>();
        ShowUndatedLine();
        SuggestForAncestors();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Fills the boxes with numbers that suit the ancestors, once when the first
    // one is chosen and once when there are two: the aim is then descendants
    // they share. Boxes the user has changed are left as they are.
    private void SuggestForAncestors()
    {
        if ((startBox.Text ?? "") == suggestedStart)
        {
            suggestedStart = FirstWedding(CharactersWindow.ShownNumber(session.Editor) ?? 0).ToString(CultureInfo.InvariantCulture);
            startBox.Text = suggestedStart;
        }

        if (ancestorIds.Count > 0 && ancestorsSuggestedFor == 0)
        {
            mixBox.IsChecked = true;
            betweenBox.Text = betweenBox.Text == "50" ? "100" : betweenBox.Text;
        }

        if (ancestorIds.Count > 1 && ancestorsSuggestedFor < 2)
        {
            numbers.StartWithLargeFamilies();
        }

        ancestorsSuggestedFor = Math.Max(ancestorsSuggestedFor, ancestorIds.Count);
    }

    // "Aldric (1000 – 1060), House Alding, with Wenna (1003 – 1071)".
    private string DescribeAncestor(Character person)
    {
        CharacterBook book = session.Editor.Characters;
        string words = WithYears(person);
        Lineage? lineage = book.FindLineage(person.LineageId);
        if (lineage != null)
        {
            words += ", " + lineage.FullName;
        }

        Character? partner = AncestorCouples.Of(book, new[] { person.Id })[0].Partner;
        return partner == null ? words : words + ", with " + WithYears(partner);
    }

    // The box for a birth year is only there when an ancestor has none.
    private void ShowUndatedLine()
    {
        CharacterBook book = session.Editor.Characters;
        ancestorBirthLine.IsVisible = ancestorIds.Exists(id => book.Find(id)?.Birth.Number == null);
    }

    // The year at which new families begin at first: the ancestors' weddings
    // when there are some, so that all begin together, else the date shown.
    private double FirstWedding(double shown)
    {
        double? first = null;
        LineageSettings usual = numbers.ReadSettings(out _) ?? LineageSettings.Medieval;
        foreach (AncestorCouple couple in AncestorCouples.Of(session.Editor.Characters, ancestorIds))
        {
            double? wedding = couple.Marriage?.Married.Number ?? couple.Founder.Birth.Number + usual.MarriageAgeMin;
            if (wedding != null && (first == null || wedding < first))
            {
                first = wedding;
            }
        }

        return first ?? shown;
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

    // "Harold II (1024 – 1090)"; the number of a ruler comes from the map, which knows the offices.
    private string WithYears(Character person)
    {
        string name = session.Editor.Characters.ShortNameOf(person);
        return person.YearsText.Length > 0 ? name + " (" + person.YearsText + ")" : name;
    }
}
