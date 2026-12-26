// WikiPageView.cs (subset 3.3 Interface)
//
// WHAT: turns a page of the wiki (subset 3.8) into controls: titles,
// paragraphs, lists, tables and pictures. Links can be clicked.
//
// WHY THE KEYS ARE CHANGED HERE: the pages name the usual keys ("Ctrl+S").
// Whoever chose other keys in the settings reads their own.
//
// WHY A LINK IS NOT A BUTTON: a button inside a sentence cannot be cut at
// the end of a line. The words of a link are ordinary words in the colour of
// links, and a click asks the text which letter is under the mouse. So
// links need a mouse; with the keyboard alone, the list of pages leads to
// every page.

using System;
using System.Collections.Generic;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Wiki;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Draws one page of the wiki (see the file header).</summary>
public sealed class WikiPageView : StackPanel
{
    // The pictures are taken 1.5 times larger than the app, so that they stay sharp on a fine screen.
    private const double PictureScale = 1.5;

    // How wide a column of a table may ask to be, in letters: a long text wraps.
    private const int LongestColumn = 60;

    private static readonly Cursor Hand = new Cursor(StandardCursorType.Hand);

    private readonly WikiPage page;
    private readonly Func<string, string> keysNow;
    private readonly List<Bitmap> pictures = new List<Bitmap>();

