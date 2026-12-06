// CharactersWindowAttributes.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// selected character's ATTRIBUTES (format 1.16, spec 1.1), such as
// "Religion: Pagan from the start, Catholic from 1080":
//   - one line per dated value, with "Remove"; the value in force at the
//     date shown is marked "(at the date shown)";
//   - a "Set a value" row: the attribute, the start (empty = from the
//     start), the value (picked from a list or typed), "Set"; a value set
//     at a start that already has one replaces it;
//   - "New attribute...", "Change 'Faith'..." and "Remove 'Faith'",
//     acting on the attribute chosen in the row, whose name they show (the
//     same window as for province attributes, with the four kinds that fit
//     people).
// With no date shown (the starting values), no value is marked: the map
// then uses only values "from the start" (FunctionMapModes.NumberLookedAt).
// Each button is one undo step (CharacterAttributeCommands.cs, subset 1.5).
//
// WHY HERE AND NOT IN THE SIDE PANEL: the side panel shows the selected
// provinces; a person's values belong with the person.
//
// HIDDEN ATTRIBUTES (format 1.11 "hidden"): left out of the row's list
// unless View > Show hidden is ticked; a person's existing values of a
// hidden attribute are still listed, so nothing is ever invisible here.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The attributes part of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    // The attribute chosen in the "Set a value" row, kept while the details are rebuilt.
    private string? chosenAttributeId;

    // "Change 'Faith'..." and "Remove 'Faith'": they name the chosen attribute,
    // so it is clear which one they act on (the review's advice).
    private Button? changeAttributeButton;
    private Button? removeAttributeButton;

    // The values, the "Set a value" row and the attribute buttons.
    private Control MakeAttributesArea(Character person)
    {
        StackPanel area = new StackPanel { Spacing = 4, Margin = new Thickness(0, 8, 0, 0) };
        area.Children.Add(Heading("Attributes"));  // CharactersWindowFamily.cs
        CharacterBook book = session.Editor.Characters;
        double? shown = ShownNumber(session.Editor);
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            List<CharacterValue> entries = person.ValuesOf(attribute.Id);
            CharacterValue? inForce = shown == null ? null : InForceEntry(entries, shown.Value);
            foreach (CharacterValue entry in entries)
            {
                bool marked = ReferenceEquals(entry, inForce);
                area.Children.Add(MakeValueLine(person, attribute, entry, marked));
            }
        }

        List<AttributeDefinition> offered = OfferedAttributes(book);
        if (offered.Count == 0)
        {
            area.Children.Add(new TextBlock
            {
                Text = "No character attribute yet. \"New attribute...\" makes one (for example Religion), shared by every person of this map.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.75,
            });
        }
        else
        {
            area.Children.Add(MakeSetValueRow(person, offered));
        }

        area.Children.Add(MakeAttributeButtons(offered));
        return area;
    }

    // "Religion  from 1080: Catholic (at the date shown)  [Remove]".
    private Control MakeValueLine(Character person, AttributeDefinition attribute, CharacterValue entry, bool marked)
    {
        DockPanel line = new DockPanel();
        Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 1) };
        remove.Click += (sender, e) => Run(new SetCharacterValueCommand(person.Id, attribute.Id, entry.From, null));
        DockPanel.SetDock(remove, Dock.Right);
        line.Children.Add(remove);
        string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
        string text = name + " " + entry.FromInWords + ": " + AttributeColours.Describe(attribute, entry.Value) + (marked ? " (at the date shown)" : "");
        line.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    // The entry in force at a number: the last of the sorted entries that has begun.
    private static CharacterValue? InForceEntry(List<CharacterValue> sortedEntries, double at)
    {
        CharacterValue? found = null;
        foreach (CharacterValue entry in sortedEntries)
        {
            if (entry.HasBegunAt(at))
            {
                found = entry;
            }
        }

        return found;
    }

    // The attributes the row offers: known kinds, hidden ones only when shown.
    private List<AttributeDefinition> OfferedAttributes(CharacterBook book)
    {
        List<AttributeDefinition> offered = new List<AttributeDefinition>();
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            if (attribute.Kind != AttributeKind.FromNewerApp && (!attribute.Hidden || session.ShowHidden))
            {
                offered.Add(attribute);
            }
        }

        if (offered.Find(attribute => attribute.Id == chosenAttributeId) == null)
        {
            chosenAttributeId = offered.Count > 0 ? offered[0].Id : null;
        }

        return offered;
    }

    // [Religion v] from [    ] [Catholic v] [Set]
    private Control MakeSetValueRow(Character person, List<AttributeDefinition> offered)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
        List<string> names = offered.ConvertAll(attribute => attribute.Name.Length > 0 ? attribute.Name : "(no name)");
        ComboBox attributeBox = new ComboBox { ItemsSource = names, MinWidth = 110, Margin = new Thickness(0, 0, 6, 4) };
        attributeBox.SelectedIndex = offered.FindIndex(attribute => attribute.Id == chosenAttributeId);
        TextBox fromBox = new TextBox { PlaceholderText = "from (empty: start)", Width = 130, Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(fromBox, "The number from which the value holds, on the history's scale (1080). Empty: the value the person has from the start.");
        ContentControl valueSlot = new ContentControl { Margin = new Thickness(0, 0, 6, 4) };
        Func<AttributeValue?>? readValue = null;  // reads the value control (null: none, or a typing problem shown)

        void FillValueSlot()
        {
            AttributeDefinition? attribute = offered.Find(known => known.Id == chosenAttributeId);
            readValue = null;
            valueSlot.Content = null;
            if (attribute == null)
            {
                return;
            }

            if (ValueChoices.IsPicked(attribute))
            {
                List<KeyValuePair<string, AttributeValue?>> values = ValueChoices.PickedValues(attribute);
                values.RemoveAt(0);  // "(none)": a value is taken away with its "Remove" button
                ComboBox picked = new ComboBox { ItemsSource = values.ConvertAll(pair => pair.Key), MinWidth = 110, SelectedIndex = values.Count > 0 ? 0 : -1 };
                valueSlot.Content = picked;
                readValue = () => picked.SelectedIndex >= 0 ? values[picked.SelectedIndex].Value : null;
            }
            else
            {
                TextBox typed = new TextBox { PlaceholderText = attribute.Kind == AttributeKind.Number ? "a number" : "a text", Width = 120 };
                valueSlot.Content = typed;
                readValue = () =>
                {
                    string? problem = ValueChoices.ReadTyped(attribute, typed.Text ?? "", out AttributeValue? value);
                    problemText.Text = problem ?? "";
                    return problem == null ? value : null;
                };
            }
        }

        attributeBox.SelectionChanged += (sender, e) =>
        {
            if (attributeBox.SelectedIndex >= 0)
            {
                chosenAttributeId = offered[attributeBox.SelectedIndex].Id;
                FillValueSlot();
                NameAttributeButtons(offered[attributeBox.SelectedIndex]);
            }
        };
        FillValueSlot();

        Button set = new Button { Content = "Set", Margin = new Thickness(0, 0, 0, 4) };
        set.Click += (sender, e) => SetChosenValue(person, fromBox.Text, readValue);
        row.Children.Add(attributeBox);
        row.Children.Add(fromBox);
        row.Children.Add(valueSlot);
        row.Children.Add(set);
        return row;
    }

    // Reads the row and runs the command (or says what is wrong).
    private void SetChosenValue(Character person, string? fromText, Func<AttributeValue?>? readValue)
    {
        if (chosenAttributeId == null || readValue == null)
        {
            return;
        }

        double? from = null;
        string trimmed = (fromText ?? "").Trim();
        if (trimmed.Length > 0)
        {
            if (!AttributeColours.TryReadNumber(trimmed, out double number))
            {
                problemText.Text = "'" + trimmed + "' is not a number: write for example 1080 or -250, or leave it empty for \"from the start\".";
                return;
            }

            from = number;
        }

        problemText.Text = "";
        AttributeValue? value = readValue();
        if (value == null)
        {
            if (problemText.Text.Length == 0)
            {
                problemText.Text = "Pick or type a value first (a value is taken away with its \"Remove\" button).";
            }

            return;
        }

        Run(new SetCharacterValueCommand(person.Id, chosenAttributeId, from, value));
    }

    // "New attribute...", "Change attribute...", "Remove attribute".
    private Control MakeAttributeButtons(List<AttributeDefinition> offered)
    {
        WrapPanel buttons = new WrapPanel { Orientation = Orientation.Horizontal };
        changeAttributeButton = null;  // the buttons of the details shown before are gone
        removeAttributeButton = null;
        Button create = new Button { Content = "New attribute...", Margin = new Thickness(0, 0, 6, 4) };
        create.Click += async (sender, e) =>
        {
            SaveTypedFields();
            AttributeDraft? draft = await AttributeDialog.AskAsync(this, null, forCharacters: true, nameLists: session.Names.Library.ListNames());
            if (draft != null)
            {
                AttributeDefinition made = draft.Build(null);
                chosenAttributeId = made.Id;
                Run(new AddCharacterAttributeCommand(made));
            }
        };
        buttons.Children.Add(create);
        AttributeDefinition? chosen = offered.Find(attribute => attribute.Id == chosenAttributeId);
        if (chosen == null)
        {
            return buttons;
        }

        Button change = new Button { Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(change, "Changes the attribute chosen in the row above: its name, choices, colours, tags.");
        change.Click += async (sender, e) =>
        {
            SaveTypedFields();
            AttributeDefinition? now = session.Editor.Characters.FindCharacterAttribute(chosenAttributeId);
            AttributeDraft? draft = now == null ? null : await AttributeDialog.AskAsync(this, now, forCharacters: true, nameLists: session.Names.Library.ListNames());
            if (draft != null)
            {
                Run(new ChangeCharacterAttributeCommand(draft.Build(now)));
            }
        };
        Button remove = new Button { Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(remove, "Removes the attribute chosen in the row above, and its values for every person. Ctrl+Z brings all back.");
        remove.Click += (sender, e) =>
        {
            if (chosenAttributeId != null)
            {
                Run(new RemoveCharacterAttributeCommand(chosenAttributeId));
            }
        };
        buttons.Children.Add(change);
        buttons.Children.Add(remove);
        changeAttributeButton = change;
        removeAttributeButton = remove;
        NameAttributeButtons(chosen);
        return buttons;
    }

    // Writes the chosen attribute's name on the Change and Remove buttons.
    private void NameAttributeButtons(AttributeDefinition chosen)
    {
        string name = "'" + (chosen.Name.Length > 0 ? chosen.Name : "(no name)") + "'";
        if (changeAttributeButton != null)
        {
            changeAttributeButton.Content = "Change " + name + "...";
        }

        if (removeAttributeButton != null)
        {
            removeAttributeButton.Content = "Remove " + name;
        }
    }
}
