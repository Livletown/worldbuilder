// AttributePanelGroups.cs (subset 3.3 Interface)
//
// WHAT: the part of the attribute panel ("partial class") for group
// families (step 7 part B). For the selected provinces (and, since step 10c,
// cities: they are placed in groups exactly like provinces), one row per level,
// largest first:
//   - a list: "(none)" and the groups of that level; picking one places
//     the selected provinces in it (PlaceInGroupCommand, one undo step).
//     Since 0.18.0, with many groups, the list holds only the favourites,
//     the recently used groups and the current one (GroupListing.ShortList);
//     "Find..." beside it opens every group in a searchable window
//     (GroupChooserWindow.cs);
//   - a box "New <level>...": typing a name and pressing Enter creates the
//     group and places the selected provinces in it, in the same undo step
//     (only Enter: leaving the box creates nothing);
//   - when they are all in one group of that level: "Rename" and "Remove
//     group" for that group (AttributePanelGroupEdits.cs, 0.17.1).
// When a whole group moves (an area put in another region: rule 3 of
// PlaceInGroupCommand.cs), the status line names it, since provinces that
// were not selected move too.
// A row whose provinces are in different groups shows "(mixed)".
//
// WHY THE PANEL IS REBUILT AFTERWARDS: placing provinces in an area can
// change the region they are in, so every level's row must be refreshed.
// It is rebuilt just after the click is handled (Dispatcher.Post), not
// during it, so the list is not removed while it is still being used.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Group family part of the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    /// <summary>Places the selected provinces in a group of one level (or in none), as one undoable command.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="levelId">The level.</param>
    /// <param name="groupId">The group, or null to take them out of that level.</param>
    /// <returns>What happened, or null when nothing is selected.</returns>
    public CommandResult? PlaceSelectionInGroup(string familyId, string levelId, string? groupId)
    {
        List<string> owners = SelectedOwners();
        if (session == null || owners.Count == 0)
        {
            return null;
        }

        return Place(new PlaceInGroupCommand(familyId, owners, levelId, groupId, null, session.Editor.Features));
    }

    /// <summary>Creates a group and places the selected provinces in it, as one undoable command.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="levelId">The level of the new group.</param>
    /// <param name="name">The new group's name.</param>
    /// <returns>What happened, or null when nothing is selected or the family is gone.</returns>
    public CommandResult? PlaceSelectionInNewGroup(string familyId, string levelId, string name)
    {
        List<string> owners = SelectedOwners();
        return owners.Count == 0 ? null : PlaceInNewGroup(familyId, owners, levelId, name);
    }

    private CommandResult? PlaceInNewGroup(string familyId, List<string> provinceIds, string levelId, string name)
    {
        AttributeDefinition? family = session?.Editor.Attributes.Find(familyId);
        if (family == null)
        {
            return null;
        }

        MapColour.TryParse(AttributeDraft.PaletteColour(family.Groups.Count), out MapColour colour);
        string groupId = StableIds.NewGroupId();
        ProvinceGroup group = new ProvinceGroup(groupId, name.Trim(), colour, levelId, null);
        return Place(new PlaceInGroupCommand(familyId, provinceIds, levelId, groupId, group, session!.Editor.Features));
    }

    // Runs the command, then rebuilds the panel once the current click is over (file header).
    private CommandResult? Place(PlaceInGroupCommand command)
    {
        CommandResult? result;
        applying = true;
        try
        {
            result = Run(command);
        }
        finally
        {
            applying = false;
        }

        if (result != null && result.WasDone && command.MovedGroups.Count > 0)
        {
            StatusMessage?.Invoke(this, command.Name + ": done, and moved the whole of "
                + string.Join(", ", command.MovedGroups) + " with all its provinces (Ctrl+Z to undo).");
        }

        Dispatcher.UIThread.Post(Refresh);
        return result;
    }

    // The family's name, then one row per level, largest first.
    private Control MakeFamilyRows(AttributeDefinition family, List<string> selected)
    {
        StackPanel rows = new StackPanel { Spacing = 4 };
        rows.Children.Add(new TextBlock { Text = family.Name.Length > 0 ? family.Name : "(no name)", FontWeight = FontWeight.SemiBold });
        for (int i = family.Levels.Count - 1; i >= 0; i--)
        {
            rows.Children.Add(MakeLevelRow(family, family.Levels[i], selected));
        }

        return rows;
    }

    private Control MakeLevelRow(AttributeDefinition family, GroupLevel level, List<string> selected)
    {
        // The group of this level shared by all selected provinces, or "mixed".
        AttributeBook book = session!.Editor.Attributes;
        string? shared = GroupIdAt(family, book.ValueOf(family.Id, selected[0]), level.Id);
        bool mixed = false;
        foreach (string provinceId in selected)
        {
            if (GroupIdAt(family, book.ValueOf(family.Id, provinceId), level.Id) != shared)
            {
                mixed = true;
            }
        }

        List<string> names = new List<string> { "(none)" };
        List<string?> ids = new List<string?> { null };
        foreach (GroupRow row in GroupListing.ShortList(family, level.Id, mixed ? null : shared))
        {
            names.Add(GroupListing.ShortLabel(row));
            ids.Add(row.Id);
        }

        ComboBox box = new ComboBox { ItemsSource = names, MinWidth = 150, PlaceholderText = "(mixed)" };

        // Set before the handler is attached, so filling the list runs no command.
        box.SelectedIndex = mixed ? -1 : ids.IndexOf(shared);
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                Place(new PlaceInGroupCommand(family.Id, selected, level.Id, ids[box.SelectedIndex], null, session?.Editor.Features));
            }
        };

        Button find = new Button { Content = "Find..." };
        ToolTip.SetTip(find, "Search among all the groups of this level (favourites first, sort, show on map)");
        find.Click += async (sender, e) =>
        {
            // The provinces selected NOW: "Show on map" in the window
            // selects other provinces, which must not be the ones placed.
            List<string> owners = SelectedOwners();
            Window? owner = TopLevel.GetTopLevel(this) as Window;
            GroupChoice? choice = owner == null || session == null ? null : await session.ChooseGroupAsync(owner, family.Id, level);
            if (choice != null && owners.Count > 0)
            {
                Place(new PlaceInGroupCommand(family.Id, owners, level.Id, choice.GroupId, null, session?.Editor.Features));
            }
        };
        DockPanel listRow = new DockPanel();
        DockPanel.SetDock(find, Dock.Right);
        listRow.Children.Add(find);
        listRow.Children.Add(box);

        string levelName = level.Name.Length > 0 ? level.Name : "group";
        TypedValueBox newGroup = MakeTypedBox("", "New " + levelName.ToLowerInvariant() + ": type a name, Enter", typed =>
        {
            if (typed.Trim().Length > 0)
            {
                PlaceInNewGroup(family.Id, selected, level.Id, typed);
            }

            return "";
        }, enterOnly: true);

        StackPanel editors = new StackPanel { Spacing = 2 };
        editors.Children.Add(listRow);
        editors.Children.Add(newGroup.Box);
        newGroup.Box.HorizontalAlignment = HorizontalAlignment.Stretch;
        ProvinceGroup? shownGroup = mixed || shared == null ? null : family.FindGroup(shared);
        if (shownGroup != null)
        {
            editors.Children.Add(MakeGroupEditRow(family, shownGroup));
        }

        return Labelled(levelName, editors);
    }

    private static string? GroupIdAt(AttributeDefinition family, AttributeValue? value, string levelId)
    {
        return value == null || !value.Fits(family) ? null : family.GroupAtLevel(value.ChoiceId!, levelId)?.Id;
    }
}
