// VoterRuleBoardDrag.cs (subset 3.3 Interface)
//
// WHAT: another part of the VoterRuleBoard class ("partial class"): dragging a
// block. A picture of it follows the mouse, and a line shows where it will go.
// Let go over the rule, it goes there; let go elsewhere, a block of the rule is
// removed, and a piece goes back.
//
// WHY NOT the drag and drop of the system: it is meant for files between
// windows, shows its own small arrow instead of the block, and differs between
// Windows and macOS. Here the board simply follows the mouse until its button is
// released ("capture").

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Dragging the blocks (see the file header).</summary>
internal sealed partial class VoterRuleBoard
{
    // How far the mouse moves before a press becomes a drag: a hand is never quite still.
    private const double DragStart = 4;

    private RuleBlock? held;       // the block under the pressed button
    private Point pressedAt;
    private Point heldAt;          // where in the block it was pressed
    private RuleBlock? picture;    // what follows the mouse, once the drag has begun
    private Border? landing;       // the line where it will go
    private RuleGroup? target;     // the group it is over; null: outside the rule
    private int targetIndex;

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (held == null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            held = null;  // a click on a piece ends in its button: the board is not told
            return;
        }

        Point at = e.GetPosition(this);
        if (picture == null)
        {
            if (Math.Abs(at.X - pressedAt.X) + Math.Abs(at.Y - pressedAt.Y) < DragStart)
            {
                return;
            }

            BeginDrag(e);
        }

        e.Handled = true;
        Canvas.SetLeft(picture!, at.X - heldAt.X);
        Canvas.SetTop(picture!, at.Y - heldAt.Y);
        FindTarget(at);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        RuleBlock? dropped = picture == null ? null : held;
        RuleGroup? into = target;
        int index = targetIndex;
        EndDrag();
        if (dropped == null)
        {
            return;  // a simple click: a piece adds itself, a block does nothing
        }

        e.Pointer.Capture(null);
        e.Handled = true;
        if (into != null)
        {
            // Dropped where it already is: nothing to save.
            int before = IndexIn(into, dropped.Rule);
            if (before < 0 || (index != before && index != before + 1))
            {
                PutIn(dropped.Rule, into, index);
            }
        }
        else if (VoterRuleEditing.Holds(rule, dropped.Rule))
        {
            set(VoterRuleEditing.Without(rule, dropped.Rule));
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (ReferenceEquals(e.Source, this))
        {
            EndDrag();  // another window came in front: nothing moves
        }
    }

    // A button is pressed on a block or on a piece: it may be the beginning of a drag.
    private void Press(RuleBlock block, PointerPressedEventArgs e)
    {
        // A press on a value or on "✕" belongs to that button, not to the block under it.
        bool isOnButton = (e.Source as Visual)?.FindAncestorOfType<Button>(true) is Button button && block.IsVisualAncestorOf(button);
        bool isOnChoice = (e.Source as Visual)?.FindAncestorOfType<ComboBox>(true) != null;
        if (picture != null || isOnButton || isOnChoice || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        held = block;
        pressedAt = e.GetPosition(this);
        heldAt = e.GetPosition(block);
        if (VoterRuleEditing.Holds(rule, block.Rule))
        {
            e.Pointer.Capture(this);
            e.Handled = true;  // the group around it must not be dragged too
        }
    }

    private void BeginDrag(PointerEventArgs e)
    {
        e.Pointer.Capture(this);
        picture = MakeBlock(held!.Rule);
        picture.Opacity = 0.85;
        landing = new Border { Height = 4, Width = 160, CornerRadius = new CornerRadius(2), IsVisible = false };
        UiColours.Paint(landing, Border.BackgroundProperty, UiColours.FocusLineBrush);
        over.Children.Add(landing);
        over.Children.Add(picture);
        if (VoterRuleEditing.Holds(rule, held.Rule))
        {
            held.Opacity = 0.35;  // where it was
        }
    }

    private void EndDrag()
    {
        if (held != null)
        {
            held.Opacity = 1;
        }

        held = null;
        picture = null;
        landing = null;
        target = null;
        over.Children.Clear();
    }

    // The innermost group under the mouse, and the place among its blocks.
    private void FindTarget(Point at)
    {
        RuleBlock? group = GroupAt(hat, at);
        target = group == null ? null : (RuleGroup)group.Rule;
        landing!.IsVisible = target != null;
        picture!.Opacity = target == null ? 0.5 : 0.85;  // paler outside: let go there, it is removed
        if (group == null)
        {
            return;
        }

        Point corner = group.Inside!.TranslatePoint(default, this) ?? default;
        double y = corner.Y;
        targetIndex = 0;
        foreach (Control child in group.Inside!.Children)
        {
            if (child is RuleBlock && at.Y > corner.Y + child.Bounds.Center.Y)
            {
                targetIndex++;
                y = corner.Y + child.Bounds.Bottom;
            }
        }

        Canvas.SetLeft(landing, corner.X);
        Canvas.SetTop(landing, y - 1);
    }

    // The deepest group whose surface holds the point; never the dragged block itself.
    private RuleBlock? GroupAt(RuleBlock group, Point at)
    {
        if (group.Inside == null || ReferenceEquals(group, held))
        {
            return null;
        }

        foreach (Control child in group.Inside.Children)
        {
            if (child is RuleBlock inner && GroupAt(inner, at) is RuleBlock found)
            {
                return found;
            }
        }

        // The rule takes the whole width of the board: aiming must be easy.
        Point corner = group.TranslatePoint(default, this) ?? default;
        double right = group.IsHat ? Bounds.Width : corner.X + group.Bounds.Width;
        double bottom = corner.Y + group.Bounds.Height + (group.IsHat ? 10 : 0);
        return at.X >= corner.X - 4 && at.X <= right && at.Y >= corner.Y && at.Y <= bottom ? group : null;
    }

    private static int IndexIn(RuleGroup group, VoterRule block)
    {
        for (int i = 0; i < group.Blocks.Count; i++)
        {
            if (ReferenceEquals(group.Blocks[i], block))
            {
                return i;
            }
        }

        return -1;
    }
}
