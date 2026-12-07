// EditingSessionFlags.cs (subset 3.3 Interface)
//
// WHAT: another part of the EditingSession class ("partial class"): the
// flag pictures of the open map (format 1.20, spec 2.6). The session keeps
// them (FlagPictures, subset 3.1) and answers "which flag does this state
// fly at the date shown?" for the map, the legend, the side panel and the
// States window, all in the same way.
//
// WHY HERE: the pictures belong to one open map, like its editor; a new map
// gets a new session and so a new, empty set of pictures. The main window
// fills it when a map is opened and reads it when the map is saved.

using System;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The flags part of the session (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>The flag pictures known in this session, by file name.</summary>
    public FlagPictures Flags { get; } = new FlagPictures();

    /// <summary>
    /// The flag picture a state uses at the date shown (the start when the
    /// map has no dates), or null when it has none or its picture is unknown.
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>The picture, or null.</returns>
    public IImage? FlagOfState(string stateId)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(Editor));
        return Flags.Find(Editor.Characters.FlagAt(stateId, at)?.FileName);
    }

    /// <summary>
    /// Keeps a picture chosen by the user as a flag, under the name made from
    /// its content (StateFlag.NameFor), ready for a SetStateFlagCommand.
    /// </summary>
    /// <param name="bytes">The picture file's bytes.</param>
    /// <param name="ending">Its ending with the dot, such as ".svg" (any letter case).</param>
    /// <returns>The flag file name, or null when it is not an SVG, PNG or JPEG picture this app can show.</returns>
    public string? ImportFlag(byte[] bytes, string ending)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(ending);
        if (!StateFlag.IsFlagFileName("flag" + ending))
        {
            return null;
        }

        string name = StateFlag.NameFor(bytes, ending);
        return Flags.TryAdd(name, bytes) ? name : null;
    }

    // The map draws each state's flag beside its name (NameLabelFlags.cs).
    private void ConnectFlags()
    {
        view.Painter.Names.FlagOfState = FlagOfState;
    }
}
