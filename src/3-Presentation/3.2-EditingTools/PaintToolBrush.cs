// PaintToolBrush.cs
//
// WHAT: another part of the PaintTool class ("partial class"): the round
// brush and the number modes (the project owner's requests after 0.18.0).
//   - BRUSH: with BrushPixels above 0, every province under a circle of
//     that radius round the cursor is marked, and every city whose square
//     lies in the circle (BrushCircle.cs). 0 is the fine point of 10c.
//   - NUMBERS: for a number attribute, NumberMode says whether the stroke
//     sets the value (as before), adds it, or subtracts it, with
//     AddToNumberCommand (subset 1.5). A province with no value counts as 0.
//
// WHY "ADD" NEEDS ITS OWN COMMAND: setting gives every province the same
// value; adding gives each its own new value (its old one plus X).

using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>What a stroke does to a number attribute.</summary>
public enum PaintNumberMode
{
    /// <summary>Every province painted gets the number (the default).</summary>
    Set,

    /// <summary>The number is added to each province's own value.</summary>
    Add,

    /// <summary>The number is subtracted from each province's own value.</summary>
    Subtract,
}

/// <summary>The brush and number modes of the Paint tool (see the file header).</summary>
public sealed partial class PaintTool
{
    // The cursor's last position on screen (where the brush circle is drawn), or null before any move.
    private Position? cursor;

    /// <summary>The brush's radius in screen pixels; 0 (the default) paints only what is under the cursor's point.</summary>
    public double BrushPixels { get; set; }

    /// <summary>For a number attribute: set, add or subtract (see <see cref="PaintNumberMode"/>).</summary>
    public PaintNumberMode NumberMode { get; set; } = PaintNumberMode.Set;

    // True when the stroke adds to (or subtracts from) numbers instead of setting a value.
    private bool AddsNumber
    {
        get
        {
            return NumberMode != PaintNumberMode.Set && GroupLevelId == null
                && Value != null && Value.Kind == AttributeKind.Number;
        }
    }

    // Runs the stroke's command on the marked provinces and cities.
    private CommandResult Execute(List<string> provinces)
    {
        if (GroupLevelId != null)
        {
            return editor.Execute(new PlaceInGroupCommand(AttributeId!, provinces, GroupLevelId, Value?.ChoiceId, null, editor.Features));
        }

        if (AddsNumber)
        {
            double amount = NumberMode == PaintNumberMode.Add ? Value!.Number : -Value!.Number;
            return editor.Execute(new AddToNumberCommand(AttributeId!, provinces, amount, editor.Features));
        }

        return editor.Execute(new SetAttributeValueCommand(AttributeId!, provinces, Value, editor.Features));
    }

    // Marks every province and city under the brush's circle round a screen point.
    private void MarkCircle(Position screen)
    {
        // Cities first: a city's square inside the circle is painted.
        double reach = (BrushPixels + FeaturePainter.CityHalfPixels) / view.Viewport.Scale;
        Position centre = view.Viewport.ToMap(screen);
        foreach (City city in editor.Features.Cities)
        {
            if (SegmentMath.Distance(city.Position, centre) <= reach)
            {
                Mark(city.Id);
            }
        }

        foreach (Position point in BrushCircle.PointsInside(screen, BrushPixels))
        {
            Mark(editor.Map.FindProvinceAt(view.Viewport.ToMap(point)));
        }
    }

    // The brush's circle at the cursor (nothing for the fine point).
    private void PaintBrushOutline(DrawingContext context)
    {
        if (BrushPixels > 0 && cursor != null)
        {
            BrushCircle.DrawOutline(context, cursor.Value, BrushPixels);
        }
    }
}
