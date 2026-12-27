// GenerateFamiliesWindowAncestors.cs (subset 3.3 Interface)
//
// WHAT: another part of the GenerateFamiliesWindow class ("partial class"):
// "Ancestors", the first part of the choices: who begins the families.
//   - people of the map (the project owner's request, 0.77.0): each one
//     begins a family with their spouse, and the descendants of all of them
//     marry each other, like the lords of an oligarchy;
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
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Who begins the families, in the Generate families window (see the file header).</summary>
public sealed partial class GenerateFamiliesWindow
{
    private readonly List<string> ancestorIds = new List<string>();
    private readonly StackPanel ancestorLines = new StackPanel { Spacing = 2 };
    private readonly CheckBox giveDynasty = new CheckBox { Content = "Found a dynasty for those without one", IsChecked = true };
    private readonly TextBox ancestorBirth = new TextBox { PlaceholderText = "Ancestors born in", Width = 90 };
    private readonly TextBox familiesBox = new TextBox { PlaceholderText = "New families", Width = 70 };
    private readonly TextBox startBox = new TextBox { PlaceholderText = "First weddings in", Width = 90 };
    private readonly ComboBox ruleChoice = new ComboBox { Width = 200, ItemsSource = new[] { "The father's", "The mother's" }, SelectedIndex = 0 };
    private readonly TextBox labelBox = new TextBox { PlaceholderText = "Title of the dynasties", Text = "House", Width = 200 };
    private Control ancestorBirthLine = new Panel();
    private int ancestorsSuggestedFor;  // see SuggestForAncestors
    private string suggestedStart = "";

    // One drop-down list for each category attribute: 0 = none, 1 = drawn for each family, then its choices.
    private readonly List<(AttributeDefinition Attribute, ComboBox Box)> valueChoices = new List<(AttributeDefinition Attribute, ComboBox Box)>();

    private Control[] MakeAncestorsPart()
    {
        double shown = CharactersWindow.ShownNumber(session.Editor) ?? 0;
        familiesBox.Text = ancestorIds.Count == 0 ? "4" : "0";
        ancestorBirth.Text = shown.ToString(CultureInfo.InvariantCulture);

        List<Control> part = new List<Control>
        {
            InfoButton.Beside(new TextBlock { Text = "Ancestors from the map", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
                "Each one begins a family, with their husband or wife if they have one. With two ancestors or more, their descendants marry each other, "
                + "so that after some generations everyone descends from several of them. Two ancestors married to each other begin one family. "
                + "Children they already have stay as they are."),
            ancestorLines,
        };
        Button add = new Button { Content = "Add ancestors..." };
        add.Click += async (sender, e) =>
        {
            ObjectBrowser list = CharacterList.MakeChooser(session, person => !ancestorIds.Contains(person), several: true);
            AddAncestors(await CharacterChooserWindow.ChooseSeveralAsync(this, "Choose ancestors", list));
        };
        part.Add(add);
        part.Add(InfoButton.Beside(giveDynasty,
            "An ancestor who has no dynasty, and whose husband or wife has none, founds a new one with a name from your name lists. Their descendants already on the map join it too, except those who belong to a dynasty. Unticked, their descendants have no dynasty."));
        giveDynasty.IsCheckedChanged += (sender, e) =>
        {
            if (locked.Count > 0 && family != null)
            {
                locked.Clear();  // locked people belong, or not, to the dynasty founded before
                ShowOne(family);
            }
        };
        ancestorBirthLine = LineageNumbersPanel.Line("Ancestors without a birth year were born in", ancestorBirth);
        part.Add(ancestorBirthLine);

        part.Add(new TextBlock { Text = "New families", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        part.Add(LineageNumbersPanel.Line("New families (0 to 50)", familiesBox, "Families whose founders are made up. They marry each other and the ancestors' families."));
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

        ShowAncestors();
        return part.ToArray();
    }

    /// <summary>Adds ancestors and makes the families again (the "Add ancestors..." button, after the choice).</summary>
    /// <param name="characterIds">The people's IDs; nothing happens when there are none.</param>
    internal void AddAncestors(IReadOnlyList<string> characterIds)
    {
        if (characterIds.Count > 0)
        {
            ancestorIds.AddRange(characterIds);
            AncestorsChanged();
        }
    }

    private void AncestorsChanged()
    {
        // The slots of another ancestor's family mean other people; and "Keep"
        // must not add the old families when a wrong number stops the new ones.
        locked.Clear();
        family = null;
        families = null;
        founded = new List<FoundedDynasty>();
        previewLines.Children.Clear();
        summaryText.Text = "";
        ShowAncestors();
        SuggestForAncestors();
        GenerateFromSeedBox();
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

    // One line for each ancestor: "Aldric (1000 – 1060), House Alding, with Wenna (1003 – 1071)" and "Remove".
    private void ShowAncestors()
    {
        CharacterBook book = session.Editor.Characters;
        ancestorLines.Children.Clear();
        bool someoneUndated = false;
        foreach (string id in ancestorIds)
        {
            Character? person = book.Find(id);
            if (person == null)
            {
                continue;
            }

            someoneUndated |= person.Birth.Number == null;
            string words = WithYears(person);
            Lineage? lineage = book.FindLineage(person.LineageId);
            if (lineage != null)
            {
                words += ", " + lineage.FullName;
            }

            Character? partner = AncestorCouples.Of(book, new[] { id })[0].Partner;
            if (partner != null)
            {
                words += ", with " + WithYears(partner);
            }

            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Top };
            remove.Click += (sender, e) =>
            {
                ancestorIds.Remove(id);
                AncestorsChanged();
            };
            DockPanel line = new DockPanel();
            DockPanel.SetDock(remove, Dock.Right);
            line.Children.Add(remove);
            line.Children.Add(new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            ancestorLines.Children.Add(line);
        }

        if (ancestorLines.Children.Count == 0)
        {
            ancestorLines.Children.Add(new TextBlock { Text = "Nobody yet: every family is new.", Opacity = 0.75 });
        }

        ancestorBirthLine.IsVisible = someoneUndated;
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

    private static string WithYears(Character person)
    {
        return person.YearsText.Length > 0 ? person.ShownName + " (" + person.YearsText + ")" : person.ShownName;
    }
}
