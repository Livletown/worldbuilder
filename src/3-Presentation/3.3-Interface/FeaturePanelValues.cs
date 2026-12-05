// FeaturePanelValues.cs (subset 3.3 Interface)
//
// WHAT: the part of the feature panel ("partial class") that shows and
// edits the selected CITY's values (step 10c), one row per attribute:
//   - category and yes/no: a list, "(none)" first;
//   - number and text: a box; Enter or leaving the box applies it (an
//     empty box removes the value; details in TypedValueBox.cs).
// Group families are left out: only provinces are placed in groups
// (SetCityValueCommand.cs says why).
//
// WHY: the project owner asked for attributes on cities. Cities use the
// same attributes as provinces, so a city coloured by an attribute's map
// mode means the same thing as a province of that colour. While a date is
// shown, a value set here holds from that date on, as for provinces.
//
// WHY EACH ROW REMEMBERS ITS CITY: like the attribute panel's rows, a row
// applies its value to the city it was made for, never to a city selected
// in between (for example when a click on the map ends the typing).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "values of the selected city" part of the feature panel (see the file header).</summary>
public sealed partial class FeaturePanel
{
    // The typed boxes shown now, retired before the panel is rebuilt.
    private readonly List<TypedValueBox> valueBoxes = new List<TypedValueBox>();

    /// <summary>Gives the selected city one value (or none) for one attribute, as one undoable command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="value">The value, or null to remove it.</param>
    /// <returns>What happened, or null when no city is selected.</returns>
    public CommandResult? SetCityValue(string attributeId, AttributeValue? value)
    {
        City? city = session?.Features.SelectedCity;
        return city == null ? null : SetValueOf(city.Id, attributeId, value);
    }

    private CommandResult? SetValueOf(string cityId, string attributeId, AttributeValue? value)
    {
        if (session == null)
        {
            return null;
        }

        EditingSession current = session;
        return RunGuarded(() => current.Editor.Execute(new SetCityValueCommand(attributeId, new[] { cityId }, value, current.Editor.Features)));
    }

    private void RetireValueBoxes()
    {
        foreach (TypedValueBox box in valueBoxes)
        {
            box.Retire();
        }

        valueBoxes.Clear();
    }

    private void AddCityValues(City city)
    {
        AttributeBook book = session!.Editor.Attributes;
        bool any = false;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind == AttributeKind.Groups || attribute.Kind == AttributeKind.FromNewerApp)
            {
                continue;
            }

            if (!any)
            {
                content.Children.Add(new TextBlock { Text = "Values of this city", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 6, 0, 0) });
                any = true;
            }

            content.Children.Add(MakeValueRow(city.Id, attribute, book.ValueOf(attribute.Id, city.Id)));
        }

        if (!any)
        {
            content.Children.Add(new TextBlock
            {
                Text = "Create an attribute (right panel) to give this city values; group families are for provinces only.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
            });
        }
    }

    private Control MakeValueRow(string cityId, AttributeDefinition attribute, AttributeValue? current)
    {
        Control editor;
        if (attribute.Kind == AttributeKind.Category || attribute.Kind == AttributeKind.YesNo)
        {
            editor = MakeListEditor(cityId, attribute, current);
        }
        else
        {
            string text = current != null ? AttributeColours.Describe(attribute, current) : "";
            TypedValueBox box = new TypedValueBox(text, "(none)", typed => ApplyTyped(cityId, attribute, typed), UndoOrRedo);
            valueBoxes.Add(box);
            editor = box.Box;
        }

        StackPanel row = new StackPanel { Spacing = 2 };
        row.Children.Add(new TextBlock { Text = attribute.Name.Length > 0 ? attribute.Name : "(no name)", Opacity = 0.8 });
        editor.HorizontalAlignment = HorizontalAlignment.Stretch;
        row.Children.Add(editor);
        return row;
    }

    // A category's choices or yes/no, "(none)" first (ValueChoices.cs).
    private ComboBox MakeListEditor(string cityId, AttributeDefinition attribute, AttributeValue? current)
    {
        List<string> names = new List<string>();
        List<AttributeValue?> values = new List<AttributeValue?>();
        foreach (KeyValuePair<string, AttributeValue?> entry in ValueChoices.PickedValues(attribute))
        {
            names.Add(entry.Key);
            values.Add(entry.Value);
        }

        ComboBox box = new ComboBox { ItemsSource = names, MinWidth = 150 };

        // Set before the handler is attached, so filling the list runs no command.
        box.SelectedIndex = values.IndexOf(current);
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                CommandResult? result = SetValueOf(cityId, attribute.Id, values[box.SelectedIndex]);
                if (result == null || !result.WasDone)
                {
                    // Refused: show the city as it really is, once this
                    // list has finished handling its own change.
                    Dispatcher.UIThread.Post(Rebuild);
                }
            }
        };
        return box;
    }

    // Applies a typed number or text; returns the text to show, or null when refused.
    private string? ApplyTyped(string cityId, AttributeDefinition attribute, string text)
    {
        string? problem = ValueChoices.ReadTyped(attribute, text, out AttributeValue? value);
        if (problem != null)
        {
            StatusMessage?.Invoke(this, problem);
            return null;
        }

        CommandResult? result = SetValueOf(cityId, attribute.Id, value);
        if (result == null || !result.WasDone)
        {
            return null;
        }

        return value == null ? "" : AttributeColours.Describe(attribute, value);
    }
}
