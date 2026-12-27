// AgeFilterLine.cs (subset 3.3 Interface)
//
// WHAT: the ages in the filter of the lists of people
// (ObjectFilterPanel.cs): "Age [youngest] to [oldest]". Both are included,
// and an empty box is no limit: "18" alone keeps everyone aged 18 or more.
// The rule itself is CharacterFilter (subset 1.9).
//
// AT WHICH DATE: ages are counted at the date of the "Alive" line, else at
// the date shown in the main window, or, when choosing who holds a function,
// when the new holder starts (ObjectFilterPanel.AgesAt). It is the same date
// as the "alive, 34" of each row, and it is written under the list. When there is none, or when what was
// typed cannot be used, a sentence says so.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses the ages kept (see the file header).</summary>
public sealed class AgeFilterLine : UserControl
{
    private readonly TextBox youngestBox = new TextBox { PlaceholderText = "youngest", Width = 90 };
    private readonly TextBox oldestBox = new TextBox { PlaceholderText = "oldest", Width = 90 };
    private readonly TextBlock problem = new TextBlock { Classes = { "problem" }, VerticalAlignment = VerticalAlignment.Center };
    private bool filling;  // true while the controls are set by code, not by the user

    /// <summary>Creates the line, asking for nothing at first.</summary>
    public AgeFilterLine()
    {
        string tip = "Keeps the living of these ages, both included, at the date written under the list: the one chosen beside Alive, or else the one the list starts from. People without a birth number have no age: they are left out.";
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new TextBlock { Text = "Age", VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(youngestBox);
        line.Children.Add(new TextBlock { Text = "to", VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(oldestBox);
        line.Children.Add(problem);
        foreach (Control control in line.Children)
        {
            control.Margin = new Thickness(0, 0, 8, 4);
        }

        foreach (TextBox box in new[] { youngestBox, oldestBox })
        {
            ToolTip.SetTip(box, tip);
            box.TextChanged += (sender, e) =>
            {
                if (!filling)
                {
                    Changed?.Invoke(this, EventArgs.Empty);
                }
            };
        }

        Content = line;
        ShowProblem(null);
    }

    /// <summary>Raised when the user changed an age.</summary>
    public event EventHandler? Changed;

    /// <summary>The lowest age wanted, or null when the box is empty or not a number.</summary>
    public double? Youngest
    {
        get { return ReadAge(youngestBox); }
    }

    /// <summary>The highest age wanted, or null when the box is empty or not a number.</summary>
    public double? Oldest
    {
        get { return ReadAge(oldestBox); }
    }

    /// <summary>True when something is typed.</summary>
    public bool IsUsed
    {
        get { return HasText(youngestBox) || HasText(oldestBox); }
    }

    /// <summary>Empties both boxes, without raising <see cref="Changed"/>.</summary>
    public void Clear()
    {
        filling = true;
        youngestBox.Text = "";
        oldestBox.Text = "";
        filling = false;
    }

    /// <summary>Says why what is typed has no effect, or keeps nobody, if so.</summary>
    /// <param name="agesAt">The number at which ages are counted, or null when there is none.</param>
    public void ShowProblem(double? agesAt)
    {
        bool unreadable = (HasText(youngestBox) && Youngest == null) || (HasText(oldestBox) && Oldest == null);
        problem.Text = "";
        if (unreadable)
        {
            problem.Text = "Not a number: no limit there.";
        }
        else if (IsUsed && agesAt == null)
        {
            problem.Text = "No date is shown on the map: choose one beside Alive.";
        }
        else if (Youngest > Oldest)
        {
            problem.Text = "The first age is above the second: nobody fits.";
        }

        problem.IsVisible = problem.Text.Length > 0;
    }

    private static bool HasText(TextBox box)
    {
        return (box.Text ?? "").Trim().Length > 0;
    }

    private static double? ReadAge(TextBox box)
    {
        return CharacterDate.TryReadNumber(box.Text ?? "", out double? age) ? age : null;
    }
}
