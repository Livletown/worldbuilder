// ValueChoices.cs (subset 3.3 Interface)
//
// WHAT: how a user gives an attribute a value, shared by the panel's value
// rows (AttributePanelValues.cs) and the "Set a value over dates" window
// (SpanDialog.cs):
//   - category and yes/no: picked from a list, "(none)" first;
//   - states (format 1.12): the same, favourites first, then by name
//     (StateListing.cs); the full searchable list is the States window;
//   - number and text: typed in a box; an empty box means "no value".
//
// WHY ONE PLACE: the review of step 10 found the same rule written twice;
// two copies could slowly drift apart.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The values offered for an attribute, and how a typed value is read (see the file header).</summary>
public static class ValueChoices
{
    /// <summary>True when the attribute's value is picked from a list (category, yes/no, states), false when it is typed.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>True for a list.</returns>
    public static bool IsPicked(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return attribute.Kind == AttributeKind.Category || attribute.Kind == AttributeKind.YesNo || attribute.Kind == AttributeKind.States;
    }

    /// <summary>The values offered in a list: "(none)" first, then the choices (or yes and no).</summary>
    /// <param name="attribute">A category, yes/no or states attribute.</param>
    /// <param name="showHidden">False to leave out hidden states (format 1.11 "hidden"), as other lists do when hidden things are not shown.</param>
    /// <param name="keep">A value listed even when hidden (the value in use), or null.</param>
    /// <returns>Names and values, in the same order (the value of "(none)" is null).</returns>
    public static List<KeyValuePair<string, AttributeValue?>> PickedValues(AttributeDefinition attribute, bool showHidden = true, AttributeValue? keep = null)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        List<KeyValuePair<string, AttributeValue?>> result = new List<KeyValuePair<string, AttributeValue?>>();
        result.Add(new KeyValuePair<string, AttributeValue?>("(none)", null));
        if (attribute.Kind == AttributeKind.Category)
        {
            foreach (CategoryChoice choice in attribute.Choices)
            {
                string name = choice.Name.Length > 0 ? choice.Name : "(a choice without a name)";
                result.Add(new KeyValuePair<string, AttributeValue?>(name, AttributeValue.FromChoice(choice.Id)));
            }
        }
        else if (attribute.Kind == AttributeKind.States)
        {
            foreach (GroupRow row in StateListing.Arrange(StateListing.RowsOf(attribute), "", GroupOrder.NameAToZ))
            {
                AttributeValue value = AttributeValue.FromState(row.Id);
                if (row.Hidden && !showHidden && !value.Equals(keep))
                {
                    continue;
                }

                result.Add(new KeyValuePair<string, AttributeValue?>(GroupListing.ShortLabel(row), AttributeValue.FromState(row.Id)));
            }
        }
        else if (attribute.Kind == AttributeKind.YesNo)
        {
            result.Add(new KeyValuePair<string, AttributeValue?>("yes", AttributeValue.FromYesNo(true)));
            result.Add(new KeyValuePair<string, AttributeValue?>("no", AttributeValue.FromYesNo(false)));
        }

        return result;
    }

    /// <summary>Reads a typed number or text. An empty box means "no value".</summary>
    /// <param name="attribute">A number or text attribute.</param>
    /// <param name="text">What the user typed.</param>
    /// <param name="value">The value read (null for "no value").</param>
    /// <returns>Null when the text is right; otherwise what is wrong, in plain words.</returns>
    public static string? ReadTyped(AttributeDefinition attribute, string text, out AttributeValue? value)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        ArgumentNullException.ThrowIfNull(text);
        value = null;
        if (attribute.Kind == AttributeKind.Text)
        {
            value = text.Length > 0 ? AttributeValue.FromText(text) : null;
            return null;
        }

        if (text.Trim().Length == 0)
        {
            return null;
        }

        if (!AttributeColours.TryReadNumber(text, out double number))
        {
            return "'" + text + "' is not a number (write for example 12000 or 3.5).";
        }

        value = AttributeValue.FromNumber(number);
        return null;
    }
}
