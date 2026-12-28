// RuleHexagon.cs (subset 3.3 Interface)
//
// WHAT: the look of a condition of "who can vote", as in Scratch 3
// (https://scratch.mit.edu): a HEXAGON, whose pointed ends say "this is true or
// false". A question is blue, with its choices in round fields. "And", "or" and
// "not" are green and hold other hexagons on the same line; a place still empty is
// a dark hexagon (RuleSlot).
//
// WHAT DIFFERS FROM SCRATCH, on purpose: Scratch lets a long condition grow to the
// right without end. Here it goes on in a second row inside the same hexagon, so
// that the whole rule is always seen. The shapes were compared with those drawn
// by Scratch's own code (github.com/scratchfoundation/scratch-blocks), written
// again here from their look only.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A condition: a question, or "and", "or", "not" around others (see the file header).</summary>
internal sealed class RuleHexagon : Decorator
{
    /// <summary>How long the pointed ends are at most.</summary>
    public const double MostPoint = 13;

    private readonly RuleRows rows;
    private bool isMarked;

    /// <summary>Creates an empty hexagon.</summary>
    /// <param name="rule">What it stands for.</param>
    public RuleHexagon(VoterRule rule)
    {
        Rule = rule;
        rows = new RuleRows(rule is RuleGroup);
        Child = rows;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
    }

    /// <summary>What the block stands for.</summary>
    public VoterRule Rule { get; }

    /// <summary>What is on it, in order: words, fields, other hexagons, empty places.</summary>
    public Controls Children
    {
        get { return rows.Children; }
    }

    /// <summary>True while a dragged "and", "or" or "not" would take this block in.</summary>
    public bool IsMarked
    {
        get
        {
            return isMarked;
        }

        set
        {
            isMarked = value;
            InvalidateVisual();
        }
    }

    /// <summary>The blocks it holds, in order.</summary>
    /// <returns>The hexagons; none for a question.</returns>
    public List<RuleHexagon> Blocks()
    {
        List<RuleHexagon> blocks = new List<RuleHexagon>();
        foreach (Control child in Children)
        {
            if (child is RuleHexagon block)
            {
                blocks.Add(block);
            }
        }

        return blocks;
    }

    /// <summary>The outline of a hexagon.</summary>
    /// <param name="size">Its size.</param>
    /// <returns>The shape; when it is high, its ends keep the same short points.</returns>
    public static StreamGeometry Shape(Size size)
    {
        double right = size.Width - 0.5;
        double bottom = size.Height - 0.5;
        double point = Math.Min(MostPoint, size.Height / 2);
        StreamGeometry shape = new StreamGeometry();
        using StreamGeometryContext pen = shape.Open();
        pen.BeginFigure(new Point(point, 0.5), true);
        pen.LineTo(new Point(right - point, 0.5));
        pen.LineTo(new Point(right, point));
        pen.LineTo(new Point(right, size.Height - point));
        pen.LineTo(new Point(right - point, bottom));
        pen.LineTo(new Point(point, bottom));
        pen.LineTo(new Point(0.5, size.Height - point));
        pen.LineTo(new Point(0.5, point));
        pen.EndFigure(true);
        return shape;
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        IBrush fill = UiColours.BrushOf(this, Rule is RuleGroup ? UiColours.OperatorBlockBrush : UiColours.BlockBrush);
        IPen line = isMarked ? new Pen(UiColours.LightFill, 2) : new Pen(new SolidColorBrush(Colors.Black, 0.35), 1);
        context.DrawGeometry(fill, line, Shape(Bounds.Size));
    }
}

/// <summary>An empty place for a condition: a dark hexagon, as in Scratch. A click fills it too.</summary>
internal sealed class RuleSlot : Control
{
    private bool isMarked;

    /// <summary>Creates a place.</summary>
    /// <param name="into">The group it belongs to.</param>
    /// <param name="width">Its width.</param>
    public RuleSlot(RuleGroup into, double width = 40)
    {
        Into = into;
        Width = width;
        Height = width < 30 ? 16 : 22;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>The group it belongs to.</summary>
    public RuleGroup Into { get; }

    /// <summary>True while a dragged block would go there.</summary>
    public bool IsMarked
    {
        get
        {
            return isMarked;
        }

        set
        {
            isMarked = value;
            InvalidateVisual();
        }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        IBrush fill = isMarked ? UiColours.LightFill : new SolidColorBrush(Colors.Black, 0.32);
        context.DrawGeometry(fill, null, RuleHexagon.Shape(Bounds.Size));
    }
}
