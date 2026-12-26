// EditingSessionTools.cs (subset 3.3 Interface)
//
// WHAT: another part of the EditingSession class ("partial class"): which
// tool gets the mouse. UseTool gives the map view the chosen tool for the
// left button and, while a pen is in use, the eraser for the right button
// (step 13).
//
// WHY A SEPARATE FILE: EditingSession.cs keeps the tools' creation and the
// reactions to map changes; with step 13's Island tool it grew past the
// ~300 lines of the rules (CLAUDE.md), so the tool switch moved here.

namespace Worldbuilder.Presentation.Interface;

/// <summary>The tool switch of an editing session (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>Puts a tool in the map view's hands.</summary>
    /// <param name="choice">The tool.</param>
    public void UseTool(ToolChoice choice)
    {
        CurrentTool = choice;
        // The selected river or city is only shown (and deletable) with the
        // River and City tools: leaving them unselects it.
        if (choice != ToolChoice.River && choice != ToolChoice.City)
        {
            Features.Select(null);
        }

        // Leaving Edit shape drops its provinces (no node upkeep in other tools).
        if (choice != ToolChoice.Shape)
        {
            ShapeEditor.Edit(new string[0]);
        }

        // While a pen is in use, a right-drag erases borders (owner's wish,
        // step 13) without leaving the pen; other tools keep the right button
        // for moving the view.
        bool pen = choice == ToolChoice.Draw || choice == ToolChoice.DrawStraight;
        view.RightButtonTool = pen ? RightButtonEraser : null;

        if (pen)
        {
            Pen.StraightSegments = choice == ToolChoice.DrawStraight;
            view.Tool = Pen;
        }
        else if (choice == ToolChoice.Select)
        {
            view.Tool = Selection;
        }
        else if (choice == ToolChoice.Erase)
        {
            view.Tool = Eraser;
        }
        else if (choice == ToolChoice.Paint)
        {
            view.Tool = Painter;
        }
        else if (choice == ToolChoice.Transform)
        {
            view.Tool = Transformer;
        }
        else if (choice == ToolChoice.River)
        {
            view.Tool = Rivers;
        }
        else if (choice == ToolChoice.City)
        {
            view.Tool = Cities;
        }
        else if (choice == ToolChoice.Split)
        {
            // The one selected province, if any, is the one to split.
            view.Tool = Splitter;
            Splitter.Start(Selection.Selected.Count == 1 ? Selection.Selected[0] : null);
        }
        else if (choice == ToolChoice.Island)
        {
            view.Tool = Islands;
        }
        else if (choice == ToolChoice.Background)
        {
            view.Tool = BackgroundMover;
        }
        else if (choice == ToolChoice.Cartography)
        {
            // One cannot draw on a layer one does not see.
            ShowCartography(true);
            view.Tool = Cartographer;
        }
        else if (choice == ToolChoice.Shape)
        {
            StartShapeEditing();
        }
        else
        {
            view.Tool = null;
        }
    }
}
