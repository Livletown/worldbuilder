// HouseTimelinePointer.cs (subset 3.3 Interface)
//
// WHAT: another part of the HouseTimeline class ("partial class"): the mouse on the houses.
//   - a click on a house or a wedding shows it (its people, its row);
//   - dragging draws (HouseTimelineDrag.cs says what);
//   - Escape gives up the drag;
//   - the right button offers what cannot be dragged: remove, goes on.
//
// WHAT IS UNDER THE MOUSE is worked out from the places drawn, not asked from the controls: an
// end of a band is a few pixels wide on both sides of its line, and a control has no such margin.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Worldbuilder.Model.HouseTrees;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The mouse on the houses (see the file header).</summary>
internal sealed partial class HouseTimeline
{
    private const double EndGrip = 6;     // pixels on both sides of an end that grab it
    private const double RingGrip = 8;    // pixels around a wedding that grab it
    private const double DragStart = 4;   // pixels the mouse must move before a press becomes a drag

    private static readonly Cursor Sideways = new Cursor(StandardCursorType.SizeWestEast);
    private static readonly Cursor Hand = new Cursor(StandardCursorType.Hand);
    private static readonly Cursor Cross = new Cursor(StandardCursorType.Cross);

    private enum Grip
    {
        Nothing,
        EmptySpace,
        House,
        Founding,
        End,
        Wedding,
    }

    // What is under the mouse.
    private sealed record Under(Grip Grip, string? House, WeddingPlan? Wedding);

    private Under? pressed;    // what was pressed, or null
    private Point pressedAt;
    private bool moved;        // the press became a drag

    /// <summary>True while a mouse button is held on something.</summary>
    public bool IsDragging
    {
        get { return pressed != null; }
    }

    private void ListenToTheMouse()
    {
        canvas.PointerPressed += OnPressed;
        canvas.PointerMoved += OnMoved;
        canvas.PointerReleased += OnReleased;
        canvas.PointerCaptureLost += (sender, e) => StopDrag();
        canvas.KeyDown += (sender, e) =>
        {
            if (e.Key == Key.Escape && IsDragging)
            {
                e.Handled = true;
                StopDrag();
            }
        };
    }

    // Weddings lie over the houses, and the ends of a house over its middle.
    private Under Find(Point at)
    {
        foreach (WeddingPlan wedding in plan?.Weddings ?? new List<WeddingPlan>())
        {
            bool drawn = rows.ContainsKey(wedding.FirstHouse) && rows.ContainsKey(wedding.SecondHouse);
            if (drawn && Math.Abs(at.X - view.X(wedding.Year)) <= RingGrip
                && (Math.Abs(at.Y - RowMiddle(wedding.FirstHouse)) <= RingGrip || Math.Abs(at.Y - RowMiddle(wedding.SecondHouse)) <= RingGrip))
            {
                return new Under(Grip.Wedding, null, wedding);
            }
        }

        string? key = HouseAt(at.Y);
        if (key == null || at.X < bands[key].Left - EndGrip || at.X > bands[key].Right + EndGrip)
        {
            return new Under(IsOverRows(at.Y) ? Grip.EmptySpace : Grip.Nothing, null, null);
        }

        (double left, double right) = bands[key];
        bool mayChange = plan!.Houses.First(house => house.Key == key).DynastyId == null && right - left > 4 * EndGrip;
        if (mayChange && at.X >= right - EndGrip)
        {
            return new Under(Grip.End, key, null);
        }

        return new Under(mayChange && at.X <= left + EndGrip ? Grip.Founding : Grip.House, key, null);
    }

    // The house whose row is at a height, or null for the empty row and the axis.
    private string? HouseAt(double y)
    {
        int row = (int)Math.Floor((y - Top) / RowStep);
        foreach (KeyValuePair<string, int> one in rows)
        {
            if (one.Value == row)
            {
                return one.Key;
            }
        }

        return null;
    }

    private bool IsOverRows(double y)
    {
        return plan != null && y >= 0 && y < Top + ((rows.Count + 1) * RowStep);
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        Point at = e.GetPosition(canvas);
        Under under = Find(at);
        PointerPointProperties buttons = e.GetCurrentPoint(canvas).Properties;
        if (buttons.IsRightButtonPressed)
        {
            StopDrag();
            e.Handled = ShowMenu(under);
            return;
        }

        if (!buttons.IsLeftButtonPressed || under.Grip == Grip.Nothing)
        {
            return;
        }

        canvas.Focus();  // Escape, and Ctrl+Z after the drag
        e.Pointer.Capture(canvas);
        e.Handled = true;
        pressed = under;
        pressedAt = at;
        moved = false;
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        Point at = e.GetPosition(canvas);
        if (pressed == null)
        {
            canvas.Cursor = CursorFor(Find(at).Grip);
            return;
        }

        moved = moved || Math.Abs(at.X - pressedAt.X) > DragStart || Math.Abs(at.Y - pressedAt.Y) > DragStart;
        if (moved)
        {
            ShowDrag(DragTo(pressed, at));  // HouseTimelineDrag.cs
        }
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        Under? was = pressed;
        if (was == null || e.InitialPressMouseButton != MouseButton.Left)
        {
            return;
        }

        DrawnChange? change = moved ? DragTo(was, e.GetPosition(canvas)) : null;
        bool clicked = !moved;
        StopDrag();
        e.Pointer.Capture(null);
        e.Handled = true;
        if (change?.Edit != null)
        {
            actions.Drawn(change.Edit());
        }
        else if (clicked && was.House != null)
        {
            actions.HousePressed(was.House);
        }
        else if (clicked && was.Wedding != null)
        {
            actions.WeddingPressed(was.Wedding);
        }
    }

    // Ends a drag, done or given up, and draws what came meanwhile.
    private void StopDrag()
    {
        if (pressed == null)
        {
            return;
        }

        pressed = null;
        moved = false;
        DrawWaiting();  // takes away what the drag showed
    }

    private static Cursor? CursorFor(Grip grip)
    {
        return grip switch
        {
            Grip.Founding or Grip.End => Sideways,
            Grip.House or Grip.Wedding => Hand,
            Grip.EmptySpace => Cross,
            _ => null,
        };
    }

    // The right button. False when there is nothing to offer.
    private bool ShowMenu(Under under)
    {
        MenuFlyout menu = new MenuFlyout();
        if (under.Wedding != null)
        {
            WeddingPlan wedding = under.Wedding;
            Offer(menu, "This wedding founds a house", () => Founded(wedding));
            Offer(menu, "Remove this wedding", () => new HouseEdit(tree => HouseTreeEdits.RemoveWedding(tree, wedding), null, true));
        }
        else if (under.House != null)
        {
            string key = under.House;
            if (plan!.Houses.First(house => house.Key == key).Until != null)
            {
                Offer(menu, "It goes on after the last year", () => new HouseEdit(tree => HouseTreeEdits.SetEnd(tree, key, tree.Until), key, false));
            }

            Offer(menu, "Remove this house", () => new HouseEdit(tree => HouseTreeEdits.RemoveHouse(tree, key), null, false));
        }

        if (menu.Items.Count == 0)
        {
            return false;
        }

        menu.ShowAt(canvas, showAtPointer: true);
        return true;
    }

    private void Offer(MenuFlyout menu, string words, Func<HouseEdit> edit)
    {
        MenuItem item = new MenuItem { Header = words };
        item.Click += (sender, e) => actions.Drawn(edit());
        menu.Items.Add(item);
    }
}
