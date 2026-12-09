// RichTextColouring.cs (subset 3.3 Interface)
//
// WHAT: draws the bold, italic and underlined parts of the history text in
// the history panel's editor (0.46.0). The editor (AvaloniaEdit) asks it,
// line by line, how each piece of a line looks.
//
// WHY: AvaloniaEdit is a plain-text editor; its documented way to show a
// text in several looks is a "line transformer" that changes the look of
// parts of each line as it is drawn (AvaloniaEdit's
// DocumentColorizingTransformer, the same idea as AvalonEdit's
// "colorizers"). The styles themselves live in a RichText (subset 1.12),
// which the editor box keeps in step with the typing (HistoryEditorBox.cs);
// this class only reads it.

using System;
using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Draws the styled parts of the history text (see the file header).</summary>
internal sealed class RichTextColouring : DocumentColorizingTransformer
{
    private readonly Func<RichText> currentText;

    /// <summary>Creates the colouring.</summary>
    /// <param name="currentText">Gives the text with its styles as it is now (kept in step with the editor's text).</param>
    public RichTextColouring(Func<RichText> currentText)
    {
        this.currentText = currentText;
    }

    /// <summary>Gives each styled part of one line its look.</summary>
    /// <param name="line">The line being drawn.</param>
    protected override void ColorizeLine(DocumentLine line)
    {
        RichText rich = currentText();
        int lineStart = line.Offset;
        int lineEnd = line.EndOffset;
        foreach (StyledSpan span in rich.Spans)
        {
            // Only the part of the span on this line (a span may run over several lines).
            int start = Math.Max(span.Start, lineStart);
            int end = Math.Min(span.End, lineEnd);
            if (start >= end)
            {
                continue;
            }

            TextStyle style = span.Style;
            ChangeLinePart(start, end, element => Apply(element, style));
        }
    }

    // Bold, italic and underline on one piece of a line, keeping its font family.
    private static void Apply(VisualLineElement element, TextStyle style)
    {
        Typeface old = element.TextRunProperties.Typeface;
        FontWeight weight = (style & TextStyle.Bold) != 0 ? FontWeight.Bold : old.Weight;
        FontStyle slant = (style & TextStyle.Italic) != 0 ? FontStyle.Italic : old.Style;
        element.TextRunProperties.SetTypeface(new Typeface(old.FontFamily, slant, weight, old.Stretch));
        if ((style & TextStyle.Underline) != 0)
        {
            element.TextRunProperties.SetTextDecorations(TextDecorations.Underline);
        }
    }
}
