// HistoryNoteCommandTests.cs
//
// WHAT: the history texts in a map open for editing (subset 1.5,
// MapEditorNotes.cs): SetHistoryNoteCommand is one undo step that keeps
// only the texts, counts as an unsaved change and raises NotesChanged;
// the same text is refused as "nothing changed"; an empty text removes a
// date's text; Windows line ends are cleaned; ToDocument and a new editor
// carry the texts.

using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.ChronicleTests;

public sealed class HistoryNoteCommandTests
{
    [Fact]
    public void Writing_a_text_is_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        int notices = 0;
        editor.NotesChanged += (sender, e) => notices++;
        RichText text = new RichText("The king died.", new[] { new StyledSpan(4, 4, TextStyle.Bold) });

        CommandResult result = editor.Execute(new SetHistoryNoteCommand("dt-1", text));
        Assert.True(result.WasDone);
        Assert.Equal("Write history", result.CommandName);
        Assert.True(editor.Notes.Find("dt-1").SameAs(text));
        Assert.Equal(1, editor.ChangeCount);
        Assert.Equal(1, notices);

        Assert.Equal("Write history", editor.Undo());
        Assert.True(editor.Notes.Find("dt-1").IsEmpty);
        Assert.Equal(2, notices);
        editor.Redo();
        Assert.True(editor.Notes.Find("dt-1").SameAs(text));
        Assert.Equal(3, notices);
    }

    [Fact]
    public void The_same_text_again_changes_nothing_and_an_empty_text_removes_it()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new SetHistoryNoteCommand(HistoryNotes.BeforeFirstDate, new RichText("Before.")));
        Assert.False(editor.Execute(new SetHistoryNoteCommand(HistoryNotes.BeforeFirstDate, new RichText("Before."))).WasDone);

        editor.Execute(new SetHistoryNoteCommand(HistoryNotes.BeforeFirstDate, RichText.Empty));
        Assert.Equal(0, editor.Notes.Count);
        Assert.False(editor.Execute(new SetHistoryNoteCommand("dt-9", RichText.Empty)).WasDone);
    }

    [Fact]
    public void Windows_line_ends_are_stored_as_plain_line_ends()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new SetHistoryNoteCommand("dt-1", new RichText("a\r\nb")));
        Assert.Equal("a\nb", editor.Notes.Find("dt-1").Text);
    }

    [Fact]
    public void The_texts_go_into_the_document_and_back_into_an_editor()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new SetHistoryNoteCommand("dt-gone", new RichText("A deleted date's text is kept.")));
        MapDocument.MapDocument document = editor.ToDocument();
        Assert.Equal(1, document.Notes.Count);
        Assert.Equal("A deleted date's text is kept.", new MapEditor(document).Notes.Find("dt-gone").Text);
        Assert.Equal(1, document.WithBackground(null).Notes.Count);
    }
}
