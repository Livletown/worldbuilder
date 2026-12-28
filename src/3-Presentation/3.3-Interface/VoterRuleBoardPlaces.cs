// VoterRuleBoardPlaces.cs (subset 3.3 Interface)
//
// WHAT: another part of the VoterRuleBoard class ("partial class"): where a dragged
// block would go if it were let go at a point, and what is lit up to show it.
//
// WHY IT IS APART from VoterRuleBoardDrag.cs: that file follows the mouse, this one
// answers a question about a point.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The places for a dragged block (see the file header).</summary>
internal sealed partial class VoterRuleBoard
{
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
        List<RuleHexagon> blocks = new List<RuleHexagon>();
        if (shown != null && ReferenceEquals(shown.Rule, group))
        {
            blocks = shown.Blocks();
        }
        else if (shown != null)
        {
            blocks.Add(shown);
        }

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
