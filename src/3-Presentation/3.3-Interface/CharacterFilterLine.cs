// CharacterFilterLine.cs (subset 3.3 Interface)
//
// WHAT: one condition of the Characters window's filter
// (CharacterFilterPanel.cs): "[Religion v] [Catholic v] [×]". The second
// part depends on the attribute's kind:
//   - category, yes/no: a list: any value, no value, then each value;
//   - number: two boxes, "from" and "to", both included; an empty or
//     unreadable box is no limit (as in the Functions window's years);
//   - text: a box; the value must contain what is typed.
// The rule itself is AttributeCondition (subset 1.9).

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One condition on an attribute, as controls (see the file header).</summary>
public sealed class CharacterFilterLine : UserControl
{
    private readonly ComboBox attributeBox = new ComboBox { MinWidth = 120, MaxWidth = 200 };
    private readonly StackPanel valueSlot = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
    private List<AttributeDefinition> offered = new List<AttributeDefinition>();
    private List<string> attributeNames = new List<string>();  // as in the first drop-down list
    private AttributeDefinition attribute;
    private bool filling;  // true while the controls are set by code, not by the user

    /// <summary>Creates a line for the first attribute offered, asking for any value.</summary>
    /// <param name="offered">The attributes to choose from (at least one).</param>
    public CharacterFilterLine(List<AttributeDefinition> offered)
    {
        ArgumentNullException.ThrowIfNull(offered);
        attribute = offered[0];
        Condition = new AttributeCondition(attribute.Id);
        attributeBox.SelectionChanged += (sender, e) =>
        {
            if (!filling && attributeBox.SelectedIndex >= 0)
            {
                attribute = this.offered[attributeBox.SelectedIndex];
                FillValueSlot(new AttributeCondition(attribute.Id));
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
        Button remove = new Button { Content = "×" };
        ToolTip.SetTip(remove, "Take this condition away");
        remove.Click += (sender, e) => Removed?.Invoke(this, EventArgs.Empty);

        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(attributeBox);
        line.Children.Add(valueSlot);
        line.Children.Add(remove);
        Content = line;
        Follow(offered);
        FillValueSlot(Condition);
    }

    /// <summary>Raised when the user changed the condition.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when the user pressed "×".</summary>
    public event EventHandler? Removed;

    /// <summary>The condition as the controls say.</summary>
    public AttributeCondition Condition { get; private set; }

    /// <summary>Brings the line up to date with the map's attributes, keeping the condition where it still makes sense.</summary>
    /// <param name="nowOffered">The attributes to choose from now.</param>
    /// <returns>False when this line's attribute is gone: the line must be taken away.</returns>
    public bool Follow(List<AttributeDefinition> nowOffered)
    {
        ArgumentNullException.ThrowIfNull(nowOffered);
        int index = nowOffered.FindIndex(known => known.Id == attribute.Id);
        if (index < 0)
        {
            return false;
        }

        filling = true;
        offered = nowOffered;
        List<string> names = nowOffered.ConvertAll(known => known.Name.Length > 0 ? known.Name : "(no name)");
        if (!CharacterFilterPanel.SameTexts(names, attributeNames))
        {
            attributeNames = names;
            attributeBox.ItemsSource = names;
        }

        attributeBox.SelectedIndex = index;
        filling = false;
        if (!ReferenceEquals(attribute, nowOffered[index]))
        {
            // The attribute was changed (a choice added, renamed or removed): its values again.
            attribute = nowOffered[index];
            FillValueSlot(Condition);
        }

        return true;
    }

    // Makes the controls of the second part (see the file header) and shows "wanted" in them.
    private void FillValueSlot(AttributeCondition wanted)
    {
        Condition = wanted;
        valueSlot.Children.Clear();
        if (ValueChoices.IsPicked(attribute))
        {
            FillWithList(wanted);
        }
        else if (attribute.Kind == AttributeKind.Number)
        {
            AddTypedBox("from", InWords(wanted.Lowest), 80, text => Condition with { Lowest = ReadLimit(text) });
            AddTypedBox("to", InWords(wanted.Highest), 80, text => Condition with { Highest = ReadLimit(text) });
        }
        else
        {
            AddTypedBox("contains...", wanted.TextPart, 160, text => Condition with { TextPart = text.Trim() });
        }
    }

    // "any value", "no value", then the attribute's own values.
    private void FillWithList(AttributeCondition wanted)
    {
        List<AttributeCondition> conditions = new List<AttributeCondition>
        {
            new AttributeCondition(attribute.Id),
            new AttributeCondition(attribute.Id) { NoValue = true },
        };
        List<string> names = new List<string> { "any value", "no value" };
        List<KeyValuePair<string, AttributeValue?>> values = ValueChoices.PickedValues(attribute);
        values.RemoveAt(0);  // "(none)", already here as "no value"
        foreach (KeyValuePair<string, AttributeValue?> value in values)
        {
            names.Add(value.Key);
            conditions.Add(new AttributeCondition(attribute.Id) { Is = value.Value });
        }

        int index = Math.Max(0, conditions.IndexOf(wanted));  // a removed choice becomes "any value"
        Condition = conditions[index];
        ComboBox picked = new ComboBox { ItemsSource = names, SelectedIndex = index, MinWidth = 120, MaxWidth = 200 };
        picked.SelectionChanged += (sender, e) =>
        {
            if (picked.SelectedIndex >= 0)
            {
                Condition = conditions[picked.SelectedIndex];
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
        valueSlot.Children.Add(picked);
    }

    // A box whose text changes the condition at each letter typed.
    private void AddTypedBox(string placeholder, string text, double width, Func<string, AttributeCondition> read)
    {
        TextBox box = new TextBox { PlaceholderText = placeholder, Text = text, Width = width };
        box.TextChanged += (sender, e) =>
        {
            AttributeCondition typed = read(box.Text ?? "");
            if (typed != Condition)
            {
                Condition = typed;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
        valueSlot.Children.Add(box);
    }

    private static double? ReadLimit(string text)
    {
        return AttributeColours.TryReadNumber(text, out double number) ? number : null;
    }

    private static string InWords(double? limit)
    {
        return limit == null ? "" : limit.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
