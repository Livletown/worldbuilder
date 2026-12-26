// EditingSessionGroups.cs (subset 3.3 Interface)
//
// WHAT: the part of EditingSession ("partial class") that helps finding
// groups among thousands (0.18.0), shared by the side panel and the Paint
// row:
//   - SetGroupFavourite: stars a group or not (FavouriteGroupCommand, one
//     undo step);
//   - ShowGroupOnMap: selects a group's provinces and zooms to them;
//   - ChooseGroupAsync: opens the "Find a group" window
//     (GroupChooserWindow.cs) with the province counts, the stars and
//     "Show on map" connected.
//
// WHY HERE: both the side panel and the Paint row need the same three
// things; the session owns the editor, the selection and the view.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Finding groups: stars, "Show on map", the chooser window (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>Stars a group (or takes its star away), as one undo step.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group's ID.</param>
    /// <param name="favourite">True to star it.</param>
    /// <returns>What happened.</returns>
    public CommandResult SetGroupFavourite(string familyId, string groupId, bool favourite)
    {
        FavouriteGroupCommand command = new FavouriteGroupCommand(familyId, groupId, favourite);
        CommandResult result = Editor.Execute(command);
        StatusMessage?.Invoke(this, result.WasDone ? command.Name + " (Ctrl+Z to undo)." : "Not done: " + result.RefusalReason);
        return result;
    }

    /// <summary>Stars a category value or takes its star away (format 1.11), as one undo step.</summary>
    /// <param name="attributeId">The category attribute's ID.</param>
    /// <param name="choiceId">The value's ID.</param>
    /// <param name="favourite">True to star it.</param>
    /// <returns>What happened.</returns>
    public CommandResult SetChoiceFavourite(string attributeId, string choiceId, bool favourite)
    {
        FavouriteChoiceCommand command = new FavouriteChoiceCommand(attributeId, choiceId, favourite);
        CommandResult result = Editor.Execute(command);
        StatusMessage?.Invoke(this, result.WasDone ? command.Name + " (Ctrl+Z to undo)." : "Not done: " + result.RefusalReason);
        return result;
    }

    /// <summary>
    /// Selects every province of a group (directly or through smaller
    /// groups) and zooms so they fill the view.
    /// </summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group's ID.</param>
    /// <returns>How many provinces were selected (0: nothing changed).</returns>
    public int ShowGroupOnMap(string familyId, string groupId)
    {
        List<string> provinces = new List<string>();
        List<Position> corners = new List<Position>();
        foreach (string member in Editor.Attributes.ProvincesInGroup(familyId, groupId))
        {
            if (!Editor.Map.HasProvince(member))
            {
                continue;  // a city: it is in the group, but only provinces are selected here
            }

            provinces.Add(member);
            foreach (IReadOnlyList<Position> outline in Editor.Map.OutlinesOf(member))
            {
                BoundingBox box = BoundingBox.Around(outline);
                corners.Add(new Position(box.MinX, box.MinY));
                corners.Add(new Position(box.MaxX, box.MaxY));
            }
        }

        if (provinces.Count == 0)
        {
            StatusMessage?.Invoke(this, "This group holds no province yet.");
            return 0;
        }

        Selection.SelectOnly(provinces);
        view.FitArea(BoundingBox.Around(corners));
        StatusMessage?.Invoke(this, CountWords.Of(provinces.Count, "province") + " of the group selected.");
        return provinces.Count;
    }

    /// <summary>Opens the "Find a group" window for one level of a family and waits for a choice.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="level">The level.</param>
    /// <returns>The choice, or null after Cancel (or when the family is gone).</returns>
    public async Task<GroupChoice?> ChooseGroupAsync(Window owner, string familyId, GroupLevel level)
    {
        AttributeDefinition? family = Editor.Attributes.Find(familyId);
        if (family == null)
        {
            return null;
        }

        // Counted once, when the window opens (a star does not move provinces).
        Dictionary<string, int> counts = GroupListing.CountMembers(family, Editor.Attributes.ValuesOf(familyId), level.Id, Editor.Map.HasProvince);
        return await GroupChooserWindow.AskAsync(
            owner,
            () => Editor.Attributes.Find(familyId),
            level,
            groupId => counts.TryGetValue(groupId, out int count) ? count : 0,
            (groupId, favourite) => SetGroupFavourite(familyId, groupId, favourite),
            groupId => ShowGroupOnMap(familyId, groupId),
            ShowHidden,
            new MapFolders(this));
    }

    /// <summary>
    /// True when hidden attributes and groups (format 1.11) are listed anyway
    /// (View > Show hidden attributes and groups). Not saved: a map always
    /// opens with them hidden.
    /// </summary>
    public bool ShowHidden { get; set; }
}
