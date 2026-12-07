// EditingSessionRelations.cs (subset 3.3 Interface)
//
// WHAT: another part of the EditingSession class ("partial class"): the
// state whose relations the relations map mode shows (format 1.19). The
// States window's "Show its relations on the map" button asks for it here;
// the main window listens (MainWindowRelations.cs), switches to the
// relations map mode of that States attribute and colours that state's
// partners.
//
// WHY THROUGH THE SESSION: the States window knows only the session, not
// the main window (it is opened from the side panel); the session is the
// one object both windows share.

using System;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The relations map mode's chosen state (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>
    /// Raised when a window asks to show a state's relations on the map:
    /// the States attribute's ID and the state's ID.
    /// </summary>
    public event EventHandler<(string AttributeId, string StateId)>? RelationsShowRequested;

    /// <summary>Asks the main window to show the relations of a state on the map (the relations map mode).</summary>
    /// <param name="attributeId">The States attribute's ID.</param>
    /// <param name="stateId">The state's ID.</param>
    public void ShowRelationsOf(string attributeId, string stateId)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        RelationsShowRequested?.Invoke(this, (attributeId, stateId));
    }
}
