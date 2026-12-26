// AttributeDialog.cs (subset 3.3 Interface)
//
// WHAT: the window to create or change an attribute: its name, its kind
// (category, number, text, yes/no, group family, states; fixed once
// created), and the kind's settings: the choices with their colours, the
// number scale, the yes/no colours, a family's levels and groups
// (AttributeDialogFamily.cs), or the kinds of link between states
// (AttributeDialogStates.cs, format 1.12). OK checks everything (AttributeDraft.cs) and closes.
// The same window makes CHARACTER attributes (format 1.16, "Religion"):
// then only the four kinds that can describe people are offered.
// Each choice may name a list of names (format 1.17, "Runian" -> "Runian
// names"), used by the Generate buttons; the drop-down list appears once
// the computer has name lists (Map > Name lists...).
//
// WHY BUILT IN CODE (no .axaml file): the rows change with the kind and
// with each added choice, which is easier to follow written as code.
// Colours are typed as "#rrggbb", with a small square showing the colour.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Creates or changes an attribute (see the file header). Example: <c>AttributeDraft? done = await AttributeDialog.AskAsync(window, null);</c>.</summary>
public sealed partial class AttributeDialog : Window
{
    private static readonly string[] KindNames =
    {
        "Category (choices with colours)", "Number (colour scale)", "Text", "Yes / no", "Nested groups (region > county > ...)",
        "States (states inside states, linked through history)",
    };

    private static readonly AttributeKind[] Kinds =
    {
        AttributeKind.Category, AttributeKind.Number, AttributeKind.Text, AttributeKind.YesNo, AttributeKind.Groups, AttributeKind.States,
    };

