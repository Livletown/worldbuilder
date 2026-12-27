// NextHolderWindowAppoint.cs (subset 3.3 Interface)
//
// WHAT: the part of the Next holder window ("partial class") that changes the
// map: "Appoint", and the undo and redo keys.
//
// WHY THE KEYS ARE HERE: the keys of the main window only work while it is the
// active one, so each window that changes the map listens to them itself.

using System;
using Avalonia.Input;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>"Appoint" and the undo keys of the Next holder window (see the file header).</summary>
public sealed partial class NextHolderWindow
{
    /// <summary>Gives the office to the person selected, and goes on when "How many" is above 1 (what "Appoint" does).</summary>
    public void Appoint()
    {
        if (line.SelectedItem is not Heir chosen)
        {
            return;
        }

        int count = (int)(countBox.Value ?? 1);

        // Another seed than the one of the new person shown, else the next one made would be their double.
        Appointments made = NextHolder.Appoint(session.Editor.Characters, officeId, chosen.Person, count, LawChosen(), NewPeopleChosen(), new SeededRandom(NewSeed()));
        AppointHoldersCommand command = new AppointHoldersCommand(made.People, made.Holdings);
        CommandResult result = session.Editor.Execute(command);
        string words;
        if (!result.WasDone)
        {
            words = result.RefusalReason ?? "";
        }
        else if (count == 1)
        {
            words = session.Editor.Characters.WholeNameOf(chosen.Person) + " takes the office (Ctrl+Z to undo).";
        }
        else
        {
            words = CountWords.Of(made.Holdings.Count, "holder") + " appointed (Ctrl+Z to undo). " + made.Problem;
        }

        status(command.Name + ": " + words);
        if (result.WasDone)
        {
            seed = NewSeed();
            line.SelectedItem = null;
            Refresh();
        }

        resultText.Text = words;  // after Refresh, which may empty it
        changesAtResult = session.Editor.ChangeCount;
    }

    // Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z (Cmd on a Mac).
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
        string nothing = redo ? "Nothing to redo." : "Nothing to undo.";
        status(name == null ? nothing : (redo ? "Redone: " : "Undone: ") + name);
    }
}
