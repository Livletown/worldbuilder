// StatesWindowSelection.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatesWindow class ("partial class"): the right
// side while several states are selected (0.58.0, SeveralSelected.cs), with
// the states and functions that would lose them; and the undo keys, which
// matter more now that one key removes many states.

using System;
using System.Collections.Generic;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The details of several states (see the file header).</summary>
public sealed partial class StatesWindow
{
    private void ShowSelectionDetails(AttributeDefinition attribute, IReadOnlyList<string> selectedIds)
    {
        HashSet<string> selected = new HashSet<string>(selectedIds, StringComparer.Ordinal);
        List<string> names = new List<string>();
        foreach (string id in selectedIds)
        {
            names.Add(StateListing.PlaceInWords(attribute, id));
        }

        int left = 0;
        foreach (PoliticalState state in attribute.States)
        {
            left += state.UpperId != null && selected.Contains(state.UpperId) && !selected.Contains(state.Id) ? 1 : 0;
        }

        int functions = 0;
        foreach (StateFunction function in session.Editor.Characters.Functions)
        {
            functions += selected.Contains(function.StateId) ? 1 : 0;
        }

        List<string> effects = new List<string> { "their provinces go to the nearest state above that stays, or to none" };
        if (left > 0)
        {
            effects.Add("states that would lie under no state: " + left);
        }

        if (functions > 0)
        {
            effects.Add("functions removed with them: " + functions);
        }

        SeveralSelected.Show(details, "states", names, effects, () => Run(new RemoveStatesCommand(attributeId, selectedIds)));
        problemText.Text = "";
        details.Children.Add(problemText);
    }

    // Ctrl+Z undoes and Ctrl+Y (or Ctrl+Shift+Z) redoes the last step of the
    // map, as in the Characters and Lineages windows; the list follows.
    private void OnUndoKeys(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (!command || (e.Key != Key.Z && e.Key != Key.Y))
        {
            return;
        }

        e.Handled = true;
        bool redo = e.Key == Key.Y || (e.KeyModifiers & KeyModifiers.Shift) != 0;
        string? name = redo ? session.Editor.Redo() : session.Editor.Undo();
        status(name == null ? (redo ? "Nothing to redo." : "Nothing to undo.") : (redo ? "Redone: " : "Undone: ") + name);
        Dispatcher.UIThread.Post(() =>
        {
            browser.Reload();
            ShowDetails();
        });
    }
}
