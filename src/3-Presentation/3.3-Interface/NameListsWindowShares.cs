// NameListsWindowShares.cs (subset 3.3 Interface)
//
// WHAT: another part of the NameListsWindow class ("partial class"): the two
// boxes that say how many children, in %, are named after a parent and how
// many after a grandparent.
//
// WHY ONE BOX MOVES THE OTHER: a child gets one name, so the two shares
// together cannot pass 100 %. When a box is raised too far, the other one is
// lowered at once, where the user sees it. A box changes at every key typed,
// so a slip ("100" for "10") would lower the other box for good; that is why
// the share the USER last gave each box is remembered, and the other box goes
// back up to it as soon as there is room again.

using System;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The shares of the Name lists window (see the file header).</summary>
public sealed partial class NameListsWindow
{
    private readonly NumericUpDown parentShareBox = MakeShareBox();
    private readonly NumericUpDown grandparentShareBox = MakeShareBox();

    private decimal wantedParentShare;  // the share the user last gave the parents' box
    private decimal wantedGrandparentShare;  // the same for the grandparents' box
    private bool fittingShares;  // true while the other box is moved: that change is not the user's

    private static NumericUpDown MakeShareBox()
    {
        return new NumericUpDown { Minimum = 0, Maximum = 100, Increment = 5, FormatString = "0", Width = 130 };
    }

    // "Children named after a parent (%)" and "after a grandparent (%)".
    private Control MakeSharesRow()
    {
        wantedParentShare = working.ParentSharePercent;
        wantedGrandparentShare = working.GrandparentSharePercent;
        parentShareBox.Value = wantedParentShare;
        grandparentShareBox.Value = wantedGrandparentShare;
        parentShareBox.ValueChanged += (sender, e) =>
        {
            // An emptied box (no value) is not finished yet: nothing changes.
            if (!fittingShares && parentShareBox.Value is decimal share)
            {
                wantedParentShare = share;
                FitOther(grandparentShareBox, wantedGrandparentShare, 100 - share);
            }
        };
        grandparentShareBox.ValueChanged += (sender, e) =>
        {
            if (!fittingShares && grandparentShareBox.Value is decimal share)
            {
                wantedGrandparentShare = share;
                FitOther(parentShareBox, wantedParentShare, 100 - share);
            }
        };

        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(new TextBlock { Text = "Named after a parent (%):", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(parentShareBox);
        row.Children.Add(new TextBlock { Text = "after a grandparent (%):", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(grandparentShareBox);
        row.Children.Add(new InfoButton("How often Generate gives a child the first name of a parent, or of a grandparent, of the same sex. The other children get a name from a list."));
        return row;
    }

    // Gives the other box the share the user wanted there, or the room left when that is less.
    private void FitOther(NumericUpDown other, decimal wanted, decimal room)
    {
        fittingShares = true;
        other.Value = Math.Min(wanted, room);
        fittingShares = false;
    }

    // The library with the shares in the boxes (an emptied box counts as the last share the user gave it).
    private NameLibrary ReadShares(NameLibrary library)
    {
        int parent = (int)Math.Round(parentShareBox.Value ?? wantedParentShare);
        int grandparent = (int)Math.Round(grandparentShareBox.Value ?? wantedGrandparentShare);
        return library.WithNameShares(parent, grandparent);
    }
}
