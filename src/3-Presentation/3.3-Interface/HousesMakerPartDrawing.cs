// HousesMakerPartDrawing.cs (subset 3.3 Interface)
//
// WHAT: another part of the HousesMakerPart class ("partial class"): what is drawn with the mouse
// on the picture (HouseTimeline.cs) goes into the rows of the form, and the row
// that changed is shown. So the form and the picture always say the same (the
// project owner's choice: both ways, side by side).
//
// CTRL+Z takes back what was drawn, step by step, as long as nothing was typed in the
// rows since; then a message says so. The map has no part in it: nothing is on the map before "Keep".

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Threading;
using Worldbuilder.Model.HouseTrees;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Drawing the houses with the mouse (see the file header).</summary>
internal sealed partial class HousesMakerPart
{
    private readonly Stack<(HouseTreePlan Before, HouseTreePlan After)> drawings = new Stack<(HouseTreePlan Before, HouseTreePlan After)>();

    private void OnDrawn(HouseEdit edit)
    {
        if (TypedYear.TryRead(untilBox, out _))
        {
            Apply(edit);  // else the picture is an old one, and the window says that the last year must be a number
        }
    }

    private void Apply(HouseEdit edit)
    {
        HouseTreePlan before = PlanNow();
        HouseTreePlan after = edit.Change(before);
        if (HouseTreeEdits.AreSame(before, after))
        {
            return;
        }

        ShowDrawn(after);
        drawings.Push((before, PlanNow()));
        ShowRowOf(edit, before);
    }

    /// <summary>Takes back the last thing drawn.</summary>
    /// <param name="say">Shows a message in the window.</param>
    /// <returns>False when nothing was drawn: Ctrl+Z then undoes the last change of the map.</returns>
    internal bool UndoDrawing(Action<string> say)
    {
        if (timeline.IsDragging)
        {
            return true;  // not while something is held with the mouse
        }

        if (drawings.Count == 0)
        {
            return false;
        }

        (HouseTreePlan before, HouseTreePlan after) = drawings.Pop();
        if (!HouseTreeEdits.AreSame(after, PlanNow()))
        {
            // Not the map in silence: the user meant the drawing.
            drawings.Clear();
            say("The boxes were changed since the last drawing, so nothing was taken back. Ctrl+Z now undoes the changes of the map.");
            return true;
        }

        ShowDrawn(before);
        return true;
    }

    // The rows, and at once the picture; the people come after the usual pause.
    private void ShowDrawn(HouseTreePlan plan)
    {
        ShowRows(plan);
        if (asked != null && TypedYear.TryRead(untilBox, out _))
        {
            ShowProblems(asked with { Plan = plan });
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Shows the row of what was drawn: a new one is the last of its list.
    private void ShowRowOf(HouseEdit edit, HouseTreePlan before)
    {
        if (edit.IsWedding)
        {
            // Where the lists differ is the wedding drawn or moved; for a removal there may be none.
            List<WeddingRow> rows = WeddingRows;
            int place = Enumerable.Range(0, rows.Count).FirstOrDefault(i => i >= before.Weddings.Count || before.Weddings[i] != rows[i].Wedding, -1);
            ShowRow("Weddings", place < 0 ? null : rows[place]);
        }
        else
        {
            ShowRow("Houses", HouseRows.FirstOrDefault(row => row.Key == edit.HouseKey));
        }
    }

    /// <summary>A click on a wedding in the picture: shows its row.</summary>
    /// <param name="wedding">The wedding.</param>
    internal void ShowWeddingRow(WeddingPlan wedding)
    {
        ShowRow("Weddings", WeddingRows.FirstOrDefault(row => row.Wedding == wedding));
    }

    private void ShowRow(string part, Control? row)
    {
        SectionTabs.SelectAround(houseRows, part);

        if (row != null)
        {
            Dispatcher.UIThread.Post(row.BringIntoView, DispatcherPriority.Background);  // once the new rows have their places
        }
    }
}
