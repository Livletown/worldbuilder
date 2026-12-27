// FamilyFilterLine.cs (subset 3.3 Interface)
//
// WHAT: the family and the office in the filter of the lists of people
// (ObjectFilterPanel.cs, the project owner's request, 0.92.0): "Marriage [any v]
// Children [any v] Office [any v]". Each list has three lines: any, with, without.
// The rule itself is FamilyStatus (subset 1.9).
//
// WHY THREE LISTS AND NOT THREE TICK BOXES: a box says yes or nothing; "not
// married" is what one looks for when choosing a bride.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses married or not, with children or not, with an office or not (see the file header).</summary>
public sealed class FamilyFilterLine : UserControl
{
    private readonly ComboBox marriage = MakeBox("Married", "Not married");
    private readonly ComboBox children = MakeBox("Has children", "No children");
    private readonly ComboBox office = MakeBox("Holds one", "Holds none");
    private bool filling;  // true while the controls are set by code, not by the user

    /// <summary>Creates the line, asking for nothing at first.</summary>
    public FamilyFilterLine()
    {
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach ((string label, ComboBox box) in new[] { ("Marriage", marriage), ("Children", children), ("Office", office) })
        {
            line.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(box);
            box.SelectionChanged += (sender, e) =>
            {
                if (!filling)
                {
                    Changed?.Invoke(this, EventArgs.Empty);
                }
            };
        }

        line.Children.Add(new InfoButton("With a date chosen beside Alive, these are looked at on that date: a widow is no longer married. Without one, the whole life counts: Not married keeps those who never were."));
        foreach (Control control in line.Children)
        {
            control.Margin = new Thickness(0, 0, 8, 4);
        }

        Content = line;
    }

    /// <summary>Raised when the user chose something.</summary>
    public event EventHandler? Changed;

    /// <summary>True for married people, false for the others, null for both.</summary>
    public bool? Married
    {
        get { return Answer(marriage); }
    }

    /// <summary>True for people with children, false for those without, null for both.</summary>
    public bool? WithChildren
    {
        get { return Answer(children); }
    }

    /// <summary>True for people with an office, false for those without, null for both.</summary>
    public bool? WithOffice
    {
        get { return Answer(office); }
    }

    /// <summary>True when something is asked.</summary>
    public bool IsUsed
    {
        get { return Married != null || WithChildren != null || WithOffice != null; }
    }

    /// <summary>Asks for nothing any more, without raising <see cref="Changed"/>.</summary>
    public void Clear()
    {
        filling = true;
        foreach (ComboBox box in new[] { marriage, children, office })
        {
            box.SelectedIndex = 0;
        }

        filling = false;
    }

    private static ComboBox MakeBox(string with, string without)
    {
        return new ComboBox { ItemsSource = new[] { "any", with, without }, SelectedIndex = 0, MinWidth = 100 };
    }

    private static bool? Answer(ComboBox box)
    {
        return box.SelectedIndex switch
        {
            1 => true,
            2 => false,
            _ => null,
        };
    }
}
