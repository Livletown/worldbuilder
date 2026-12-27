// FamilyTreeDrawingBoxes.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilyTreeDrawing class ("partial class"): one
// box, with the person's name, years and age, the band of their lineage's
// colour and their portrait. See the header of FamilyTreeDrawing.cs.

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The boxes of a family tree (see the file header).</summary>
public sealed partial class FamilyTreeDrawing
{
    private void DrawBox(Character person, Lineage? lineage, double? shownNumber, Bitmap? portrait)
    {
        StackPanel text = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Center };
        text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = person.ShownName, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center });
        string years = person.YearsText + (person.OutOfWedlock ? (person.YearsText.Length > 0 ? " · " : "") + "out of wedlock" : "");
        if (years.Length > 0)
        {
            text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = years, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize), Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
        }

        // In the tree of an office, a holder shows their years in office; paler means "not a holder".
        bool strong = holderMarks != null ? IsHolder(person.Id) : shownNumber == null || LifeSpan.IsAliveAt(person, shownNumber.Value);
        if (holderMarks != null && holderMarks.TryGetValue(person.Id, out string? mark))
        {
            text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = mark, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize), FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center });
        }
        else if (shownNumber != null)
        {
            text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = LifeSpan.InWords(person, shownNumber.Value), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize), Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
        }

        Border frame = new Border
        {
            Width = BoxWidth,
            Height = BoxHeight,
            [!Border.BackgroundProperty] = UiColours.Live(UiColours.CardBrush),
            CornerRadius = new CornerRadius(6),
            Opacity = strong ? 1 : 0.55,
            Child = WithLineageBand(text, lineage, portrait),
            Cursor = new Cursor(StandardCursorType.Hand),
            Tag = person.Id,
        };
        SetFrame(frame, false, IsHolder(person.Id));
        string? holderMark = holderMarks?.GetValueOrDefault(person.Id);

        // A nickname may be cut off in the box: the tip gives the whole name
        // (as CharacterBook.WholeNameOf does; the drawing has the lineage, not the book).
        string? wholeName = person.Nickname.Length == 0 ? null : CharacterNames.Write(person.Name, person.Nickname, lineage?.Name ?? "");
        string tip = string.Join("\n", new[] { wholeName, lineage?.FullName, holderMark }.Where(line => line != null));
        if (tip.Length > 0)
        {
            ToolTip.SetTip(frame, tip);  // the years in office may be cut off in the box
        }

        frame.PointerPressed += (sender, e) => OnBoxPressed(person.Id, e);
        frames[person.Id] = frame;
        PutOnCanvas(frame, topLeft[person.Id]);
    }

    // The box's text under a thin band of the lineage's colour (no band
    // without a lineage), with the portrait on the left (when there is one).
    private static Control WithLineageBand(Control text, Lineage? lineage, Bitmap? portrait)
    {
        DockPanel inside = new DockPanel { Margin = new Thickness(0) };
        Border band = new Border
        {
            Height = 5,
            CornerRadius = new CornerRadius(5, 5, 0, 0),
            Background = lineage == null
                ? Brushes.Transparent
                : new SolidColorBrush(Color.FromRgb(lineage.Colour.Red, lineage.Colour.Green, lineage.Colour.Blue)),
        };
        DockPanel.SetDock(band, Dock.Top);
        inside.Children.Add(band);
        if (portrait != null)
        {
            Border picture = new Border
            {
                Width = PortraitWidth,
                Margin = new Thickness(3, 2, 0, 3),
                CornerRadius = new CornerRadius(3),
                Background = PortraitBrush(portrait),
            };
            DockPanel.SetDock(picture, Dock.Left);
            inside.Children.Add(picture);
        }

        Border padded = new Border { Padding = new Thickness(4, 0, 4, 4), Child = text };
        inside.Children.Add(padded);
        return inside;
    }

    /// <summary>
    /// A brush that fills a shape with a portrait: the picture covers the
    /// whole shape and what is too much is cut, at the bottom rather than at
    /// the top, where the head usually is.
    /// </summary>
    /// <param name="portrait">The portrait.</param>
    /// <returns>The brush.</returns>
    public static IBrush PortraitBrush(Bitmap portrait)
    {
        return new ImageBrush(portrait) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Top };
    }
}