    private readonly AttributeDraft draft;
    private readonly bool forCharacters;  // true: a character attribute (four kinds only)
    private readonly bool forStates;  // true: a state attribute (format 1.18, four kinds only)
    private readonly AttributeDefinition? previous;  // the attribute as it is on the map, or null for a new one
    private readonly IReadOnlyList<string> nameLists;  // the name lists of this computer (format 1.17)
    private readonly StackPanel kindArea = new StackPanel { Spacing = 6 };
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap };

    private AttributeDialog(AttributeDraft draft, AttributeDefinition? previous, bool forCharacters, bool forStates, IReadOnlyList<string> nameLists)
    {
        this.nameLists = nameLists;
        this.draft = draft;
        this.previous = previous;
        this.forCharacters = forCharacters;
        this.forStates = forStates;
        string what = forCharacters ? "character attribute" : forStates ? "state attribute" : "attribute";
        Title = draft.IsEditing ? "Change " + what : "New " + what;
        Width = 680;
        SizeToContent = SizeToContent.Height;
        MaxHeight = 700;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 10 };
        content.Children.Add(new TextBlock { Text = "Name:" });
        TextBox nameBox = new TextBox
        {
            Text = draft.Name,
            PlaceholderText = forCharacters ? "For example Religion, Culture, Prestige"
                : forStates ? "For example Political system, Serfdom, Capital"
                : "For example Culture, Population, Coastal",
        };
        nameBox.TextChanged += (sender, e) => draft.Name = nameBox.Text ?? "";
        content.Children.Add(nameBox);
        content.Children.Add(MakeLabelsRow());
        content.Children.Add(MakeKindRow());
        content.Children.Add(kindArea);
        content.Children.Add(problemText);
        content.Children.Add(MakeButtons());
        Content = new ScrollViewer { Content = content };
        FillKindArea();
    }

    /// <summary>Shows the window and waits for OK or Cancel.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="existing">The attribute to change, or null to create one.</param>
    /// <param name="forCharacters">True for a character attribute (format 1.16): only category, number, text and yes/no are offered.</param>
    /// <param name="nameLists">The name lists of this computer, offered for each choice (format 1.17); null for none.</param>
    /// <param name="forStates">True for a state attribute (format 1.18): only category, number, text and yes/no are offered.</param>
    /// <param name="folders">A draft of the map's folders, for the lists of groups (format 1.30); null for none.</param>
    /// <returns>The checked draft after OK, or null after Cancel.</returns>
    public static async Task<AttributeDraft?> AskAsync(Window owner, AttributeDefinition? existing, bool forCharacters = false, IReadOnlyList<string>? nameLists = null,
        bool forStates = false, DraftFolders? folders = null)
    {
        AttributeDraft draft = existing == null ? new AttributeDraft() : AttributeDraft.From(existing);
        draft.Folders = folders ?? new DraftFolders(FolderBook.Empty);
        if (existing == null)
        {
            draft.AddChoice();
            draft.AddChoice();
            draft.AddLevel(true);
        }

        AttributeDialog dialog = new AttributeDialog(draft, existing, forCharacters, forStates, nameLists ?? new List<string>());
        bool? ok = await ToolWindows.AskAsync<bool?>(dialog, owner);
        return ok == true ? draft : null;
    }

    private Control MakeKindRow()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(new TextBlock { Text = "Kind:", VerticalAlignment = VerticalAlignment.Center });
        // People and states get the first four kinds only (groups and states gather provinces).
        int offered = forCharacters || forStates ? 4 : Kinds.Length;
        ComboBox kindBox = new ComboBox { ItemsSource = KindNames[..offered], SelectedIndex = System.Array.IndexOf(Kinds, draft.Kind) };
        if (draft.IsEditing)
        {
            // An attribute cannot change its kind (its values would no longer fit).
            kindBox.IsEnabled = false;
        }

        kindBox.SelectionChanged += (sender, e) =>
        {
            if (kindBox.SelectedIndex >= 0)
            {
                draft.Kind = Kinds[kindBox.SelectedIndex];
                FillKindArea();
            }
        };
        row.Children.Add(kindBox);
        return row;
    }

    private Control MakeButtons()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        Button ok = new Button { Content = "OK", IsDefault = true };
        ok.Click += (sender, e) =>
        {
            string? problem = draft.FindProblem();
            problemText.Text = problem ?? "";
            if (problem == null)
            {
                Close(true);
            }
        };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close(false);
        row.Children.Add(ok);
        row.Children.Add(cancel);
        return row;
    }

    // The settings of the chosen kind, rebuilt when the kind or the list of choices changes.
    private void FillKindArea()
    {
        kindArea.Children.Clear();
        if (draft.Kind == AttributeKind.Category)
        {
            kindArea.Children.Add(InfoButton.Line("Choices (name and colour):", "Removing a choice also clears it from the "
                + (forCharacters ? "people" : forStates ? "states" : "provinces") + " that have it (Ctrl+Z brings it back)."));
            foreach (ChoiceDraft choice in draft.Choices)
            {
                kindArea.Children.Add(MakeChoiceRow(choice));
            }

            Button add = new Button { Content = "Add a choice" };
            add.Click += (sender, e) =>
            {
                draft.AddChoice();
                FillKindArea();
            };
            kindArea.Children.Add(add);
        }
        else if (draft.Kind == AttributeKind.Number)
        {
            kindArea.Children.Add(InfoButton.Line("Colours from low to high:", "Values at or below the low end get the low colour; at or above the high end, the high colour; between them, a mix."));
            kindArea.Children.Add(MakeTextRow("Low end:", draft.LowText, text => draft.LowText = text));
            kindArea.Children.Add(MakeColourRow("Low colour:", draft.LowColourText, text => draft.LowColourText = text));
            kindArea.Children.Add(MakeTextRow("High end:", draft.HighText, text => draft.HighText = text));
            kindArea.Children.Add(MakeColourRow("High colour:", draft.HighColourText, text => draft.HighColourText = text));
        }
        else if (draft.Kind == AttributeKind.YesNo)
        {
            kindArea.Children.Add(MakeColourRow("Yes colour:", draft.YesColourText, text => draft.YesColourText = text));
            kindArea.Children.Add(MakeColourRow("No colour:", draft.NoColourText, text => draft.NoColourText = text));
        }
        else if (draft.Kind == AttributeKind.Groups)
        {
            FillFamilyArea();
        }
        else if (draft.Kind == AttributeKind.States)
        {
            FillStatesArea();  // AttributeDialogStates.cs
        }
        else
        {
            kindArea.Children.Add(InfoButton.Line("Free text", "The text is shown in the Selection tab. On the map, provinces with a text get one colour."));
        }
    }

    private Control MakeChoiceRow(ChoiceDraft choice)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        TextBox nameBox = new TextBox { Text = choice.Name, Width = 180, PlaceholderText = "Name, e.g. Breton" };
        nameBox.TextChanged += (sender, e) => choice.Name = nameBox.Text ?? "";
        row.Children.Add(nameBox);
        row.Children.Add(MakeColourEditor(choice.ColourText, text => choice.ColourText = text));

        // The list of names for this value (format 1.17), offered once the computer has lists.
        if (nameLists.Count > 0 || choice.NameList.Length > 0)
        {
            List<NameListChoices.Item> items = NameListChoices.Items(nameLists, choice.NameList);
            ComboBox names = new ComboBox { ItemsSource = items, SelectedIndex = NameListChoices.IndexOf(items, choice.NameList), Width = 150 };
            ToolTip.SetTip(names, "The list of names (World > Name lists...) that Generate uses for people and provinces with this value.");
            names.SelectionChanged += (sender, e) => choice.NameList = NameListChoices.ListOf(names.SelectedItem);
            row.Children.Add(names);
        }

        Button remove = new Button { Content = "Remove" };
        ToolTip.SetTip(remove, "Also clears it from the " + (forCharacters ? "people" : forStates ? "states" : "provinces") + " that have it (Ctrl+Z after OK brings it back).");
        remove.Click += (sender, e) =>
        {
            draft.Choices.Remove(choice);
            FillKindArea();
        };
        row.Children.Add(remove);
        return row;
    }

    private static Control MakeTextRow(string label, string text, System.Action<string> changed)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(new TextBlock { Text = label, Width = 90, VerticalAlignment = VerticalAlignment.Center });
        TextBox box = new TextBox { Text = text, Width = 140 };
        box.TextChanged += (sender, e) => changed(box.Text ?? "");
        row.Children.Add(box);
        return row;
    }

    private static Control MakeColourRow(string label, string text, System.Action<string> changed)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(new TextBlock { Text = label, Width = 90, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(MakeColourEditor(text, changed));
        return row;
    }

    /// <summary>A "#rrggbb" box and a small square that shows the colour as it is typed (also used by GroupListWindow).</summary>
    /// <param name="text">The colour to start with, for example "#3a7bd5".</param>
    /// <param name="changed">Called with the text at each change.</param>
    /// <returns>The box and the square, side by side.</returns>
    internal static Control MakeColourEditor(string text, System.Action<string> changed)
    {
        StackPanel editor = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        Border swatch = new Border { Width = 22, Height = 22, [!Border.BorderBrushProperty] = UiColours.Live(UiColours.SwatchLineBrush), BorderThickness = new Thickness(1) };
        TextBox box = new TextBox { Text = text, Width = 90 };
        box.TextChanged += (sender, e) =>
        {
            changed(box.Text ?? "");
            ShowSwatch(swatch, box.Text);
        };
        ShowSwatch(swatch, text);
        editor.Children.Add(box);
        editor.Children.Add(swatch);
        return editor;
    }

    private static void ShowSwatch(Border swatch, string? text)
    {
        swatch.Background = MapColour.TryParse(text?.Trim(), out MapColour colour)
            ? new SolidColorBrush(Color.FromRgb(colour.Red, colour.Green, colour.Blue))
            : Brushes.Transparent;
    }

    // Tags and "Hidden" (format 1.11), for every kind: to organise long
    // lists of attributes (the project owner's request after 0.18.0).
    private StackPanel MakeLabelsRow()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(new TextBlock { Text = "Tags:", VerticalAlignment = VerticalAlignment.Center });
        TextBox tagsBox = new TextBox { Text = draft.TagsText, Width = 220, PlaceholderText = "for example religion, draft" };
        tagsBox.TextChanged += (sender, e) => draft.TagsText = tagsBox.Text ?? "";
        ToolTip.SetTip(tagsBox, "Words separated by commas. The Tag list next to the map modes shows only one tag; View > Hide by tag... hides a whole tag.");
        row.Children.Add(tagsBox);
        CheckBox hidden = new CheckBox { Content = "Hidden", IsChecked = draft.Hidden };
        hidden.IsCheckedChanged += (sender, e) => draft.Hidden = hidden.IsChecked == true;
        ToolTip.SetTip(hidden, "Left out of the Map mode list and the Selection tab (View > List hidden items lists it again). Its values stay.");
        row.Children.Add(hidden);
        return row;
    }
}
