// StatesWindowAttributes.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatesWindow class ("partial class"): the
// selected state's ATTRIBUTES (format 1.18, spec 2.4: laws, political
// system, everything), such as "Political system: Monarchy from the
// start, Republic from 1300":
//   - one line per dated value, with "Remove"; the value in force at the
//     date shown is marked "(at the date shown)";
//   - a "Set a value" row: the attribute, the start (empty = from the
//     start), the value (picked from a list or typed), "Set value"; a value set
//     at a start that already has one replaces it;
//   - "New state attribute...", "Change 'System'..." and "Remove
//     'System'", acting on the attribute chosen in the row, whose name
//     they show (the same window as for province attributes, with the four
//     kinds that fit states).
// State attributes are shared by every state of the map; each one is also
// a map mode under the States attribute (StateValueMapModes.cs, subset 1.9).
// Each button is one undo step (StateAttributeCommands.cs, subset 1.5).
// The layout follows the Characters window's attributes
// (CharactersWindowAttributes.cs), so both feel the same.
//
// HIDDEN ATTRIBUTES (format 1.11 "hidden"): left out of the row's list
// unless View > Show hidden is ticked; a state's existing values of a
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

/// <summary>The attributes part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    // The attribute chosen in the "Set a value" row, kept while the details are rebuilt.
    private string? chosenStateAttributeId;

    // "Change 'System'..." and "Remove 'System'": they name the chosen attribute.
    private Button? changeStateAttributeButton;
    private Button? removeStateAttributeButton;

    // The values, the "Set a value" row and the attribute buttons.
    private Control MakeStateAttributesArea(PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock { Text = "Attributes (laws, political system...):", FontWeight = FontWeight.SemiBold });
        CharacterBook book = session.Editor.Characters;
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        foreach (AttributeDefinition attribute in book.StateAttributes)
        {
            List<StateValue> entries = book.StateValuesOf(state.Id, attribute.Id);
            StateValue? inForce = shown == null ? null : InForceEntry(entries, shown.Value);
            foreach (StateValue entry in entries)
            {
                area.Children.Add(MakeStateValueLine(attribute, entry, ReferenceEquals(entry, inForce)));
            }
        }

        List<AttributeDefinition> offered = OfferedStateAttributes(book);
        if (offered.Count == 0)
        {
            // None at all, or all hidden (or of a newer app's kind): say which (the review's advice).
            string text = book.StateAttributes.Count == 0
                ? "No state attribute yet. \"New state attribute...\" makes one (for example Political system), shared by every state of this map"
                    + " and shown as a map mode."
                : "Every state attribute is hidden (View > Show hidden lists them here).";
            area.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Opacity = 0.75 });
        }
        else
        {
            area.Children.Add(MakeSetStateValueRow(state, offered));
        }

        area.Children.Add(MakeStateAttributeButtons(offered));
        return area;
    }

    // "Political system from 1300: Republic (at the date shown)  [Remove]".
    private Control MakeStateValueLine(AttributeDefinition attribute, StateValue entry, bool marked)
    {
        DockPanel line = new DockPanel();
        Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 1) };
        remove.Click += (sender, e) => Run(new SetStateValueCommand(entry.StateId, attribute.Id, entry.From, null));
        DockPanel.SetDock(remove, Dock.Right);
        line.Children.Add(remove);
        string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
        string text = name + " " + entry.FromInWords + ": " + AttributeColours.Describe(attribute, entry.Value) + (marked ? " (at the date shown)" : "");
        line.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    // The entry in force at a number: the last of the sorted entries that has begun.
    private static StateValue? InForceEntry(List<StateValue> sortedEntries, double at)
    {
        StateValue? found = null;
        foreach (StateValue entry in sortedEntries)
        {
            if (entry.HasBegunAt(at))
            {
                found = entry;
            }
        }

        return found;
    }

    // The attributes the row offers: known kinds, hidden ones only when shown.
    private List<AttributeDefinition> OfferedStateAttributes(CharacterBook book)
    {
        List<AttributeDefinition> offered = new List<AttributeDefinition>();
        foreach (AttributeDefinition attribute in book.StateAttributes)
        {
            if (attribute.Kind != AttributeKind.FromNewerApp && (!attribute.Hidden || session.ShowHidden))
            {
                offered.Add(attribute);
            }
        }

        if (offered.Find(attribute => attribute.Id == chosenStateAttributeId) == null)
        {
            chosenStateAttributeId = offered.Count > 0 ? offered[0].Id : null;
        }

        return offered;
    }

    // [Political system v] from [    ] [Republic v] [Set value]
    private Control MakeSetStateValueRow(PoliticalState state, List<AttributeDefinition> offered)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
        List<string> names = offered.ConvertAll(attribute => attribute.Name.Length > 0 ? attribute.Name : "(no name)");
        ComboBox attributeBox = new ComboBox { ItemsSource = names, MinWidth = 110, Margin = new Thickness(0, 0, 6, 4) };
        attributeBox.SelectedIndex = offered.FindIndex(attribute => attribute.Id == chosenStateAttributeId);
        TextBox fromBox = new TextBox { PlaceholderText = "from (empty: start)", Width = 130, Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(fromBox, "The number from which the value holds, on the history's scale (1300). Empty: the value the state has from the start.");
        ContentControl valueSlot = new ContentControl { Margin = new Thickness(0, 0, 6, 4) };
        Func<AttributeValue?>? readValue = ValueReaderFor(offered.Find(known => known.Id == chosenStateAttributeId), valueSlot);

        attributeBox.SelectionChanged += (sender, e) =>
        {
            if (attributeBox.SelectedIndex >= 0)
            {
                chosenStateAttributeId = offered[attributeBox.SelectedIndex].Id;
                readValue = ValueReaderFor(offered[attributeBox.SelectedIndex], valueSlot);
                NameStateAttributeButtons(offered[attributeBox.SelectedIndex]);
            }
        };

        // "Set value", not "Set": the links' row above already has a "Set" button.
        Button set = new Button { Content = "Set value", Margin = new Thickness(0, 0, 0, 4) };
        set.Click += (sender, e) => SetChosenStateValue(state, fromBox.Text, readValue);
        row.Children.Add(attributeBox);
        row.Children.Add(fromBox);
        row.Children.Add(valueSlot);
        row.Children.Add(set);
        return row;
    }

    // Puts the value control of an attribute in the slot (a list for
    // choices and yes/no, a box for numbers and texts) and gives back what
    // reads it: null when there is nothing to read, or when a typed value
    // is wrong (the problem is then shown under the details).
    private Func<AttributeValue?>? ValueReaderFor(AttributeDefinition? attribute, ContentControl valueSlot)
    {
        valueSlot.Content = null;
        if (attribute == null)
        {
            return null;
        }

        if (ValueChoices.IsPicked(attribute))
        {
            List<KeyValuePair<string, AttributeValue?>> values = ValueChoices.PickedValues(attribute);
            values.RemoveAt(0);  // "(none)": a value is taken away with its "Remove" button
            ComboBox picked = new ComboBox { ItemsSource = values.ConvertAll(pair => pair.Key), MinWidth = 110, SelectedIndex = values.Count > 0 ? 0 : -1 };
            valueSlot.Content = picked;
            return () => picked.SelectedIndex >= 0 ? values[picked.SelectedIndex].Value : null;
        }

        TextBox typed = new TextBox { PlaceholderText = attribute.Kind == AttributeKind.Number ? "a number" : "a text", Width = 120 };
        valueSlot.Content = typed;
        return () =>
        {
            string? problem = ValueChoices.ReadTyped(attribute, typed.Text ?? "", out AttributeValue? value);
            ShowProblem(problem ?? "");
            return problem == null ? value : null;
        };
    }

    // Reads the row and runs the command (or says what is wrong).
    private void SetChosenStateValue(PoliticalState state, string? fromText, Func<AttributeValue?>? readValue)
    {
        if (chosenStateAttributeId == null || readValue == null)
        {
            return;
        }

        // The state may be gone (undone in the main window while this window
        // was open): a value must never be written for a missing state.
        if (Current()?.FindState(state.Id) == null)
        {
            ShowProblem("This state no longer exists.");
            return;
        }

        double? from = null;
        string trimmed = (fromText ?? "").Trim();
        if (trimmed.Length > 0)
        {
            if (!AttributeColours.TryReadNumber(trimmed, out double number))
            {
                ShowProblem("'" + trimmed + "' is not a number: write for example 1300 or -250, or leave it empty for \"from the start\".");
                return;
            }

            from = number;
        }

        ShowProblem("");
        AttributeValue? value = readValue();
        if (value == null)
        {
            if (problemText.Text is null || problemText.Text.Length == 0)
            {
                ShowProblem("Pick or type a value first (a value is taken away with its \"Remove\" button).");
            }

            return;
        }

        Run(new SetStateValueCommand(state.Id, chosenStateAttributeId, from, value));
    }

    // "New state attribute...", "Change 'System'...", "Remove 'System'".
    private Control MakeStateAttributeButtons(List<AttributeDefinition> offered)
    {
        WrapPanel buttons = new WrapPanel { Orientation = Orientation.Horizontal };
        changeStateAttributeButton = null;  // the buttons of the details shown before are gone
        removeStateAttributeButton = null;
        Button create = new Button { Content = "New state attribute...", Margin = new Thickness(0, 0, 6, 4) };
        create.Click += async (sender, e) =>
        {
            AttributeDraft? draft = await AttributeDialog.AskAsync(this, null, nameLists: session.Names.Library.ListNames(), forStates: true);
            if (draft != null)
            {
                AttributeDefinition made = draft.Build(null);
                chosenStateAttributeId = made.Id;
                Run(new AddStateAttributeCommand(made));
            }
        };
        buttons.Children.Add(create);
        AttributeDefinition? chosen = offered.Find(attribute => attribute.Id == chosenStateAttributeId);
        if (chosen == null)
        {
            return buttons;
        }

        Button change = new Button { Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(change, "Changes the attribute chosen in the row above: its name, choices, colours, tags.");
        change.Click += async (sender, e) =>
        {
            AttributeDefinition? now = session.Editor.Characters.FindStateAttribute(chosenStateAttributeId);
            AttributeDraft? draft = now == null ? null : await AttributeDialog.AskAsync(this, now, nameLists: session.Names.Library.ListNames(), forStates: true);
            if (draft != null)
            {
                Run(new ChangeStateAttributeCommand(draft.Build(now)));
            }
        };
        Button remove = new Button { Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(remove, "Removes the attribute chosen in the row above, and its values for every state. Ctrl+Z brings all back.");
        remove.Click += (sender, e) =>
        {
            if (chosenStateAttributeId != null)
            {
                Run(new RemoveStateAttributeCommand(chosenStateAttributeId));
            }
        };
        buttons.Children.Add(change);
        buttons.Children.Add(remove);
        changeStateAttributeButton = change;
        removeStateAttributeButton = remove;
        NameStateAttributeButtons(chosen);
        return buttons;
    }

    // Writes the chosen attribute's name on the Change and Remove buttons.
    private void NameStateAttributeButtons(AttributeDefinition chosen)
    {
        string name = "'" + (chosen.Name.Length > 0 ? chosen.Name : "(no name)") + "'";
        if (changeStateAttributeButton != null)
        {
            changeStateAttributeButton.Content = "Change " + name + "...";
        }

        if (removeStateAttributeButton != null)
        {
            removeStateAttributeButton.Content = "Remove " + name;
        }
    }
}
