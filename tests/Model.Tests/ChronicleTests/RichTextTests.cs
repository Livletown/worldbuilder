// RichTextTests.cs
//
// WHAT: a history text with styles (subset 1.12): parts tidied into one
// form (sorted, joined, mixed where they overlap, cut at the text's end),
// the text arithmetic of the editor (typing, deleting, B/I/U on a
// selection, the style of the next letter, Windows line ends), and the
// texts of a map by date.

using Worldbuilder.Model.Chronicle;
using Xunit;

namespace Worldbuilder.Model.Tests.ChronicleTests;

public sealed class RichTextTests
{
    [Fact]
    public void Parts_are_tidied_into_one_form()
    {
        // Unsorted, touching parts with the same style, an overlap, and a part past the end.
        RichText text = new RichText("abcdefghij", new[]
        {
            new StyledSpan(5, 2, TextStyle.Bold),
            new StyledSpan(0, 2, TextStyle.Bold),
            new StyledSpan(2, 1, TextStyle.Bold),
            new StyledSpan(6, 2, TextStyle.Italic),
            new StyledSpan(9, 50, TextStyle.Underline),
        });

        Assert.Equal(new[]
        {
            new StyledSpan(0, 3, TextStyle.Bold),
            new StyledSpan(5, 1, TextStyle.Bold),
            new StyledSpan(6, 1, TextStyle.Bold | TextStyle.Italic),
            new StyledSpan(7, 1, TextStyle.Italic),
            new StyledSpan(9, 1, TextStyle.Underline),
        }, text.Spans);
        Assert.True(text.SameAs(new RichText("abcdefghij", text.Spans)));
        Assert.False(text.SameAs(new RichText("abcdefghij")));
    }

    [Fact]
    public void A_styled_part_needs_a_style_and_a_length()
    {
        Assert.Throws<System.ArgumentException>(() => new StyledSpan(0, 0, TextStyle.Bold));
        Assert.Throws<System.ArgumentException>(() => new StyledSpan(-1, 2, TextStyle.Bold));
        Assert.Throws<System.ArgumentException>(() => new StyledSpan(0, 2, TextStyle.None));
    }

    [Fact]
    public void Typing_and_deleting_move_the_styles_with_their_letters()
    {
        // "The king died." with "king" bold.
        RichText text = new RichText("The king died.", new[] { new StyledSpan(4, 4, TextStyle.Bold) });

        RichText typed = RichTextEditing.Replace(text, 0, 0, "Alas, ", TextStyle.None);
        Assert.Equal("Alas, The king died.", typed.Text);
        Assert.Equal(new[] { new StyledSpan(10, 4, TextStyle.Bold) }, typed.Spans);

        // Typing bold inside the bold word keeps one bold part.
        RichText inside = RichTextEditing.Replace(text, 6, 0, "XX", TextStyle.Bold);
        Assert.Equal(new[] { new StyledSpan(4, 6, TextStyle.Bold) }, inside.Spans);

        // Deleting "The " and half of "king".
        RichText deleted = RichTextEditing.Replace(text, 0, 6, "", TextStyle.None);
        Assert.Equal("ng died.", deleted.Text);
        Assert.Equal(new[] { new StyledSpan(0, 2, TextStyle.Bold) }, deleted.Spans);

        Assert.Throws<System.ArgumentOutOfRangeException>(() => RichTextEditing.Replace(text, 10, 10, "", TextStyle.None));
    }

    [Fact]
    public void New_letters_take_the_style_of_the_letter_before()
    {
        RichText text = new RichText("ab", new[] { new StyledSpan(0, 1, TextStyle.Italic) });
        Assert.Equal(TextStyle.Italic, RichTextEditing.TypingStyle(text, 0));  // at the start: the first letter's
        Assert.Equal(TextStyle.Italic, RichTextEditing.TypingStyle(text, 1));
        Assert.Equal(TextStyle.None, RichTextEditing.TypingStyle(text, 2));
        Assert.Equal(TextStyle.None, RichTextEditing.TypingStyle(RichText.Empty, 0));
    }

    [Fact]
    public void Bold_on_a_selection_is_switched_like_a_word_processors_B_button()
    {
        RichText text = new RichText("one two", new[] { new StyledSpan(0, 3, TextStyle.Bold | TextStyle.Italic) });

        // Partly bold: the whole selection becomes bold.
        RichText more = RichTextEditing.Toggle(text, 2, 3, TextStyle.Bold);
        Assert.True(RichTextEditing.HasStyleEverywhere(more, 0, 5, TextStyle.Bold));
        Assert.Equal(TextStyle.Bold | TextStyle.Italic, more.StyleAt(2));
        Assert.Equal(TextStyle.Bold, more.StyleAt(3));

        // All bold: bold is taken off, italic stays.
        RichText less = RichTextEditing.Toggle(more, 0, 5, TextStyle.Bold);
        Assert.Equal(TextStyle.Italic, less.StyleAt(0));
        Assert.Equal(TextStyle.None, less.StyleAt(4));
        Assert.Same(less, RichTextEditing.Toggle(less, 3, 0, TextStyle.Bold));  // nothing selected: nothing changes
    }

    [Fact]
    public void Windows_line_ends_become_plain_line_ends_and_keep_the_styles()
    {
        RichText text = new RichText("a\r\nb\rc", new[] { new StyledSpan(3, 1, TextStyle.Underline) });
        RichText clean = RichTextEditing.WithoutCarriageReturns(text);
        Assert.Equal("a\nb\nc", clean.Text);
        Assert.Equal(new[] { new StyledSpan(2, 1, TextStyle.Underline) }, clean.Spans);
        Assert.Same(clean, RichTextEditing.WithoutCarriageReturns(clean));
    }

    [Fact]
    public void A_map_keeps_one_text_per_date_and_none_that_is_empty()
    {
        HistoryNotes notes = HistoryNotes.Empty
            .With("dt-2", new RichText("Later."))
            .With(HistoryNotes.BeforeFirstDate, new RichText("Before."))
            .With("dt-1", new RichText("First."));
        Assert.Equal(3, notes.Count);
        Assert.Equal("Later.", notes.Find("dt-2").Text);
        Assert.Equal(new[] { "dt-1", "dt-2", "start" }, System.Linq.Enumerable.Select(notes.All, pair => pair.Key));
        Assert.True(notes.Find("dt-unknown").IsEmpty);
        Assert.Equal(HistoryNotes.BeforeFirstDate, HistoryNotes.KeyOf(null));
        Assert.Equal("dt-1", HistoryNotes.KeyOf("dt-1"));

        HistoryNotes fewer = notes.With("dt-2", RichText.Empty);
        Assert.Equal(2, fewer.Count);
        Assert.Equal(3, notes.Count);  // never changed in place
        // A text with no letters but a field of a newer app is kept (nothing is deleted silently).
        RichText onlyNewer = new RichText("", null, new Geometry.ExtraFields(new[] { new System.Collections.Generic.KeyValuePair<string, string>("mood", "\"sad\"") }));
        Assert.Equal(1, HistoryNotes.Empty.With("dt-1", onlyNewer).Count);
        Assert.Equal(0, HistoryNotes.From(new[] { new System.Collections.Generic.KeyValuePair<string, RichText>("dt-1", RichText.Empty) }).Count);
    }
}
