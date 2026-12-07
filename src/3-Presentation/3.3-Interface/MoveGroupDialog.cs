// MoveGroupDialog.cs (subset 3.3 Interface)
//
// WHAT: the window "Move group" (format 1.11, the project owner's request
// "move one subgroup to another group family, including through dates",
// his choice "Both"), opened by "Move..." under a level's list in the side
// panel. Two ways, both from a chosen date (or from the start):
//   - "Under another larger group": the group lies in another larger group
//     of its family from the date on (MoveGroupUnderCommand);
//   - "Into another family": the group and its smaller groups move into
//     another family, on a chosen level, perhaps inside a larger group
//     there (MoveGroupToFamilyCommand).
// Below, the group's dated moves are listed, each with a button to take it
// away (CancelGroupMoveCommand). OK (or a take-away button) closes and
// gives the command back; the side panel runs it (one undo step).
//
// WHY BUILT IN CODE (no .axaml file): a few lists and buttons, like SpanDialog.cs.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// Asks where a group moves, and from when (see the file header).
/// Example: <c>ITimeCommand? command = await MoveGroupDialog.AskAsync(window, history, "at-geo", "gr-leon", "dt-1204");</c>.
/// </summary>
public sealed partial class MoveGroupDialog : Window
{
    private readonly TimedAttributes history;
    private readonly AttributeDefinition family;
    private readonly ProvinceGroup group;
    private readonly List<ProvinceGroup> largerHere;
    private readonly List<AttributeDefinition> otherFamilies = new List<AttributeDefinition>();
    private readonly List<HistoryDate?> dates = new List<HistoryDate?>();
    private readonly RadioButton underRadio = new RadioButton { Content = "Under another larger group of this family", GroupName = "how" };
    private readonly RadioButton familyRadio = new RadioButton { Content = "Into another family, with its smaller groups", GroupName = "how" };
    private readonly ComboBox largerBox = new ComboBox { MinWidth = 260 };
    private readonly ComboBox familyBox = new ComboBox { MinWidth = 260 };
    private readonly ComboBox levelBox = new ComboBox { MinWidth = 260 };
    private readonly ComboBox targetParentBox = new ComboBox { MinWidth = 260 };
    private readonly ComboBox dateBox = new ComboBox { MinWidth = 260 };
    private readonly TextBlock noteText = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };
    private readonly CheckBox removeOldCheck = new CheckBox { Content = "Yes, remove the old groups from this family" };
    private List<ProvinceGroup> targetParents = new List<ProvinceGroup>();
    private ITimeCommand? chosen;

    // Internal (not private) so tests can make the window without showing it.
    internal MoveGroupDialog(TimedAttributes history, AttributeDefinition family, ProvinceGroup group, string? shownDateId)
    {
        this.history = history;
        this.family = family;
        this.group = group;
        Title = "Move group";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        largerHere = GroupsOfLevel(family, family.LevelIndex(group.LevelId) + 1);
        FillLists(shownDateId);

        // The larger group it lies in at the date shown comes preselected,
        // so pressing Move at once changes nothing by mistake.
        string? parentNow = history.StateAt(shownDateId).Find(family.Id)?.FindGroup(group.Id)?.ParentId;
        largerBox.SelectedIndex = largerHere.FindIndex(larger => larger.Id == parentNow) + 1;
        ShowRemoveOld();
        Content = MakeContent();
    }

    /// <summary>Shows the window and waits for the user.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="history">The attributes with their history.</param>
    /// <param name="familyId">The group's family.</param>
    /// <param name="groupId">The group.</param>
    /// <param name="shownDateId">The date shown (offered first), or null.</param>
    /// <returns>The command to run, or null when cancelled (or the group is gone).</returns>
    public static async Task<ITimeCommand?> AskAsync(Window owner, TimedAttributes history, string familyId, string groupId, string? shownDateId)
    {
        AttributeDefinition? family = history.Starting.Find(familyId);
        ProvinceGroup? group = family?.FindGroup(groupId);
        if (family == null || group == null)
        {
            return null;
        }

        MoveGroupDialog dialog = new MoveGroupDialog(history, family, group, shownDateId);
        await ToolWindows.AskAsync(dialog, owner);
        return dialog.chosen;
    }

    /// <summary>What OK would give back now (for tests).</summary>
    /// <returns>The command, or null when the choice is not complete.</returns>
    internal ITimeCommand? ChoiceNow()
    {
        string? dateId = dateBox.SelectedIndex > 0 ? dates[dateBox.SelectedIndex]!.Id : null;
        if (underRadio.IsChecked == true)
        {
            string? parentId = largerBox.SelectedIndex > 0 ? largerHere[largerBox.SelectedIndex - 1].Id : null;
            return new MoveGroupUnderCommand(family.Id, group.Id, parentId, dateId);
        }

        // From the start, the old groups are removed: only once ticked.
        bool removesOld = dateId == null;
        if (familyBox.SelectedIndex < 0 || levelBox.SelectedIndex < 0 || (removesOld && removeOldCheck.IsChecked != true))
        {
            return null;
        }

        AttributeDefinition target = otherFamilies[familyBox.SelectedIndex];
        string? targetParentId = targetParentBox.SelectedIndex > 0 ? targetParents[targetParentBox.SelectedIndex - 1].Id : null;
        return new MoveGroupToFamilyCommand(family.Id, group.Id, target.Id, target.Levels[levelBox.SelectedIndex].Id, targetParentId, dateId);
    }

    /// <summary>The boxes, for tests: how (true = under another larger group), larger group, family, level, date.</summary>
    /// <param name="under">True for "under another larger group", false for "into another family".</param>
    /// <param name="larger">The index in the larger-group list (0 = none).</param>
    /// <param name="otherFamily">The index in the family list.</param>
    /// <param name="level">The index in the level list.</param>
    /// <param name="date">The index in the date list (0 = from the start).</param>
    /// <param name="removeOld">The "remove the old groups" tick (needed into another family from the start).</param>
    internal void Choose(bool under, int larger, int otherFamily, int level, int date, bool removeOld = false)
    {
        removeOldCheck.IsChecked = removeOld;
        underRadio.IsChecked = under;
        familyRadio.IsChecked = !under;
        largerBox.SelectedIndex = larger;
        if (!under)
        {
            familyBox.SelectedIndex = otherFamily;
            levelBox.SelectedIndex = level;
        }

        dateBox.SelectedIndex = date;
    }

    private void FillLists(string? shownDateId)
    {
        List<string> largerNames = new List<string> { "(no larger group)" };
        foreach (ProvinceGroup larger in largerHere)
        {
            largerNames.Add(NameOrNone(larger.Name));
        }

        largerBox.ItemsSource = largerNames;
        largerBox.SelectedIndex = 0;
        List<string> familyNames = new List<string>();
        foreach (AttributeDefinition attribute in history.Starting.Attributes)
        {
            if (attribute.Kind == AttributeKind.Groups && attribute.Id != family.Id)
            {
                otherFamilies.Add(attribute);
                familyNames.Add(NameOrNone(attribute.Name));
            }
        }

        familyBox.ItemsSource = familyNames;
        familyBox.SelectionChanged += (sender, e) => FillLevels();
        levelBox.SelectionChanged += (sender, e) => FillTargetParents();
        List<string> dateNames = new List<string> { "the start (at every date)" };
        dates.Add(null);
        foreach (HistoryDate date in history.Timeline.Dates)
        {
            dates.Add(date);
            dateNames.Add(date.Label);
        }

        dateBox.ItemsSource = dateNames;
        dateBox.SelectedIndex = System.Math.Max(0, dates.FindIndex(date => date != null && date.Id == shownDateId));
        dateBox.SelectionChanged += (sender, e) => ShowRemoveOld();
        familyRadio.IsCheckedChanged += (sender, e) => ShowRemoveOld();
        underRadio.IsChecked = largerHere.Count > 0 || otherFamilies.Count == 0;
        familyRadio.IsChecked = underRadio.IsChecked != true;
        underRadio.IsEnabled = largerHere.Count > 0;
        familyRadio.IsEnabled = otherFamilies.Count > 0;
        if (otherFamilies.Count > 0)
        {
            familyBox.SelectedIndex = 0;
        }
    }

    // The levels of the family chosen; the same position as the group's own level when there is one.
    private void FillLevels()
    {
        List<string> names = new List<string>();
        AttributeDefinition? target = familyBox.SelectedIndex >= 0 ? otherFamilies[familyBox.SelectedIndex] : null;
        if (target != null)
        {
            foreach (GroupLevel level in target.Levels)
            {
                names.Add(NameOrNone(level.Name));
            }
        }

        levelBox.ItemsSource = names;
        levelBox.SelectedIndex = names.Count == 0 ? -1 : System.Math.Min(family.LevelIndex(group.LevelId), names.Count - 1);
    }

    // The larger groups of the level chosen (the level just above it).
    private void FillTargetParents()
    {
        AttributeDefinition? target = familyBox.SelectedIndex >= 0 ? otherFamilies[familyBox.SelectedIndex] : null;
        targetParents = target == null || levelBox.SelectedIndex < 0 ? new List<ProvinceGroup>() : GroupsOfLevel(target, levelBox.SelectedIndex + 1);
        List<string> names = new List<string> { "(no larger group)" };
        foreach (ProvinceGroup larger in targetParents)
        {
            names.Add(NameOrNone(larger.Name));
        }

        targetParentBox.ItemsSource = names;
        targetParentBox.SelectedIndex = 0;
    }

    // The groups of one level of a family, sorted by name; empty when there is no such level.
    private static List<ProvinceGroup> GroupsOfLevel(AttributeDefinition owner, int levelIndex)
    {
        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        if (levelIndex < 0 || levelIndex >= owner.Levels.Count)
        {
            return groups;
        }

        string levelId = owner.Levels[levelIndex].Id;
        foreach (ProvinceGroup candidate in owner.Groups)
        {
            if (candidate.LevelId == levelId)
            {
                groups.Add(candidate);
            }
        }

        groups.Sort((first, second) => string.Compare(first.Name, second.Name, System.StringComparison.CurrentCultureIgnoreCase));
        return groups;
    }

    private Control MakeContent()
    {
        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        content.Children.Add(new TextBlock { Text = "Move " + NameOrNone(group.Name) + " (" + family.Name + ")", FontWeight = FontWeight.Bold });
        content.Children.Add(underRadio);
        content.Children.Add(Indented(largerBox));
        content.Children.Add(familyRadio);
        content.Children.Add(Indented(Labelled("Family:", familyBox)));
        content.Children.Add(Indented(Labelled("Level:", levelBox)));
        content.Children.Add(Indented(Labelled("Inside:", targetParentBox)));
        content.Children.Add(Labelled("From:", dateBox));
        noteText.Text = "Before that date nothing changes. Into another family from the start, the old groups are removed; "
            + "from a date, they stay and keep the provinces before it. A group with no level left in the other family "
            + "gives its provinces to the nearest copied larger group.";
        content.Children.Add(noteText);
        content.Children.Add(removeOldCheck);
        content.Children.Add(MovesList());
        content.Children.Add(Buttons());
        return content;
    }
}
