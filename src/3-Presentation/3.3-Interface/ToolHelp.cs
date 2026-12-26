// ToolHelp.cs (subset 3.3 Interface)
//
// WHAT: the name, key and one-line help of every tool, in one table. The
// window uses it for the tool controls bar (the tool's name), the Tools
// menu (name and key), the message line when a tool is picked and the "i"
// beside the name of the tool in use.
//
// WHY ONE TABLE: before step 13 these texts were spread over a long chain
// of "if" in the toolbar code; a table keeps each tool's words together,
// and adding a tool means adding one line.

using System.Collections.Generic;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Names, keys and help texts of the tools (see the file header).</summary>
public static class ToolHelp
{
    /// <summary>Every tool, in the toolbox's order: what it is called, its key, and how to use it.</summary>
    public static readonly IReadOnlyList<(ToolChoice Tool, string Name, string Key, string Help)> Tools =
        new List<(ToolChoice Tool, string Name, string Key, string Help)>
    {
        (ToolChoice.Select, "Select / move", "S",
            "Select / move: click a province (Shift: add); right click: its whole group or state; Ctrl+click (Cmd+click on a Mac): next map mode (with the right button: previous); drag round provinces to select them; drag a SELECTED province to move the selection."),
        (ToolChoice.Shape, "Edit shape", "O",
            "Edit shape: click a province, a river or a lone line; drag nodes (box-select several) or segments; double-click or Ctrl+Alt+click a segment adds a node, Insert or Add nodes halves selected segments; Delete or Ctrl+Alt+click removes nodes. Dashed orange = route."),
        (ToolChoice.Transform, "Scale and rotate", "T",
            "Scale and rotate: drag a corner square to resize the selection (Shift: free stretch), a side square to stretch it one way, the round handle to turn it (Shift: 15 degree steps). Mirror buttons flip it."),
        (ToolChoice.Draw, "Draw", "D",
            "Draw: hold the left button and draw. A dot or ring shows where the line joins the map."),
        (ToolChoice.DrawStraight, "Draw straight", "N",
            "Draw straight: click nodes; click the last node again (or Enter) to finish, the first one to close. The line style makes the border."),
        (ToolChoice.Erase, "Erase", "E",
            "Erase: click a border, or drag over several; Rectangle or Lasso erase everything inside. Orange lines belong to no province yet."),
        (ToolChoice.Split, "Split", "P",
            "Split: click a province, set the bar above, then Apply. Click inside it to pin a centre; Shift-click a pin removes it."),
        (ToolChoice.Paint, "Paint", "B",
            "Paint: sweep over provinces to give them the value chosen above (map mode shown). Shift-click picks up a value."),
        (ToolChoice.River, "River", "R",
            "River: draw a river with the left button (effects in the bar above; \"Stick to borders\" puts it exactly on borders it is drawn along); click a river to select it, drag its square handle to move it."),
        (ToolChoice.City, "City", "C",
            "City: click to add a city; click or drag a city to select or move it. Delete removes the selected one."),
        (ToolChoice.Island, "Island", "I",
            "Island: press where the island's centre goes and drag outwards (size and direction). Shift+drag places another one. Re-roll for another shape, then Apply."),
        (ToolChoice.Cartography, "Cartography", "A",
            "Cartography: draws an old-style map on its own layer. The provinces and their values never change. Shift+C shows or hides the layer."),
        (ToolChoice.Background, "Move image", "G",
            "Move image: drag the image to move it; a corner square resizes it (Shift: free stretch), a side square stretches it one way, the round handle turns it (Shift: 15 degree steps)."),
        (ToolChoice.Pan, "Move the view", "H",
            "Move the view: drag to move it. With every tool, right-drag moves the view and the wheel zooms."),
    };

    /// <summary>The tool's name, for example "Select / move".</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>Its name; "" for an unknown tool.</returns>
    public static string NameOf(ToolChoice tool)
    {
        foreach ((ToolChoice Tool, string Name, string Key, string Help) entry in Tools)
        {
            if (entry.Tool == tool)
            {
                return entry.Name;
            }
        }

        return string.Empty;
    }

    /// <summary>The tool's one-line help, shown in the message line when it is picked and by the "i" beside its name.</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>The help text; "" for an unknown tool.</returns>
    public static string Describe(ToolChoice tool)
    {
        foreach ((ToolChoice Tool, string Name, string Key, string Help) entry in Tools)
        {
            if (entry.Tool == tool)
            {
                return entry.Help;
            }
        }

        return string.Empty;
    }
}
