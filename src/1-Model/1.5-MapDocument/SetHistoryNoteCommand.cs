// SetHistoryNoteCommand.cs
//
// WHAT: gives one date its new history text (format 1.25): what the author
// typed in the history panel under the map. An empty text removes the
// date's text.
//
// WHY ONE STEP FOR A WHOLE PIECE OF TYPING: the panel keeps its own undo
// while the author types (Ctrl+Z in the text), and hands the text to the
// map only when the author leaves it: another date is shown, the map is
// clicked, the panel is closed, or the map is saved. That is one map undo
// step, as for the "Save changes" boxes of the Characters window.
//
// Any key is accepted, also the ID of a date that no longer exists: the
// text typed for it is never lost (HistoryNotes.cs).

using System;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Gives one date its history text (see the file header).
/// Example: <c>editor.Execute(new SetHistoryNoteCommand("dt-1", new RichText("A dry year.")))</c>.
/// </summary>
public sealed class SetHistoryNoteCommand : INoteCommand
{
    private readonly string key;
    private readonly RichText text;

    /// <summary>Creates the command.</summary>
    /// <param name="key">A date's ID, or <see cref="HistoryNotes.BeforeFirstDate"/>.</param>
    /// <param name="text">The new text; Windows line ends are made plain "\n".</param>
    public SetHistoryNoteCommand(string key, RichText text)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(text);
        this.key = key;
        this.text = RichTextEditing.WithoutCarriageReturns(text);
    }

    /// <inheritdoc />
    public string Name => "Write history";

    /// <inheritdoc />
    public HistoryNotes Apply(HistoryNotes notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        if (notes.Find(key).SameAs(text))
        {
            return notes;
        }

        return notes.With(key, text);
    }
}
