// HistoryEditorBoxKeys.cs (subset 3.3 Interface)
//
// WHAT: another part of the HistoryEditorBox class ("partial class"): the
// keys and buttons that are more than typing (0.46.0):
//   - Ctrl+B, Ctrl+I, Ctrl+U: bold, italic, underline (Cmd on a Mac);
//   - Ctrl+Z, Ctrl+Y (or Ctrl+Shift+Z): undo and redo inside the text;
//   - Enter (always a plain "\n", see HistoryEditorBox.cs "LINE ENDS");
//   - Enter, Tab, Shift+Tab, Backspace on bullet lines, and "- " typed at
//     the start of a line (rules in BulletEditing, subset 1.12);
//   - the bullet button (ToggleBullets).
//
// WHY THE KEYS ARE CAUGHT FIRST ("tunnel"): the main window's own Ctrl+Z
// undoes MAP changes, and AvaloniaEdit has its own Enter and Tab. Catching
// the keys on their way down, before both, lets the text box decide;
// anything it does not use (Ctrl+S, Ctrl+O...) goes on to the main window.

using System;
using System.Collections.Generic;
using Avalonia.Input;
using Avalonia.Interactivity;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Keys, bullets and undo of the history text box (see the file header).</summary>
public sealed partial class HistoryEditorBox
{
    // True while several changes are made as ONE undo step (the bullet button).
    private bool keepingOneStep;

    /// <summary>Takes back the last change of the text (Ctrl+Z in the box).</summary>
    /// <returns>True when something was taken back.</returns>
    public bool Undo()
    {
        (RichText Text, int Caret)? step = undo.Undo(current, editor.CaretOffset);
        return PutBack(step);
    }

    /// <summary>Puts back the last change taken back (Ctrl+Y in the box).</summary>
    /// <returns>True when something was put back.</returns>
    public bool Redo()
    {
        (RichText Text, int Caret)? step = undo.Redo(current, editor.CaretOffset);
        return PutBack(step);
    }

    /// <summary>The bullet button: bullets on the selected lines (or the cursor's line), or none when they all have one.</summary>
    public void ToggleBullets()
    {
        if (editor.IsReadOnly)
        {
            return;  // view mode (0.48.0)
        }

        int start = editor.SelectionLength > 0 ? editor.SelectionStart : editor.CaretOffset;
        int end = start + editor.SelectionLength;
        List<TextChange> changes = BulletEditing.ToggleBullets(current.Text, start, end);
        if (changes.Count == 0)
        {
            return;
        }

        undo.Remember(current, editor.CaretOffset, false);
        keepingOneStep = true;
        try
        {
            // The changes come last line first, so each one's position is still right.
            foreach (TextChange change in changes)
            {
                editor.Document.Replace(change.Offset, change.RemovedLength, change.Inserted);
            }
        }
        finally
        {
            keepingOneStep = false;
        }
    }

    /// <summary>What a key does in the box when it is more than typing (see the file header); for the box and for tests.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">Ctrl (Cmd), Shift... held with it.</param>
    /// <returns>True when the key was used (nobody else should act on it).</returns>
    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        if (editor.IsReadOnly)
        {
            // View mode (0.48.0): these keys write through the document,
            // which does not look at IsReadOnly, so they stop here.
            // Ctrl+B/I/U are swallowed; other keys go on (arrows still move).
            bool styleKey = (modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0
                && (key == Key.B || key == Key.I || key == Key.U);
            return styleKey;
        }

        // Ctrl+Alt is AltGr on Windows (it types letters such as "ż"): never a command here.
        bool alt = (modifiers & KeyModifiers.Alt) != 0;
        bool command = (modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0 && !alt;
        bool shift = (modifiers & KeyModifiers.Shift) != 0;
        if (command)
        {
            return HandleCommandKey(key, shift);
        }

        if (alt)
        {
            return false;
        }

        if (key == Key.Enter && (shift || editor.SelectionLength > 0))
        {
            return Make(NewLine());  // Shift+Enter, or Enter over a selection: a plain new line
        }

        if (editor.SelectionLength > 0)
        {
            return false;  // with a selection, Tab and Backspace act on it as usual
        }

        TextChange? change = key switch
        {
            Key.Enter => BulletEditing.OnEnter(current.Text, editor.CaretOffset) ?? NewLine(),
            Key.Tab => BulletEditing.OnTab(current.Text, editor.CaretOffset, shift),
            Key.Back => BulletEditing.OnBackspace(current.Text, editor.CaretOffset),
            _ => null,
        };
        return Make(change);
    }

    // Called by the constructor: the keys, and "- " typed at a line's start.
    private void ConnectKeys()
    {
        editor.TextArea.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        editor.TextArea.TextEntered += (sender, e) =>
        {
            // Typed letters usually come one by one; a typing aid may send several at once.
            if (e.Text != null && e.Text.EndsWith(' ') && !editor.IsReadOnly)
            {
                Make(BulletEditing.AfterSpaceTyped(current.Text, editor.CaretOffset));
            }
        };
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (HandleKey(e.Key, e.KeyModifiers))
        {
            e.Handled = true;
        }
    }

    // Ctrl+B, I, U, Z, Y. Ctrl+Z and Ctrl+Y are always used up here, even
    // with nothing to undo: they must never undo a MAP change while typing.
    private bool HandleCommandKey(Key key, bool shift)
    {
        switch (key)
        {
            case Key.B:
                ToggleStyle(TextStyle.Bold);
                return true;
            case Key.I:
                ToggleStyle(TextStyle.Italic);
                return true;
            case Key.U:
                ToggleStyle(TextStyle.Underline);
                return true;
            case Key.Z when !shift:
                Undo();
                return true;
            case Key.Y:
            case Key.Z when shift:
                Redo();
                return true;
            default:
                return false;
        }
    }

    // Enter's own new line: always "\n" alone (AvaloniaEdit would use "\r\n" on
    // Windows), in place of the selection if there is one.
    private TextChange NewLine()
    {
        int start = editor.SelectionLength > 0 ? editor.SelectionStart : editor.CaretOffset;
        return new TextChange(start, editor.SelectionLength, "\n", start + 1);
    }

    // Makes a change worked out by BulletEditing; false for none (null).
    private bool Make(TextChange? change)
    {
        if (change == null)
        {
            return false;
        }

        editor.Document.Replace(change.Offset, change.RemovedLength, change.Inserted);
        editor.CaretOffset = change.CaretAfter;
        return true;
    }

    // Shows a text taken from the undo list; false when there was none.
    private bool PutBack((RichText Text, int Caret)? step)
    {
        if (step == null)
        {
            return false;
        }

        ShowText(step.Value.Text, step.Value.Caret);
        TextEdited?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
