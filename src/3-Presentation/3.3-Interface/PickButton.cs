// PickButton.cs (subset 3.3 Interface)
//
// WHAT: a button that opens a list of the map (characters, dynasties) and then
// shows the name of the one chosen; used by "Generate people".

using System;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A button that shows what was chosen with it (see the file header).</summary>
internal sealed class PickButton : UserControl
{
    private readonly string invitation;
    private readonly Button button = new Button();

    /// <summary>Creates the button, with nothing chosen.</summary>
    /// <param name="invitation">Its words while nothing is chosen, for example "Choose a person...".</param>
    /// <param name="choose">Opens the list; gives the ID and the name chosen, or null when cancelled.</param>
    public PickButton(string invitation, Func<Task<(string Id, string Words)?>> choose)
    {
        this.invitation = invitation;
        button.Content = invitation;
        Content = button;
        button.Click += async (sender, e) =>
        {
            (string Id, string Words)? chosen = await choose();
            if (chosen != null)
            {
                Pick(chosen.Value.Id, chosen.Value.Words);
            }
        };
    }

    /// <summary>Raised when something was chosen.</summary>
    public event EventHandler? Changed;

    /// <summary>The ID of what is chosen, or null. After setting it, call <see cref="Follow"/> to show its name.</summary>
    public string? PickedId { get; set; }

    /// <summary>Chooses something, as the list does.</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="words">Its name.</param>
    public void Pick(string id, string words)
    {
        PickedId = id;
        button.Content = words;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Shows the name again; what is no longer on the map is no longer chosen.</summary>
    /// <param name="nameOf">Gives the name of an ID, or null when it is gone.</param>
    public void Follow(Func<string, string?> nameOf)
    {
        string? name = PickedId == null ? null : nameOf(PickedId);
        PickedId = name == null ? null : PickedId;
        button.Content = name ?? invitation;
    }
}
