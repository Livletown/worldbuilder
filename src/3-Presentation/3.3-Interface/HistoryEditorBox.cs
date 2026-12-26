// HistoryEditorBox.cs (subset 3.3 Interface)
//
// WHAT: the box where a history text is typed (0.46.0), in the history
// panel under the map (HistoryPanel.cs). It behaves like a small word
// processor, as the project owner asked ("like Word"):
//   - bold, italic and underline: the B, I and U buttons or Ctrl+B,
//     Ctrl+I, Ctrl+U, on the selected words, or, with nothing selected,
//     for the letters typed next;
//   - letters typed get the style of the letter before them;
//   - automatic bullets ("- " at the start of a line, Enter, Tab,
//     Backspace: HistoryEditorBoxKeys.cs, rules in BulletEditing, 1.12);
//   - its own Ctrl+Z / Ctrl+Y (TypingUndo.cs).
//
// HOW: the cursor, selection, scrolling, wrapping, clipboard and typing in
// every language are AvaloniaEdit's (a well-tested text editor, MIT
// licence). This box keeps the styles beside the letters, in a RichText
// (subset 1.12): every change of the letters (typing, pasting, deleting)
// is copied onto it with RichTextEditing.Replace, and RichTextColouring
// draws it. So the box's text and its styles are always in step.
//
// WHAT IT DOES NOT DO: it never changes the map. The panel reads Current
// and hands it to the map as one command when the author leaves the text.
// Known limit: copying and pasting keeps the letters, not their styles.
//
// LINE ENDS: the box always uses "\n" alone, on every computer (Enter is
// typed by HistoryEditorBoxKeys.cs; a pasted "\r", as Windows writes,
// is changed into "\n" just after the paste, see OnLettersChanged), so
// the bullet rules and the positions of the styles mean the same everywhere.

using System;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Presentation.Look;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The box where a history text is typed (see the file header).</summary>
public sealed partial class HistoryEditorBox : UserControl
{
    private readonly TextEditor editor = new TextEditor();
    private readonly TypingUndo undo = new TypingUndo();
    private RichText current = RichText.Empty;

    // The style chosen with B, I or U while nothing was selected, for the
    // next letters typed; null when the letters follow the letter before.
    private TextStyle? chosenStyle;

    // True while the box's text is set by code (Load, undo): such changes
    // are not typing, and the styles come with them.
    private bool settingText;

    // True between a change of the letters and the cursor's move that follows it.
    private bool changedJustNow;

    /// <summary>Creates an empty box.</summary>
    public HistoryEditorBox()
    {
        editor.WordWrap = true;
        editor.ShowLineNumbers = false;
        editor[!TextEditor.FontFamilyProperty] = UiColours.Live(UiLetters.Font);  // the letters of the theme
        editor.FontSize = 14;
        editor.Padding = new Avalonia.Thickness(8, 6);
        editor.Options.EnableHyperlinks = false;
        editor.Options.EnableEmailHyperlinks = false;
        editor.Options.HighlightCurrentLine = false;
        editor.Options.ConvertTabsToSpaces = true;
        editor.Options.EnableTextDragDrop = false;  // a dragged piece would lose its styles (it arrives as new letters)
        editor.Options.IndentationSize = BulletEditing.IndentStep.Length;
        editor.Document.UndoStack.SizeLimit = 0;  // TypingUndo.cs says why
        editor.TextArea.TextView.LineTransformers.Add(new RichTextColouring(() => current));
        editor.Document.Changing += OnLettersChanging;
        editor.Document.Changed += OnLettersChanged;
        editor.TextArea.Caret.PositionChanged += (sender, e) => OnCursorMoved();
        editor.TextArea.SelectionChanged += (sender, e) => TypingStyleChanged?.Invoke(this, EventArgs.Empty);
        ConnectKeys();  // HistoryEditorBoxKeys.cs
        Content = editor;
    }

    /// <summary>Raised when the style at the cursor may have changed (for the B, I and U buttons).</summary>
    public event EventHandler? TypingStyleChanged;

    /// <summary>Raised after the author changed the text (letters or styles).</summary>
    public event EventHandler? TextEdited;

    /// <summary>The text with its styles, as it is now.</summary>
    public RichText Current => current;

    /// <summary>The AvaloniaEdit editor inside (for tests and the panel's focus checks).</summary>
    public TextEditor Editor => editor;

    /// <summary>True when the cursor is in the box (the author is typing there).</summary>
    public bool IsTyping => editor.TextArea.IsKeyboardFocusWithin;

    /// <summary>Shows another text (the cursor goes to its end); forgets the undo list.</summary>
    /// <param name="text">The text to show.</param>
    public void Load(RichText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ShowText(text, text.Text.Length);
        undo.Clear();
    }

