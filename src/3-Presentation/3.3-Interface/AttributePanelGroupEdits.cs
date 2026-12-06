// AttributePanelGroupEdits.cs (subset 3.3 Interface)
//
// WHAT: another part of the attribute panel ("partial class"): renaming
// and removing a group right from the side panel (0.17.1). Under a level's
// list, when the selected provinces are all in one group of that level,
// two buttons act on that group:
//   - "Rename": shows a box with the group's name; Enter renames it;
//   - "Remove group": removes the group from the family. Its provinces go
//     to the larger group it was in, or to none (the same rule as the
//     attribute window, AttributeBook.WithChangedAttribute). The smaller
//     groups inside it are left in no group of its level, since a group's
//     parent must be on the level just above (and so leave the larger
//     groups too): the status line names them, Ctrl+Z brings all back.
//   - "Move..." (format 1.10): the window MoveGroupDialog.cs, to move the
//     group under another larger group or into another family, from a date;
//   - a star (0.18.0): makes the group a favourite or not
//     (FavouriteGroupCommand), so it heads every list of its level.
// Each is one undoable command (subset 1.5).
//
// WHY: the project owner made a group by mistake and looked for a way to
// remove or rename it next to the list where he saw it. The attribute
// window could already do both, but nobody would look for it there.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Renaming and removing groups from the side panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    /// <summary>Renames a group of a family, as one undoable command.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group's ID.</param>
    /// <param name="name">The new name (spaces at the ends are taken off).</param>
    /// <returns>What happened, or null when no map is open or the family or group is gone.</returns>
    public CommandResult? RenameGroup(string familyId, string groupId, string name)
    {
        AttributeDraft? draft = DraftOfFamily(familyId);
        GroupDraft? group = draft?.Groups.Find(candidate => candidate.Id == groupId);
        if (draft == null || group == null)
        {
            return null;
        }

        group.Name = name.Trim();
        return ChangeAndRefresh(draft, "Renamed the group to " + group.Name + " (Ctrl+Z to undo).");
    }

    /// <summary>
    /// Removes a group from its family, as one undoable command. Its
    /// provinces go to the larger group it was in (or to none); the smaller
    /// groups inside it are left without a larger group (see the file
    /// header). Example: removing the area "Léon" puts its provinces
    /// directly in the region "Brittany".
    /// </summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group's ID.</param>
    /// <returns>What happened, or null when no map is open or the family or group is gone.</returns>
    public CommandResult? RemoveGroup(string familyId, string groupId)
    {
        AttributeDraft? draft = DraftOfFamily(familyId);
        AttributeDefinition? family = session?.Editor.Attributes.Find(familyId);
        if (draft == null || family == null || draft.Groups.RemoveAll(candidate => candidate.Id == groupId) == 0)
        {
            return null;
        }

        List<string> inside = new List<string>();
        foreach (ProvinceGroup group in family.Groups)
        {
            if (group.ParentId == groupId)
            {
                inside.Add(group.Name);
            }
        }

        string what = "Removed the group " + family.FindGroup(groupId)!.Name;
        string done = inside.Count == 0
            ? what + " (Ctrl+Z to undo)."
            : what + "; " + string.Join(", ", inside) + " are now in no larger group (Ctrl+Z to undo).";
        return ChangeAndRefresh(draft, done);
    }

    // Runs the change, then rebuilds the panel once the current click or
    // key press is over: the button or box being used must not be removed
    // while it is still handling it (as in AttributePanelGroups.cs). A
    // family the attribute window would refuse (an empty name, from an
    // older or hand-edited file) is not changed: the status line says why.
    private CommandResult? ChangeAndRefresh(AttributeDraft draft, string doneMessage)
    {
        string? problem = draft.FindProblem();
        if (problem != null)
        {
            StatusMessage?.Invoke(this, "Not done: " + problem + " (Attributes > Edit...)");
            return null;
        }

        CommandResult? result;
        applying = true;
        try
        {
            result = ChangeAttribute(draft);
        }
        finally
        {
            applying = false;
        }

        if (result != null && result.WasDone)
        {
            StatusMessage?.Invoke(this, doneMessage);
        }

        Dispatcher.UIThread.Post(Refresh);
        return result;
    }

    /// <summary>
    /// Runs a group move or the cancelling of one (format 1.10, MoveGroupDialog.cs),
    /// as one undoable command, and says what happened in the status line.
    /// </summary>
    /// <param name="command">The command from the window.</param>
    /// <returns>What happened, or null when no map is open.</returns>
    public CommandResult? RunGroupMove(ITimeCommand command)
    {
        if (session == null)
        {
            return null;
        }

        // The editor's change notice refreshes the panel (OnMapOrSelectionChanged).
        CommandResult result = session.Editor.Execute(command);
        string replaced = command is MoveGroupToFamilyCommand toFamily && toFamily.OverwrittenCount > 0
            ? " " + toFamily.OverwrittenCount + " provinces had another group in that family; it was replaced from that date."
            : "";
        StatusMessage?.Invoke(this, result.WasDone
            ? command.Name + ": done (Ctrl+Z to undo)." + replaced
            : command.Name + ": " + result.RefusalReason);
        return result;
    }

    // "Move...": the window, then the command it gives back.
    private async void OnMoveGroupClick(string familyId, string groupId)
    {
        if (session == null || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        ITimeCommand? command = await MoveGroupDialog.AskAsync(owner, session.Editor.Timed, familyId, groupId, session.Editor.ShownDateId);
        if (command != null)
        {
            RunGroupMove(command);
        }
    }

    // An editable copy of a family, or null when it is not there.
    private AttributeDraft? DraftOfFamily(string familyId)
    {
        AttributeDefinition? family = session?.Editor.Attributes.Find(familyId);
        return family == null || family.Kind != AttributeKind.Groups ? null : AttributeDraft.From(family);
    }

    // "Rename" and "Remove group" for the group shown in a level's list
    // (see the file header). The rename box stays hidden until "Rename".
    private Control MakeGroupEditRow(AttributeDefinition family, ProvinceGroup group)
    {
        TypedValueBox renameBox = MakeTypedBox(group.Name, "New name, then Enter", typed =>
        {
            if (typed.Trim().Length == 0)
            {
                return null;
            }

            CommandResult? result = RenameGroup(family.Id, group.Id, typed);
            return result != null && result.WasDone ? typed.Trim() : null;
        }, enterOnly: true);
        renameBox.Box.IsVisible = false;
        renameBox.Box.LostFocus += (sender, e) => renameBox.Box.IsVisible = false;
        renameBox.Box.HorizontalAlignment = HorizontalAlignment.Stretch;

        Button rename = new Button { Content = "Rename" };
        rename.Click += (sender, e) =>
        {
            renameBox.Box.IsVisible = true;
            renameBox.Box.Focus();
        };
        Button remove = new Button { Content = "Remove group" };
        remove.Click += (sender, e) => RemoveGroup(family.Id, group.Id);
        Button move = new Button { Content = "Move..." };
        ToolTip.SetTip(move, "Move it under another larger group, or into another family, from a date on");
        move.Click += (sender, e) => OnMoveGroupClick(family.Id, group.Id);
        Button star = new Button { Content = group.Favourite ? "★" : "☆" };
        ToolTip.SetTip(star, group.Favourite ? "Favourite: click to take the star away" : "Make it a favourite: it comes first in the lists");
        star.Click += (sender, e) =>
        {
            // As in ChangeAndRefresh: the button must not be removed while its click runs.
            applying = true;
            try
            {
                session?.SetGroupFavourite(family.Id, group.Id, !group.Favourite);
            }
            finally
            {
                applying = false;
            }

            Dispatcher.UIThread.Post(Refresh);
        };

        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        buttons.Children.Add(star);
        buttons.Children.Add(rename);
        buttons.Children.Add(remove);
        buttons.Children.Add(move);
        StackPanel all = new StackPanel { Spacing = 2 };
        all.Children.Add(buttons);
        all.Children.Add(renameBox.Box);
        return all;
    }
}
