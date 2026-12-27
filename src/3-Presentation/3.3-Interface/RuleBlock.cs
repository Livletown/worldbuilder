// RuleBlock.cs (subset 3.3 Interface)
//
// WHAT: the look of one block of "who can vote", after Scratch
// (https://scratch.mit.edu): a coloured piece with a notch at its top left and a
// tab under it, so that blocks look as if they click together. A block that
// holds others has the shape of a C: its head, the room for the blocks, its foot.
//
// WHY THAT LOOK: the shape says what can be done with it (put pieces under one
// another, and inside the C), without a word of explanation.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One block (see the file header).</summary>
internal sealed class RuleBlock : Decorator
{
    private const double Corner = 5;
    private const double NotchLeft = 14;
    private const double NotchWidth = 20;
    private const double NotchDepth = 5;
    private const double ArmWidth = 12;  // the left side of the C
    private const double FootHeight = 14;
    private readonly bool isGroup;

    /// <summary>Creates a block.</summary>
    /// <param name="rule">What it stands for.</param>
    /// <param name="head">The words and buttons on it.</param>
    /// <param name="inside">For a group: the panel of its blocks; null for a question.</param>
    public RuleBlock(VoterRule rule, Control head, Panel? inside)
    {
        Rule = rule;
        Inside = inside;
        isGroup = inside != null;
        HorizontalAlignment = HorizontalAlignment.Left;
        TextElementForeground(head);
        head.Margin = new Thickness(10, NotchDepth + 3, 8, 5);
        if (inside == null)
        {
            Child = head;
        }
        else
        {
            inside.Margin = new Thickness(ArmWidth, 0, 0, FootHeight);
            inside.MinHeight = 26;
            StackPanel both = new StackPanel();
            both.Children.Add(head);
            both.Children.Add(inside);
            Child = both;
        }

        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
    }

    /// <summary>What the block stands for.</summary>
    public VoterRule Rule { get; }

    /// <summary>The panel of the blocks it holds; null for a question.</summary>
    public Panel? Inside { get; }

    /// <summary>True for a group shown as a small piece to take, without room for blocks: it keeps the colour of groups.</summary>
    public bool IsPiece { get; init; }

    /// <summary>True for the outermost block: a round top, and nothing goes above or under it.</summary>
    public bool IsHat { get; init; }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        IBrush fill = UiColours.BrushOf(this, isGroup || IsPiece ? UiColours.GroupBlockBrush : UiColours.BlockBrush);
        IPen edge = new Pen(new SolidColorBrush(Colors.Black, 0.28), 1);
        context.DrawGeometry(fill, edge, Shape());
    }

    // The outline, clockwise from the top left corner.
    private StreamGeometry Shape()
    {
        double right = Bounds.Width - 0.5;
        double bottom = Bounds.Height - 0.5;
        StreamGeometry shape = new StreamGeometry();
        using StreamGeometryContext pen = shape.Open();
        double round = IsHat ? 12 : Corner;
        pen.BeginFigure(new Point(0.5, round), true);
        pen.QuadraticBezierTo(new Point(0.5, 0.5), new Point(round, 0.5));
        if (!IsHat)
        {
            Notch(pen, 0.5, NotchLeft, false);
        }

        pen.LineTo(new Point(right - round, 0.5));
        pen.QuadraticBezierTo(new Point(right, 0.5), new Point(right, round));
        if (Inside != null)
        {
            // Into the C and out again. The blocks inside begin with a notch: the tab above them fits in it.
            double top = Inside.Bounds.Top;
            double foot = Inside.Bounds.Bottom;
            pen.LineTo(new Point(right, top));
            Notch(pen, top, ArmWidth + NotchLeft, true);
            pen.LineTo(new Point(ArmWidth, top));
            pen.LineTo(new Point(ArmWidth, foot));
            pen.LineTo(new Point(right, foot));
        }

        pen.LineTo(new Point(right, bottom - Corner));
        pen.QuadraticBezierTo(new Point(right, bottom), new Point(right - Corner, bottom));
        if (!IsHat)
        {
            Notch(pen, bottom, NotchLeft, true);
        }

        pen.LineTo(new Point(Corner, bottom));
        pen.QuadraticBezierTo(new Point(0.5, bottom), new Point(0.5, bottom - Corner));
        pen.EndFigure(true);
        return shape;
    }

    // The notch of a top edge (drawn from left to right), or the tab of a bottom edge (from right to left).
    private static void Notch(StreamGeometryContext pen, double y, double left, bool fromRight)
    {
        Point[] corners =
        {
            new Point(left, y), new Point(left + 4, y + NotchDepth), new Point(left + NotchWidth - 4, y + NotchDepth), new Point(left + NotchWidth, y),
        };
        for (int i = 0; i < corners.Length; i++)
        {
            pen.LineTo(corners[fromRight ? corners.Length - 1 - i : i]);
        }
    }

    // White writing on every block, whatever the theme.
    private static void TextElementForeground(Control head)
    {
        head.SetValue(Avalonia.Controls.Documents.TextElement.ForegroundProperty, UiColours.LightInk);
    }
}
