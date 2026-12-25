// TypedValueBox.cs (subset 3.3 Interface)
//
// WHAT: a text box of the side panel whose text is applied when Enter is
// pressed or the box is left (a province name, a number, a text value).
//
// WHY A CLASS OF ITS OWN: three details are easy to get wrong, and the
// independent review of step 7 found all three:
//   1. Ctrl+Z / Ctrl+Y in a box: when the box holds no unapplied typing,
//      they undo or redo the MAP (as everywhere else in the window), not
//      only the box's own text.
//   2. A refused value (for example "abc" for a number) puts the old text
//      back, so the box never shows a value the map does not have.
//   3. When the panel is rebuilt, its old boxes are "retired" first: their
//      unapplied typing is dropped, never applied to whatever provinces are
//      selected by then.

using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A side-panel text box applied on Enter or when left (see the file header).</summary>
internal sealed class TypedValueBox
{
    private readonly Func<string, string?> apply;
    private readonly Action<bool> undoOrRedo;
    private string shown;
    private bool retired;

    /// <summary>Makes the box.</summary>
    /// <param name="text">The text to show at first (the current value).</param>
    /// <param name="placeholder">The grey hint shown when the box is empty, such as "(none)".</param>
    /// <param name="apply">Applies a typed text; returns the text to show afterwards, or null when refused (the old text comes back).</param>
    /// <param name="undoOrRedo">Undoes (true) or redoes (false) the last map change.</param>
    /// <param name="enterOnly">True: only Enter applies, leaving the box forgets the typing (for "type a name to create": nothing is created by accident).</param>
    public TypedValueBox(string text, string placeholder, Func<string, string?> apply, Action<bool> undoOrRedo, bool enterOnly = false)
    {
        this.apply = apply;
        this.undoOrRedo = undoOrRedo;
        shown = text;
        Box = new TextBox { Text = text, PlaceholderText = placeholder };

        // "Tunnel": this handler runs BEFORE the text box's own, so Ctrl+Z
        // can be given to the map when there is no typing to undo.
        Box.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        if (enterOnly)
        {
            Box.LostFocus += (sender, e) =>
            {
                // Reading an explanation (the "i") in the middle of typing keeps the typing.
                if (e.NewFocusedElement is not InfoButton)
                {
                    Box.Text = shown;
                }
            };
        }
        else
        {
            Box.LostFocus += (sender, e) => ApplyIfChanged();
        }
    }

    /// <summary>The text box to put in the panel.</summary>
    public TextBox Box { get; }

    /// <summary>Puts a text in the box and applies it at once, as if typed then Enter (the Generate button).</summary>
    /// <param name="text">The text, for example a generated name.</param>
    /// <returns>True when the text was accepted (false: refused, the old text is back).</returns>
    public bool Apply(string text)
    {
        Box.Text = text;
        ApplyIfChanged();
        return shown == text;
    }

    /// <summary>Stops the box from applying anything (call before it is removed from the panel).</summary>
    public void Retire()
    {
        retired = true;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyIfChanged();
            e.Handled = true;
            return;
        }

        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool untouched = (Box.Text ?? "") == shown;
        if (command && untouched && (e.Key == Key.Z || e.Key == Key.Y))
        {
            bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
            undoOrRedo(e.Key == Key.Z && !shift);
            e.Handled = true;
        }
    }

    private void ApplyIfChanged()
    {
        string now = Box.Text ?? "";
        if (retired || now == shown)
        {
            return;
        }

        string? accepted = apply(now);
        shown = accepted ?? shown;
        Box.Text = shown;
    }
}
