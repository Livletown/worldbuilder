// MainWindowRelations.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the state
// chosen on the RELATIONS map mode (format 1.19, spec 2.5: "select a
// state, its partners are coloured by relation kind"). The list of map
// modes holds one plain "States: relations" per States attribute; the
// window remembers which state is chosen and puts it in the key it gives
// to the colouring, the legend, the status line and exports
// ("relations:st-runios", FunctionMapModes.RelationsKeyOf). A state is
// chosen in two ways:
//   - while the relations mode is shown, selecting a province on the map
//     (Select tool) chooses its state: the nearest state above it that
//     has a relation at the date shown, else its top state
//     (FunctionMapModes.FocusForClick);
//   - the States window's "Show its relations on the map" button
//     (EditingSession.ShowRelationsOf) switches to the mode and chooses
//     that state.
//
// WHY NOT ONE MAP MODE PER STATE: a map can have thousands of states; one
// entry that follows the selection keeps the list and its keys 1 to 0 short.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The relations map mode's chosen state in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The state whose relations are shown, or null (nobody chosen yet).
    private string? relationsFocus;

    /// <summary>The state chosen on the relations map mode, or null.</summary>
    public string? RelationsFocusStateId
    {
        get { return relationsFocus; }
    }

    /// <summary>
    /// The level key the shown map mode is drawn with: ShownLevelId, except
    /// on the relations mode, where the chosen state is added to it.
    /// Example: "relations:st-runios". A chosen state that is not in the
    /// shown States attribute (removed by an undo, or chosen under another
    /// States attribute) counts as nobody chosen: "relations".
    /// </summary>
    public string? ShownModeKey
    {
        get
        {
            if (!FunctionMapModes.IsRelationsKey(ShownLevelId))
            {
                return ShownLevelId;
            }

            AttributeDefinition? states = ShownAttributeId == null || session == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
            bool known = relationsFocus != null && states != null && states.FindState(relationsFocus) != null;
            return FunctionMapModes.RelationsKeyOf(known ? relationsFocus : null);
        }
    }

    // Called when a map is opened: a new map starts with nobody chosen.
    private void ConnectRelations(EditingSession opened)
    {
        relationsFocus = null;
        opened.Selection.SelectionChanged += (sender, e) => OnSelectionForRelations(opened);
        opened.RelationsShowRequested += (sender, request) => ShowRelationsOf(request.AttributeId, request.StateId);
    }

    /// <summary>Shows the relations map mode of a States attribute, with a state chosen.</summary>
    /// <param name="attributeId">The States attribute's ID.</param>
    /// <param name="stateId">The chosen state's ID.</param>
    public void ShowRelationsOf(string attributeId, string stateId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(stateId);
        relationsFocus = stateId;
        ShowMapMode(attributeId, FunctionMapModes.RelationsKey);  // falls back to another mode when there is no relation yet
    }

    // A selection on the relations mode chooses the state of the first selected province.
    private void OnSelectionForRelations(EditingSession shown)
    {
        if (!ReferenceEquals(shown, session) || !FunctionMapModes.IsRelationsKey(ShownLevelId) || ShownAttributeId == null
            || shown.Selection.Selected.Count == 0)
        {
            return;
        }

        AttributeBook book = shown.Editor.Attributes;
        AttributeDefinition? states = book.Find(ShownAttributeId);
        if (states == null || states.Kind != AttributeKind.States)
        {
            return;
        }

        AttributeValue? value = book.ValueOf(states.Id, shown.Selection.Selected[0]);
        string? own = value == null || !value.Fits(states) ? null : value.ChoiceId;
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(shown.Editor));
        string? chosen = FunctionMapModes.FocusForClick(states, own, shown.Editor.Characters, at);
        if (chosen == null || chosen == relationsFocus)
        {
            return;
        }

        relationsFocus = chosen;
        ApplyMapMode();
        string name = states.FindState(chosen)?.Name ?? "";
        MessageText.Text = "Relations of " + (name.Length > 0 ? name : "(no name)") + " are shown.";
    }
}
