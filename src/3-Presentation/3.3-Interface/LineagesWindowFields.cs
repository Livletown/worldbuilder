// LineagesWindowFields.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineagesWindow class ("partial class"): the
// boxes of the selected lineage's own fields (name, label, colour,
// founded, rule for newborns, notes) and the keys Ctrl+Z / Ctrl+Y.
//
// TYPED FIELDS ARE NEVER LOST (as in the Characters window): the boxes are
// saved by "Save changes", and also, as their own undo step, before any
// other button of the window runs its command, when another lineage is
// picked, and when the window closes (SaveTypedFields).

using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The fields part of the Lineages window (see the file header).</summary>
public sealed partial class LineagesWindow
{
    /// <summary>The rules for newborns as the list shows them, in the order of LineageRule.</summary>
    public static readonly string[] RuleNames =
    {
        "Father's lineage",
        "Mother's lineage",
        "Higher-ranked parent's lineage (the father, until functions exist)",
    };

    // Reads the boxes of the details shown: the command that would save
    // them, or null when nothing differs or a box is wrong. Null when no
    // lineage is shown.
    private Func<ICharacterCommand?>? typedFields;

    // Saves typed fields that differ from the book (see the file header).
    // Returns true when something was saved.
    private bool SaveTypedFields()
    {
        Func<ICharacterCommand?>? read = typedFields;
        typedFields = null;
        ICharacterCommand? command = read?.Invoke();
        return command != null && Execute(command).WasDone;
    }

    // Name, label, colour, founded, rule and notes, saved together (one undo step).
    private Control MakeFieldsArea(Lineage lineage)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        TextBox name = new TextBox { Text = lineage.Name, PlaceholderText = "Name, for example Capet" };
        TextBox label = new TextBox { Text = lineage.Label, PlaceholderText = "Dynasty, House, Clan...", Width = 200 };
        string colourText = lineage.Colour.ToHex();
        DateBoxes founded = new DateBoxes(lineage.Founded);
        ComboBox rule = new ComboBox { ItemsSource = RuleNames, SelectedIndex = (int)lineage.Rule, Width = 300 };
        ToolTip.SetTip(rule, "Which parent's lineage a newborn joins. When the two parents' lineages disagree, the higher-ranked parent's wins.");
        TextBox notes = new TextBox { Text = lineage.Notes, PlaceholderText = "Notes", AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap, MinHeight = 60 };

        // The lineage as typed, built on the lineage as it is in the book now.
        Func<Lineage?> typed = () =>
        {
            Lineage? now = session.Editor.Characters.FindLineage(lineage.Id);
            if (now == null || !founded.TryRead(out CharacterDate date) || !MapColour.TryParse(colourText.Trim(), out MapColour colour))
            {
                return null;
            }

            return now with
            {
                Name = name.Text ?? "",
                Label = label.Text ?? "",
                Colour = colour,
                Founded = date,
                Rule = (LineageRule)Math.Max(0, rule.SelectedIndex),
                Notes = (notes.Text ?? "").Trim(),
            };
        };
        typedFields = () =>
        {
            Lineage? changed = typed();
            return changed == null ? null : new ChangeLineageCommand(changed);
        };

        Button save = new Button { Content = "Save changes" };
        save.Click += (sender, e) =>
        {
            Lineage? changed = typed();
            if (changed == null)
            {
                problemText.Text = "The colour must be like #3a7bd5, and the founding number a number such as 987 (or left empty).";
                return;
            }

            typedFields = null;  // saved right here, not a second time by Run
            Run(new ChangeLineageCommand(changed));
        };

        area.Children.Add(name);
        area.Children.Add(Labelled("Label", label));
        area.Children.Add(Labelled("Colour", AttributeDialog.MakeColourEditor(colourText, text => colourText = text)));
        area.Children.Add(Labelled("Founded", founded.Row));
        area.Children.Add(Labelled("Newborns", rule));
        area.Children.Add(notes);
        area.Children.Add(save);
        return area;
    }

    // Ctrl+Z undoes and Ctrl+Y (or Ctrl+Shift+Z) redoes the last step of the
    // map, as in the main window; the list and the details follow.
    private void OnUndoKeys(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        if (!command || (e.Key != Key.Z && e.Key != Key.Y))
        {
            return;
        }

        e.Handled = true;
        typedFields = null;  // undo means "take back", not "save what was typed"
        bool redo = e.Key == Key.Y || shift;
        string? name = redo ? session.Editor.Redo() : session.Editor.Undo();
        string message = name == null ? (redo ? "Nothing to redo." : "Nothing to undo.") : (redo ? "Redone: " : "Undone: ") + name;
        status(message);
        statusText.Text = message;
        Dispatcher.UIThread.Post(() => Refresh(null));
    }
}
