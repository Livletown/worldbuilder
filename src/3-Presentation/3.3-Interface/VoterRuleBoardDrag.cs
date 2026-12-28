// VoterRuleBoardDrag.cs (subset 3.3 Interface)
//
// WHAT: another part of the VoterRuleBoard class ("partial class"): dragging a
// block. A picture of it follows the mouse, and what is lit up shows what will
// happen when it is let go:
//   - an empty place turns white: it goes there;
//   - a white line between two blocks: it goes between them;
//   - a whole question has a white edge: the dragged "and", "or" or "not" takes it in.
// Let go elsewhere, a block of the rule is removed, and a piece goes back. Escape
// gives the drag up. The place is found in VoterRuleBoardPlaces.cs.
//
// WHY NOT the drag and drop of the system: it is meant for files between
// windows, shows its own small arrow instead of the block, and differs between
// Windows and macOS. Here the board simply follows the mouse until its button is
// released ("capture").

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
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
    private IPointer? mouse;       // the mouse that holds it
    private TopLevel? keysOf;      // the window whose Escape key is listened to during a drag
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
            Save(VoterRuleEditing.TakeIn(rule, wrapped, ((RuleGroup)dropped).Kind), null);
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
        mouse = e.Pointer;
        mouse.Capture(this);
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
        keysOf = TopLevel.GetTopLevel(this);
        keysOf?.AddHandler(KeyDownEvent, OnKeyDuringDrag, RoutingStrategies.Tunnel);
        if (isInRule)
        {
            held.Opacity = 0.35;  // where it was
        }
    }

    // Escape: the block goes back where it was.
    private void OnKeyDuringDrag(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            IPointer? holding = mouse;
            EndDrag();
            holding?.Capture(null);
        }
    }

    private void EndDrag()
    {
        keysOf?.RemoveHandler(KeyDownEvent, OnKeyDuringDrag);
        keysOf = null;
        mouse = null;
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
}
