// FamilyTreeDrawing.cs (subset 3.3 Interface)
//
// WHAT: draws a laid-out family tree (FamilyTree, subset 1.9) on a canvas:
// one box per person (name, years, "out of wedlock", and how they are at
// the date shown: "alive, 34"), and the lines:
//   - parent to child: down from the parent, across, down to the child;
//   - adoptive parent to child: the same, dashed;
//   - spouses: a double line between the two boxes, over the boxes in
//     between when there are some.
// The person selected has a thicker frame and stronger lines; people not alive at the
// date shown are paler. A thin band at the top of a box has the colour of
// the person's lineage (format 1.14), so houses can be told apart at a
// glance. A person's portrait (format 1.29) is on the left of their box.
// A click on a box selects that person, a double-click opens their
// character sheet. At the lower right corner of a box, "+" shows the
// relatives still hidden and "−" hides those reached through the person
// (GrownTree, subset 1.9); each is there only when it has something to do.
// When several families share the room between two generations, each has
// its own height for its horizontal lines (FamilyTreeLanes, subset 1.9).
// The lines are drawn by the other part, FamilyTreeDrawingLines.cs.
//
// WHY SHAPES ON A CANVAS (not one big picture): each box is a control, so
// it can be clicked, and the canvas grows with the tree inside a scroller.
//
// WHY THE COLOURS OF CARDS (UiColours.Card...): a box and its text change
// together with the theme, so the text is always readable on its box.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the clicks on a family tree do; each is called with a person's ID.</summary>
/// <param name="Select">A click on a box.</param>
/// <param name="OpenSheet">A double-click on a box.</param>
/// <param name="Open">A click on "+".</param>
/// <param name="Fold">A click on "−".</param>
public sealed record FamilyTreeActions(Action<string> Select, Action<string> OpenSheet, Action<string> Open, Action<string> Fold);

/// <summary>Draws a family tree on a canvas (see the file header).</summary>
public sealed partial class FamilyTreeDrawing
{
    /// <summary>Width of a box, in pixels.</summary>
    public const double BoxWidth = 160;

    /// <summary>Height of a box, in pixels.</summary>
    public const double BoxHeight = 70;

    /// <summary>Width of a portrait in a box, in pixels.</summary>
    public const double PortraitWidth = 42;

    private const double SlotWidth = 180;    // box width plus the gap between boxes
    private const double Margin = 30;
    private const double SignSize = 20;      // the "+" and "−"

    private readonly Dictionary<string, Point> topLeft = new Dictionary<string, Point>(StringComparer.Ordinal);
    private readonly Dictionary<string, Border> frames = new Dictionary<string, Border>(StringComparer.Ordinal);
    private readonly FamilyTreeActions actions;
    private string? selectedId;

    // Who was pressed last: a double-click counts only when both presses are
    // on the same box (the first one of a quick "+" moves the boxes).
    private string? pressedId;

    /// <summary>Draws the tree.</summary>
    /// <param name="book">The characters (for names and dates).</param>
    /// <param name="grown">The laid-out tree, and who can be opened or folded.</param>
    /// <param name="shownNumber">The number of the date shown (ages, paler boxes), or null for none.</param>
    /// <param name="actions">What clicks do.</param>
    /// <param name="portraitOf">Gives the portrait of a character's ID (null for none).</param>
    public FamilyTreeDrawing(CharacterBook book, GrownTree grown, double? shownNumber, FamilyTreeActions actions, Func<string, Bitmap?> portraitOf)
    {
        ArgumentNullException.ThrowIfNull(portraitOf);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(grown);
        ArgumentNullException.ThrowIfNull(actions);
        this.actions = actions;
        FamilyTree tree = grown.Tree;
        Dictionary<TreeLine, TreeLane> lanes = FamilyTreeLanes.Of(tree);
        PlaceBoxes(tree, lanes);
        foreach (TreeLine line in tree.Lines)
        {
            DrawLine(line, lanes.GetValueOrDefault(line) ?? new TreeLane(0, 1));  // first, so the boxes cover the line ends
        }

        foreach (TreeBox box in tree.Boxes)
        {
            Character? person = book.Find(box.CharacterId);
            if (person != null)
            {
                DrawBox(person, book.FindLineage(person.LineageId), shownNumber, portraitOf(person.Id));
                DrawSigns(person, grown.HiddenRelatives(person.Id), grown.ReachedThrough(person.Id));
            }
        }
    }

    /// <summary>The canvas with the whole tree, sized to hold it.</summary>
    public Canvas Canvas { get; } = new Canvas();

    /// <summary>The centre of a person's box, in canvas pixels (to scroll to it).</summary>
    /// <param name="characterId">The person.</param>
    /// <returns>The point, or null when they are not in the tree.</returns>
    public Point? CentreOf(string characterId)
    {
        return topLeft.TryGetValue(characterId, out Point place)
            ? new Point(place.X + BoxWidth / 2, place.Y + BoxHeight / 2)
            : null;
    }

    /// <summary>Gives the thick frame and stronger lines to a person, and takes them from the one who had them.</summary>
    /// <param name="characterId">The person selected.</param>
    public void Select(string characterId)
    {
        if (selectedId != null && frames.TryGetValue(selectedId, out Border? before))
        {
            SetFrame(before, false);
            SetLines(selectedId, false);
        }

        selectedId = characterId;
        if (frames.TryGetValue(characterId, out Border? now))
        {
            SetFrame(now, true);
            SetLines(characterId, true);
        }
    }

