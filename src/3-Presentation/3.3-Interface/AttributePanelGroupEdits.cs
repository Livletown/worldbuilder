// AttributePanelGroupEdits.cs (subset 3.3 Interface)
//
// WHAT: another part of the attribute panel ("partial class"): renaming
// and removing a group right from the side panel (0.17.1). Under a level's
// list, when the selected provinces are all in one group of that level,
// two buttons act on that group:
//   - "Rename": shows a box with the group's name; Enter renames it;
//   - "Remove group": removes the group from the family. Its provinces and
//     the smaller groups inside it go to the larger group it was in, or to
//     none (the same rule as the attribute window, AttributeBook.WithChangedAttribute).
// Both are one undoable command (ChangeAttributeCommand, subset 1.5).
//
// WHY: the project owner made a group by mistake and looked for a way to
// remove or rename it next to the list where he saw it. The attribute
// window could already do both, but nobody would look for it there.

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
        return ChangeAndRefresh(draft);
    }

    /// <summary>
    /// Removes a group from its family, as one undoable command. Its
    /// provinces and the smaller groups inside it go to the larger group it
    /// was in (or to none). Example: removing the area "Léon" puts its
    /// provinces directly in the region "Brittany".
    /// </summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group's ID.</param>
    /// <returns>What happened, or null when no map is open or the family or group is gone.</returns>
    public CommandResult? RemoveGroup(string familyId, string groupId)
    {
        AttributeDraft? draft = DraftOfFamily(familyId);
        if (draft == null || draft.Groups.RemoveAll(candidate => candidate.Id == groupId) == 0)
        {
            return null;
        }

        return ChangeAndRefresh(draft);
    }

    // Runs the change, then rebuilds the panel once the current click or
    // key press is over: the button or box being used must not be removed
    // while it is still handling it (as in AttributePanelGroups.cs).
    private CommandResult? ChangeAndRefresh(AttributeDraft draft)
    {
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

        Dispatcher.UIThread.Post(Refresh);
        return result;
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
        renameBox.Box.HorizontalAlignment = HorizontalAlignment.Stretch;

        Button rename = new Button { Content = "Rename" };
        rename.Click += (sender, e) =>
        {
            renameBox.Box.IsVisible = true;
            renameBox.Box.Focus();
        };
        Button remove = new Button { Content = "Remove group" };
        remove.Click += (sender, e) => RemoveGroup(family.Id, group.Id);

        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        buttons.Children.Add(rename);
        buttons.Children.Add(remove);
        StackPanel all = new StackPanel { Spacing = 2 };
        all.Children.Add(buttons);
        all.Children.Add(renameBox.Box);
        return all;
    }
}
