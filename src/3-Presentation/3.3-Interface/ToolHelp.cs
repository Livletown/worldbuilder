// ToolHelp.cs (subset 3.3 Interface)
//
// WHAT: the words of every tool, in one table: its name, its icon, a hint
// of one short sentence (the status bar when the tool is picked, and the
// hover text in the toolbox) and the full explanation (the "i" beside its
// name in the tool bar). Its key is in the table of Shortcuts.cs.
//
// WHY ONE TABLE: the toolbox, the Tools menu, the bar and the shortcuts
// use the same words, and adding a tool means adding one line.
//
// THE RULE FOR NAMES (the project owner, 26 December 2026): short, and
// clear to someone who never used the app; everything longer goes behind the "i".

using System.Collections.Generic;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The words of one tool (see the file header).</summary>
/// <param name="Tool">The tool.</param>
/// <param name="Name">Its name, one to three words.</param>
/// <param name="Icon">Its icon's name in subset 3.7.</param>
/// <param name="Hint">What to do with it, in one short sentence.</param>
/// <param name="Help">Everything it can do.</param>
public sealed record ToolWords(ToolChoice Tool, string Name, string Icon, string Hint, string Help);

/// <summary>Names and help texts of the tools (see the file header).</summary>
public static class ToolHelp
{
    /// <summary>Every tool, in the toolbox's order.</summary>
    public static readonly IReadOnlyList<ToolWords> Tools = new List<ToolWords>
    {
        new ToolWords(ToolChoice.Select, "Select", "Select",
            "Click a province to select it; drag it to move it.",
            "Click: select a province, city, river or line. Shift+click: add it to the selection.\n"
            + "Drag round provinces: select them all. Drag a selected province: move the selection.\n"
            + "Right-click: select its whole group or state.\n"
            + "Ctrl+click: next map mode; with the right button, the previous one (Cmd on a Mac)."),
        new ToolWords(ToolChoice.Shape, "Reshape", "Reshape",
            "Click a province, then drag the points of its border.",
            "Click a province, a river or a lone line to see its points (nodes).\n"
            + "Drag a node or a segment to move it; drag a box to select several nodes.\n"
            + "Double-click a segment, or Ctrl+Alt+click it: add a node. Ctrl+Alt+click a node: remove it.\n"
            + "The dashed orange line is the sketch a styled border is made from."),
        new ToolWords(ToolChoice.Transform, "Transform", "Transform",
            "Drag the handles to resize or turn the selection.",
            "Corner square: resize (Shift: stretch freely). Side square: stretch one way.\n"
            + "Round handle: turn (Shift: steps of 15 degrees)."),
        new ToolWords(ToolChoice.Draw, "Draw freehand", "Draw",
            "Hold the mouse button and draw a border.",
            "Hold the left button and draw. A closed shape becomes a province; a line across a province cuts it.\n"
            + "A dot or a ring shows where the line joins the map.\n"
            + "Dragging with the right button erases borders."),
        new ToolWords(ToolChoice.DrawStraight, "Draw by clicks", "DrawByClicks",
            "Click point after point; click the last one again to finish.",
            "Click to place points. To finish, click the last point again or press Enter; to close the shape, click the first one. Esc drops it.\n"
            + "The line style turns the straight line into a border."),
        new ToolWords(ToolChoice.Erase, "Erase", "Erase",
            "Click a border, or drag over several.",
            "One by one or Brush: click or drag over borders. Rectangle or Lasso: everything inside is erased.\n"
            + "Orange lines belong to no province yet."),
        new ToolWords(ToolChoice.Split, "Split", "Split",
            "Click a province, choose how to cut it, then Apply.",
            "Click a province: a preview shows the cut. Click inside it to place the centre of one part; Shift+click a centre: remove it.\n"
            + "Shuffle gives another result with the same settings."),
        new ToolWords(ToolChoice.Island, "Island", "Island",
            "Drag from the island's centre outwards, then Apply.",
            "Press where the centre goes and drag: the length gives the size, the direction gives the stretch.\n"
            + "Shift+drag places one more island. Shuffle gives another shape."),
        new ToolWords(ToolChoice.Paint, "Paint", "Paint",
            "Choose a value, then sweep over provinces.",
            "Paints the map mode shown: each province touched gets the value chosen above.\n"
            + "Shift+click a province to pick up its value."),
        new ToolWords(ToolChoice.River, "River", "River",
            "Draw a river, or click one to select it.",
            "Hold the left button and draw. Click a river to select it; drag its square handle to move it."),
        new ToolWords(ToolChoice.City, "City", "City",
            "Click to add a city, or click one to select it.",
            "Click an empty place to add a city. Click a city to select it, drag it to move it."),
        new ToolWords(ToolChoice.Cartography, "Cartography", "Cartography",
            "Draw mountains, trees, ships... as on an old map.",
            "Draws on a layer of its own: the provinces and their values never change.\n"
            + "The settings are on the right. \"Decorate all\" fills the whole land or sea at once.\n"
            + "To see the map without the drawings: View > Cartography."),
        new ToolWords(ToolChoice.Background, "Background image", "Image",
            "Choose a picture to trace over; drag it to place it.",
            "The picture is drawn under the map and saved with it.\n"
            + "Drag it to move it. Corner square: resize (Shift: stretch freely). Side square: stretch one way. Round handle: turn (Shift: steps of 15 degrees)."),
        new ToolWords(ToolChoice.Pan, "Move view", "MoveView",
            "Drag to move the view.",
            "With every tool: the wheel zooms, and dragging with the middle button, or with Space held, moves the view.\n"
            + "The right button does it too, except with the Draw tools, where it erases."),
    };

    /// <summary>The words of a tool.</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>Its words (those of Move view for an unknown tool).</returns>
    public static ToolWords Find(ToolChoice tool)
    {
        foreach (ToolWords words in Tools)
        {
            if (words.Tool == tool)
            {
                return words;
            }
        }

        return Tools[Tools.Count - 1];
    }

    /// <summary>The tool's name, for example "Select".</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>Its name.</returns>
    public static string NameOf(ToolChoice tool)
    {
        return Find(tool).Name;
    }

    /// <summary>The full explanation, shown by the "i" in the tool bar.</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>The help text.</returns>
    public static string Describe(ToolChoice tool)
    {
        return Find(tool).Help;
    }
}