    /// <summary>Draws a page.</summary>
    /// <param name="page">The page.</param>
    /// <param name="keysNow">Gives the keys in use for the usual keys. Example: "F1" gives "F9" when the user changed it.</param>
    public WikiPageView(WikiPage page, Func<string, string> keysNow)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(keysNow);
        this.page = page;
        this.keysNow = keysNow;
        Spacing = 8;
        MaxWidth = 860;
        foreach (WikiBlock block in page.Blocks)
        {
            Control? control = ControlOf(block);
            if (control != null)
            {
                Children.Add(control);
            }
        }
    }

    /// <summary>A link was clicked; its target is as written in the page.</summary>
    public event EventHandler<string>? LinkClicked;

    /// <summary>The page drawn.</summary>
    public WikiPage Page
    {
        get { return page; }
    }

    /// <summary>Frees the pictures (several million points each); call it when the page is no longer shown.</summary>
    public void Release()
    {
        Children.Clear();
        foreach (Bitmap picture in pictures)
        {
            picture.Dispose();
        }

        pictures.Clear();
    }

    /// <summary>The keys in use for the usual keys written in a page.</summary>
    /// <param name="usual">The usual keys. Example: "Ctrl+S".</param>
    /// <param name="keys">The keys in use.</param>
    /// <returns>The keys to write; "(no key)" when the user took them away.</returns>
    public static string KeysInUse(string usual, ShortcutKeys keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        foreach (ShortcutCommand command in Shortcuts.All)
        {
            if (KeyText.Describe(command.Keys) == usual)
            {
                string now = keys.WordsOf(command.Id);
                return now.Length > 0 ? now : "(no key)";
            }
        }

        return usual;
    }

    private Control? ControlOf(WikiBlock block)
    {
        switch (block.Kind)
        {
            case WikiBlockKind.Heading:
                TextBlock heading = TextOf(block.Pieces);
                heading.Classes.Add(block.Number == 1 ? "title" : block.Number == 2 ? "name" : "heading");
                heading.Margin = new Thickness(0, block.Number == 1 ? 0 : 10, 0, 0);
                return heading;
            case WikiBlockKind.Bullet:
                return MarkedLine("•", block);
            case WikiBlockKind.Step:
                return MarkedLine(block.Number + ".", block);
            case WikiBlockKind.Table:
                return TableOf(block);
            case WikiBlockKind.Picture:
                return PictureOf(block);
            default:
                return TextOf(block.Pieces);
        }
    }

    // A dot or a number, then the words, which stay beside it when they wrap.
    private Control MarkedLine(string mark, WikiBlock block)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("26,*") };
        line.Children.Add(new TextBlock { Text = mark, Margin = new Thickness(6, 0, 0, 0) });
        TextBlock words = TextOf(block.Pieces);
        Grid.SetColumn(words, 1);
        line.Children.Add(words);
        return line;
    }

    private Control TableOf(WikiBlock block)
    {
        Grid grid = new Grid();
        foreach (int letters in ColumnLetters(block))
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(letters, GridUnitType.Star));
        }

        for (int row = 0; row < block.Rows.Count; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int column = 0; column < block.Rows[row].Count; column++)
            {
                TextBlock words = TextOf(block.Rows[row][column]);
                if (row == 0)
                {
                    words.FontWeight = FontWeight.Bold;
                }

                Border cell = new Border { Child = words, Padding = new Thickness(6, 4), BorderThickness = new Thickness(0, 0, 0, 1) };
                UiColours.Paint(cell, Border.BorderBrushProperty, UiColours.LineBrush);
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }

        return grid;
    }

    // The longest cell of each column, in letters: columns share the width in this proportion.
    private static int[] ColumnLetters(WikiBlock block)
    {
        int[] longest = new int[block.Rows[0].Count];
        foreach (IReadOnlyList<IReadOnlyList<WikiPiece>> row in block.Rows)
        {
            for (int column = 0; column < row.Count && column < longest.Length; column++)
            {
                int letters = 0;
                foreach (WikiPiece piece in row[column])
                {
                    letters += piece.Text.Length;
                }

                longest[column] = Math.Clamp(Math.Max(longest[column], letters), 14, LongestColumn);
            }
        }

        return longest;
    }

    private Control? PictureOf(WikiBlock block)
    {
        Bitmap? picture = WikiFiles.OpenPicture(WikiLibrary.PathOf(page.Path, block.File));
        if (picture == null)
        {
            return null;
        }

        pictures.Add(picture);
        Image image = new Image
        {
            Source = picture,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            MaxWidth = picture.PixelSize.Width / PictureScale,
        };
        RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.HighQuality);
        AutomationProperties.SetName(image, block.Pieces[0].Text);
        Border frame = new Border { Child = image, BorderThickness = new Thickness(1), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        UiColours.Paint(frame, Border.BorderBrushProperty, UiColours.CardLineBrush);
        return frame;
    }

    // One text with all its pieces. Where each link starts and ends is kept for the clicks.
    private TextBlock TextOf(IReadOnlyList<WikiPiece> pieces)
    {
        TextBlock text = new TextBlock { TextWrapping = TextWrapping.Wrap };
        List<(int From, int To, string Target)> links = new List<(int From, int To, string Target)>();
        StringBuilder written = new StringBuilder();
        foreach (WikiPiece piece in pieces)
        {
            Run run = RunOf(piece);
            if (piece.Style == WikiStyle.Link)
            {
                links.Add((written.Length, written.Length + run.Text!.Length, piece.Target));
            }

            written.Append(run.Text);
            text.Inlines!.Add(run);
        }

        if (links.Count > 0)
        {
            text.Background = Brushes.Transparent;  // else the mouse is only noticed on the letters themselves
            string? pressed = null;  // the link the button went down on: only a whole click on it counts
            text.PointerPressed += (sender, e) => pressed = LinkAt(text, links, e);
            text.PointerMoved += (sender, e) => text.Cursor = LinkAt(text, links, e) == null ? null : Hand;
            text.PointerReleased += (sender, e) =>
            {
                string? target = LinkAt(text, links, e);
                if (target != null && target == pressed && e.InitialPressMouseButton == MouseButton.Left)
                {
                    LinkClicked?.Invoke(this, target);
                }
            };
        }

        return text;
    }

    private Run RunOf(WikiPiece piece)
    {
        Run run = new Run(piece.Text);
        switch (piece.Style)
        {
            case WikiStyle.Bold:
                run.FontWeight = FontWeight.Bold;
                break;
            case WikiStyle.Key:
                run.Text = "\u00A0" + keysNow(piece.Text) + "\u00A0";  // spaces that never end a line, inside the coloured box
                UiColours.Paint(run, TextElement.BackgroundProperty, UiColours.HoverBrush);
                break;
            case WikiStyle.Code:
                run.FontStyle = FontStyle.Italic;
                break;
            case WikiStyle.Link:
                run.TextDecorations = TextDecorations.Underline;
                UiColours.Paint(run, TextElement.ForegroundProperty, UiColours.LinkBrush);
                break;
        }

        return run;
    }

    // The target of the link under the mouse, or null.
    private static string? LinkAt(TextBlock text, List<(int From, int To, string Target)> links, PointerEventArgs e)
    {
        TextHitTestResult hit = text.TextLayout.HitTestPoint(e.GetPosition(text));
        if (!hit.IsInside)
        {
            return null;
        }

        foreach ((int From, int To, string Target) link in links)
        {
            if (hit.TextPosition >= link.From && hit.TextPosition < link.To)
            {
                return link.Target;
            }
        }

        return null;
    }
}
