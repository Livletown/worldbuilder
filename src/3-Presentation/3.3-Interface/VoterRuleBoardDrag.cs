// VoterRuleBoardDrag.cs (subset 3.3 Interface)
//
// WHAT: another part of the VoterRuleBoard class ("partial class"): dragging a
// block. A picture of it follows the mouse, and what is lit up shows what will
// happen when it is let go:
//   - an empty place turns white: it goes there;
//   - a white line between two blocks: it goes between them;
//   - a whole question has a white edge: the dragged "and", "or" or "not" takes it in.
// Let go elsewhere, a block of the rule is removed, and a piece goes back.
//
// WHY NOT the drag and drop of the system: it is meant for files between
// windows, shows its own small arrow instead of the block, and differs between
// Windows and macOS. Here the board simply follows the mouse until its button is
// released ("capture").

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Dragging the blocks (see the file header).</summary>
internal sealed partial class VoterRuleBoard
{
    // How far the mouse moves before a press becomes a drag: a hand is never quite still.
    private const double DragStart = 4;

    private RuleHexagon? held;     // the block under the pressed button
    private Point pressedAt;
    private Point heldAt;          // where in the block it was pressed
    private RuleHexagon? picture;  // what follows the mouse, once the drag has begun
    private Border? landing;       // the line where it will go
    private RuleGroup? target;     // the group it is over; null: outside the rule
    private int targetIndex;
    private RuleHexagon? takenIn;  // the question the dragged group would take in
    private RuleSlot? place;       // the empty place it would fill

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (held == null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        Point at = e.GetPosition(this);
        if (picture == null)
        {
            if (Math.Abs(at.X - pressedAt.X) + Math.Abs(at.Y - pressedAt.Y) < DragStart)
            {
                return;
            }

            BeginDrag();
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
        VoterRule? dropped = held?.Rule;
        bool isDragged = picture != null;
        RuleGroup? into = target;
        int index = targetIndex;
        VoterRule? wrapped = takenIn?.Rule;
        EndDrag();
        if (dropped == null)
        {
            return;
        }

        e.Pointer.Capture(null);
        e.Handled = true;
        bool isInRule = VoterRuleEditing.Holds(rule, dropped);
        if (!isDragged)
        {
            if (!isInRule)
            {
                Add(dropped);  // a simple click on a piece; on a block of the rule it does nothing
            }
        }
        else if (into == null)
        {
            if (isInRule)
            {
                Remove(dropped);
            }
        }
        else if (wrapped != null)
        {
            Save(VoterRuleEditing.Replace(rule, wrapped, new RuleGroup(((RuleGroup)dropped).Kind, new[] { wrapped })), null);
        }
        else
        {
            // Dropped where it already is: nothing to save.
            int before = IndexIn(into, dropped);
            if (!ReferenceEquals(dropped, rule) && (before < 0 || (index != before && index != before + 1)))
            {
                PutIn(dropped, into, index);
            }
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
    private void Press(RuleHexagon block, PointerPressedEventArgs e)
    {
        // A press on a field belongs to that field, not to the block under it.
        bool isOnField = (e.Source as Visual)?.FindAncestorOfType<Button>(true) is Button button && block.IsVisualAncestorOf(button);
        if (picture != null || isOnField || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        held = block;
        pressedAt = e.GetPosition(this);
        heldAt = e.GetPosition(block);
        e.Pointer.Capture(this);
        e.Handled = true;  // the group around it must not be dragged too
    }

    private void BeginDrag()
    {
        bool isInRule = VoterRuleEditing.Holds(rule, held!.Rule);
        picture = MakeBlock(held.Rule);
        picture.MaxWidth = Math.Max(120, Bounds.Width - 60);
        picture.Opacity = 0.85;
        landing = new Border { Width = 4, CornerRadius = new CornerRadius(2), Background = UiColours.LightFill, IsVisible = false };
        over.Children.Add(landing);
        over.Children.Add(picture);
        if (isInRule)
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

        Unmark();
        held = null;
        picture = null;
        landing = null;
        target = null;
        over.Children.Clear();
    }

    private void Unmark()
    {
        if (place != null)
        {
            place.IsMarked = false;
        }

        if (takenIn != null)
        {
            takenIn.IsMarked = false;
        }

        place = null;
        takenIn = null;
    }

    // Where the block would go if it were let go here.
    private void FindTarget(Point at)
    {
        Unmark();
        landing!.IsVisible = false;
        target = null;
        Rect whole = PlaceOf(stack);
        if (new Rect(whole.X - 4, whole.Y - 4, Math.Max(whole.Width, Bounds.Width) + 8, whole.Height + 12).Contains(at))
        {
            LookIn(rule, stack.FindDescendantOfType<RuleHexagon>(), at);
        }

        picture!.Opacity = target == null ? 0.5 : 0.85;  // paler outside: let go there, it is removed
    }

    // Finds the place in a group, or in a group inside it. "shown" is the hexagon of the group, or of its only block.
    private void LookIn(RuleGroup group, RuleHexagon? shown, Point at)
    {
        List<RuleHexagon> blocks = shown == null ? new List<RuleHexagon>() : ReferenceEquals(shown.Rule, group) ? shown.Blocks() : new List<RuleHexagon> { shown };
        foreach (RuleHexagon block in blocks)
        {
            Rect area = PlaceOf(block);
            if (ReferenceEquals(block, held) || !area.Contains(at))
            {
                continue;
            }

            if (block.Rule is RuleGroup inside)
            {
                // Its two ends belong to the group around it: something can be put before or after it.
                if (at.X > area.X + 8 && at.X < area.Right - 8)
                {
                    LookIn(inside, block, at);
                    return;
                }
            }
            else if (held!.Rule is RuleGroup { Blocks.Count: 0 } && !VoterRuleEditing.Holds(rule, held.Rule))
            {
                target = group;
                takenIn = block;
                block.IsMarked = true;
                return;
            }
        }

        target = group;
        targetIndex = IndexAt(blocks, at);
        place = SlotOf(group);
        if (place != null)
        {
            place.IsMarked = true;
            targetIndex = group.Blocks.Count > 0 && targetIndex == 0 ? 0 : group.Blocks.Count;
        }
        else
        {
            ShowLanding(blocks);
        }
    }

    // How many blocks are before the point, in reading order.
    private int IndexAt(List<RuleHexagon> blocks, Point at)
    {
        int index = 0;
        foreach (RuleHexagon block in blocks)
        {
            Rect area = PlaceOf(block);
            bool isRowAbove = area.Bottom < at.Y;
            bool isOnRow = area.Top <= at.Y && !isRowAbove;
            index += isRowAbove || (isOnRow && area.Center.X < at.X) ? 1 : 0;
        }

        return index;
    }

    // The empty place of a group, when it has one.
    private RuleSlot? SlotOf(RuleGroup group)
    {
        foreach (Visual one in stack.GetVisualDescendants())
        {
            if (one is RuleSlot slot && ReferenceEquals(slot.Into, group))
            {
                return slot;
            }
        }

        return null;
    }

    private void ShowLanding(List<RuleHexagon> blocks)
    {
        if (blocks.Count == 0)
        {
            return;
        }

        Rect beside = PlaceOf(blocks[Math.Min(targetIndex, blocks.Count - 1)]);
        landing!.IsVisible = true;
        landing.Height = beside.Height;
        Canvas.SetLeft(landing, targetIndex < blocks.Count ? beside.X - 4 : beside.Right);
        Canvas.SetTop(landing, beside.Y);
    }

    private Rect PlaceOf(Control control)
    {
        return new Rect(control.TranslatePoint(default, this) ?? default, control.Bounds.Size);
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