    private static void SetFrame(Border frame, bool selected)
    {
        frame[!Border.BorderBrushProperty] = UiColours.Live(selected ? UiColours.FocusLineBrush : UiColours.TreeLineBrush);
        frame.BorderThickness = new Thickness(selected ? 3 : 1);
    }

    // Slots to pixels: the leftmost box and the top row start at the margin.
    // The room above a row grows with the number of families whose lines cross it.
    private void PlaceBoxes(FamilyTree tree, Dictionary<TreeLine, TreeLane> lanes)
    {
        if (tree.Boxes.Count == 0)
        {
            return;
        }

        double minX = double.MaxValue;
        double maxX = double.MinValue;
        int minRow = int.MaxValue;
        int maxRow = int.MinValue;
        foreach (TreeBox box in tree.Boxes)
        {
            minX = Math.Min(minX, box.X);
            maxX = Math.Max(maxX, box.X);
            minRow = Math.Min(minRow, box.Row);
            maxRow = Math.Max(maxRow, box.Row);
        }

        Dictionary<string, int> rowOf = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (TreeBox box in tree.Boxes)
        {
            rowOf[box.CharacterId] = box.Row;
        }

        foreach ((TreeLine line, TreeLane lane) in lanes)
        {
            roomAbove[rowOf[line.ToId]] = Math.Max(LineRoom, LaneHeight * (lane.Count + 1));
        }

        double[] tops = new double[maxRow - minRow + 1];
        tops[0] = Margin;
        for (int i = 1; i < tops.Length; i++)
        {
            tops[i] = tops[i - 1] + BoxHeight + roomAbove.GetValueOrDefault(minRow + i, LineRoom);
        }

        foreach (TreeBox box in tree.Boxes)
        {
            topLeft[box.CharacterId] = new Point(Margin + (box.X - minX) * SlotWidth, tops[box.Row - minRow]);
        }

        Canvas.Width = 2 * Margin + (maxX - minX) * SlotWidth + BoxWidth;
        Canvas.Height = tops[^1] + BoxHeight + Margin;
    }

    private void DrawBox(Character person, Lineage? lineage, double? shownNumber, Bitmap? portrait)
    {
        StackPanel text = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Center };
        text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = person.ShownName, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center });
        string years = person.YearsText + (person.OutOfWedlock ? (person.YearsText.Length > 0 ? " · " : "") + "out of wedlock" : "");
        if (years.Length > 0)
        {
            text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = years, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize), Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
        }

        bool alive = shownNumber == null || LifeSpan.IsAliveAt(person, shownNumber.Value);
        if (shownNumber != null)
        {
            text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = LifeSpan.InWords(person, shownNumber.Value), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize), Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
        }

        Border frame = new Border
        {
            Width = BoxWidth,
            Height = BoxHeight,
            [!Border.BackgroundProperty] = UiColours.Live(UiColours.CardBrush),
            CornerRadius = new CornerRadius(6),
            Opacity = alive ? 1 : 0.55,
            Child = WithLineageBand(text, lineage, portrait),
            Cursor = new Cursor(StandardCursorType.Hand),
            Tag = person.Id,
        };
        SetFrame(frame, false);
        if (lineage != null)
        {
            ToolTip.SetTip(frame, lineage.FullName);
        }

        frame.PointerPressed += (sender, e) => OnBoxPressed(person.Id, e);
        frames[person.Id] = frame;
        PutOnCanvas(frame, topLeft[person.Id]);
    }

    // One press selects, a second one on the same box opens the character sheet.
    private void OnBoxPressed(string id, PointerPressedEventArgs e)
    {
        if (!e.Properties.IsLeftButtonPressed)
        {
            return;  // the other buttons move the view (FamilyTreeWindowMove.cs)
        }

        e.Handled = true;
        if (e.ClickCount == 2 && pressedId == id)
        {
            // After the click: opening a window must not happen while the box still handles the press.
            Dispatcher.UIThread.Post(() => actions.OpenSheet(id));
            return;
        }

        pressedId = id;
        actions.Select(id);
    }

    // "+" at the lower right corner of the box, "−" left of it. They are
    // beside the box and not inside, so that a paler box keeps clear signs.
    private void DrawSigns(Character person, int hidden, int through)
    {
        Point corner = new Point(topLeft[person.Id].X + BoxWidth - SignSize - 4, topLeft[person.Id].Y + BoxHeight - SignSize / 2);
        if (hidden > 0)
        {
            string tip = hidden == 1 ? "Show 1 more relative" : "Show " + hidden + " more relatives";
            PutOnCanvas(MakeSign("Plus", tip, () => actions.Open(person.Id)), corner);
        }

        if (through > 0)
        {
            string tip = through == 1 ? "Hide the person reached through " + person.ShownName : "Hide the " + through + " people reached through " + person.ShownName;
            PutOnCanvas(MakeSign("Minus", tip, () => actions.Fold(person.Id)), corner - new Point(SignSize + 4, 0));
        }
    }

    private static Button MakeSign(string icon, string tip, Action pressed)
    {
        Button sign = UiIcon.ButtonWith(icon, tip, 12);
        sign.Classes.Add("sign");  // Styles.axaml: a small round card
        sign.Width = SignSize;
        sign.Height = SignSize;

        // After the click: the tree, this button included, is drawn again.
        sign.Click += (sender, e) => Dispatcher.UIThread.Post(pressed);
        return sign;
    }

    private void PutOnCanvas(Control control, Point place)
    {
        Canvas.SetLeft(control, place.X);
        Canvas.SetTop(control, place.Y);
        Canvas.Children.Add(control);
    }

    // The box's text under a thin band of the lineage's colour (no band without a lineage), with the portrait on the left (when there is one).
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
