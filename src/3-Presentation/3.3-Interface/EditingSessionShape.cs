// EditingSessionShape.cs (subset 3.3 Interface)
//
// WHAT: the part of EditingSession ("partial class") that starts the Edit
// shape tool (step 10e) and the "Fit selected" button.
//
// WHY: when the Edit shape tool is picked, the provinces selected with the
// Select tool are the ones edited, as Inkscape's node tool edits the
// selected objects. A separate file keeps EditingSession.cs under the
// 300-line limit.

using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Edit shape tool's start and the Fit button (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>The Edit shape tool (step 10e).</summary>
    public ShapeTool ShapeEditor { get; }

    /// <summary>
    /// Fits each selected province to its neighbours, where it is (closes
    /// thin gaps and overlaps), as one undo step.
    /// </summary>
    public void FitSelected()
    {
        if (Selection.Selected.Count == 0)
        {
            StatusMessage?.Invoke(this, "Select a province first (Select tool), then press Fit selected.");
            return;
        }

        Selection.FitSelected();
    }

    // Puts the Edit shape tool in the view's hands, editing the selected
    // provinces (none: the user clicks one).
    private void StartShapeEditing()
    {
        view.Tool = ShapeEditor;
        ShapeEditor.Edit(Selection.Selected, Selection.SelectedLoneLines, Selection.SelectedRivers);
        int edited = ShapeEditor.EditedProvinces.Count + ShapeEditor.EditedLoneLines.Count + ShapeEditor.EditedRivers.Count;
        StatusMessage?.Invoke(this, edited == 0
            ? "Edit shape: click a province, a river or a lone line to show its nodes."
            : "Edit shape: drag nodes or segments; double-click a segment to add a node; Delete removes selected nodes.");
    }
}