    /// <summary>The styles that typing at the cursor gives, or that the whole selection has.</summary>
    /// <returns>The styles, for the B, I and U buttons.</returns>
    public TextStyle StyleAtCursor()
    {
        (int start, int length) = SelectedPart();
        if (length > 0)
        {
            TextStyle everywhere = TextStyle.None;
            foreach (TextStyle one in new[] { TextStyle.Bold, TextStyle.Italic, TextStyle.Underline })
            {
                if (RichTextEditing.HasStyleEverywhere(current, start, length, one))
                {
                    everywhere |= one;
                }
            }

            return everywhere;
        }

        return chosenStyle ?? RichTextEditing.TypingStyle(current, editor.CaretOffset);
    }

    /// <summary>B, I or U: switches a style on the selection, or for the next letters typed.</summary>
    /// <param name="style">One style, such as <see cref="TextStyle.Bold"/>.</param>
    public void ToggleStyle(TextStyle style)
    {
        if (editor.IsReadOnly)
        {
            return;  // view mode (0.48.0)
        }

        (int start, int length) = SelectedPart();
        if (length > 0)
        {
            undo.Remember(current, editor.CaretOffset, false);
            current = RichTextEditing.Toggle(current, start, length, style);
            editor.TextArea.TextView.Redraw();
            TextEdited?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            chosenStyle = StyleAtCursor() ^ style;  // "^" switches only that style's bit
        }

        TypingStyleChanged?.Invoke(this, EventArgs.Empty);
    }

    // The selection's start and length (length 0: no selection, start is the cursor).
    private (int Start, int Length) SelectedPart()
    {
        return editor.SelectionLength > 0 ? (editor.SelectionStart, editor.SelectionLength) : (editor.CaretOffset, 0);
    }

    // Shows a text set by code (Load, undo, redo), with its styles.
    private void ShowText(RichText text, int caret)
    {
        settingText = true;
        try
        {
            editor.Document.Text = text.Text;
            current = text;
            chosenStyle = null;
            editor.CaretOffset = Math.Clamp(caret, 0, text.Text.Length);
        }
        finally
        {
            settingText = false;
        }

        editor.TextArea.TextView.Redraw();
        TypingStyleChanged?.Invoke(this, EventArgs.Empty);
    }

    // Before letters change: the text as it was is kept for Ctrl+Z.
    private void OnLettersChanging(object? sender, DocumentChangeEventArgs e)
    {
        if (settingText || keepingOneStep)
        {
            return;
        }

        bool oneLetter = (e.InsertionLength == 1 && e.RemovalLength == 0) || (e.InsertionLength == 0 && e.RemovalLength == 1);
        undo.Remember(current, editor.CaretOffset, oneLetter);
    }

    // After letters changed: the same change is made to the styles.
    private void OnLettersChanged(object? sender, DocumentChangeEventArgs e)
    {
        if (settingText)
        {
            return;
        }

        // Letters typed over others (a selection, or "- " made a bullet) take the
        // style of the first letter they replace; other letters, the letter before.
        TextStyle following = e.RemovalLength > 0 ? current.StyleAt(e.Offset) : RichTextEditing.TypingStyle(current, e.Offset);
        TextStyle style = chosenStyle ?? following;
        if (e.InsertionLength > 0)
        {
            chosenStyle = null;  // used once; the next letters follow this one
        }

        string inserted = e.InsertedText.Text;
        current = RichTextEditing.Replace(current, e.Offset, e.RemovalLength, inserted, style);
        changedJustNow = true;
        if (inserted.Contains('\r'))
        {
            // Not during this change: AvaloniaEdit does not allow a change inside its notice.
            Dispatcher.UIThread.Post(RemoveCarriageReturns);
        }

        TextEdited?.Invoke(this, EventArgs.Empty);
    }

    // Windows line ends ("\r\n", or a lone "\r") pasted in become "\n" (see
    // "LINE ENDS" above); one undo step with the paste is not kept apart.
    private void RemoveCarriageReturns()
    {
        string text = editor.Document.Text;
        keepingOneStep = true;
        try
        {
            // From the end, so each position is still right when it is changed.
            for (int i = text.Length - 1; i >= 0; i--)
            {
                if (text[i] != '\r')
                {
                    continue;
                }

                bool windowsEnd = i + 1 < text.Length && text[i + 1] == '\n';
                editor.Document.Replace(i, 1, windowsEnd ? "" : "\n");
            }
        }
        finally
        {
            keepingOneStep = false;
        }
    }

    // A cursor moved by the author (not by typing) forgets a chosen style, as in a word processor.
    private void OnCursorMoved()
    {
        if (!changedJustNow && !settingText)
        {
            chosenStyle = null;
        }

        changedJustNow = false;
        TypingStyleChanged?.Invoke(this, EventArgs.Empty);
    }
}
