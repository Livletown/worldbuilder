// NewValueDraft.cs (subset 3.3 Interface)
//
// WHAT: what the user types in the small "New value" window of the Paint
// row (NewValueDialog.cs): a name, a colour, and for a group the larger
// group it lies in; plus "favourite". It checks the typing and builds the
// command that adds the value (subset 1.5) and the value to paint with.
// Three kinds of map mode can get a new value this way:
//   - a category attribute: a new choice (AddChoiceCommand);
//   - one level of a group family: a new group on that level, inside a
//     group of the level just above or in none (AddGroupCommand);
//   - a States attribute: a new state, under no state (AddStateCommand;
//     links to other states are made in the States window).
// Yes/no has its two values already; numbers and text are typed in the row.
//
// WHY APART FROM THE WINDOW: the checks and the defaults are the part that
// can go wrong; here they can be tested without opening a window (as
// AttributeDraft.cs and DateDraft.cs).
//
// DEFAULTS (my choices, the project owner can change them):
//   - the colour is the next one of the attribute window's palette;
//   - a new group goes in the same larger group as the group being painted
//     with, since one usually makes several areas of one region in a row;
//   - "favourite" is ticked when the Paint list shows only favourites
//     (more than 10 values), otherwise the new value would vanish from the
//     list as soon as another value is picked.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// A value being created from the Paint row (see the file header).
/// Example: <c>NewValueDraft? draft = NewValueDraft.For(culture, null, null, false);</c>.
/// </summary>
public sealed class NewValueDraft
{
    private readonly AttributeDefinition attribute;
    private readonly GroupLevel? level;

    private NewValueDraft(AttributeDefinition attribute, GroupLevel? level, GroupLevel? largerLevel)
    {
        this.attribute = attribute;
        this.level = level;
        LargerLevel = largerLevel;
    }

    /// <summary>The attribute that gets the new value.</summary>
    public string AttributeId
    {
        get { return attribute.Id; }
    }

    /// <summary>What is made, in a few words, for the window's title and the button: "value", "state" or the level's name in lower case ("area").</summary>
    public string What { get; private set; } = "value";

    /// <summary>The name as typed.</summary>
    public string Name { get; set; } = "";

    /// <summary>The colour as typed, "#rrggbb".</summary>
    public string ColourText { get; set; } = "";

    /// <summary>For a group: the level just above, whose groups may hold the new one; null when there is none (or not a group).</summary>
    public GroupLevel? LargerLevel { get; }

    /// <summary>For a group: the ID of the larger group it will lie in, or null for none.</summary>
    public string? LargerGroupId { get; set; }

    /// <summary>True to star the new value, so the Paint list keeps showing it.</summary>
    public bool Favourite { get; set; }

    /// <summary>
    /// The draft for the map mode shown, or null when that map mode gets no
    /// new value from the Paint row (plain provinces, numbers, text, yes/no,
    /// or an attribute made by a newer app).
    /// </summary>
    /// <param name="attribute">The attribute shown, or null.</param>
    /// <param name="groupLevelId">For a group family: the level shown; otherwise null.</param>
    /// <param name="painted">The value being painted with, or null (gives a new group its larger group).</param>
    /// <param name="favourite">True to tick "favourite" at first (see the file header).</param>
    /// <returns>The draft, with its defaults filled in, or null.</returns>
    public static NewValueDraft? For(AttributeDefinition? attribute, string? groupLevelId, AttributeValue? painted, bool favourite)
    {
        if (attribute == null)
        {
            return null;
        }

        NewValueDraft? draft = null;
        if (attribute.Kind == AttributeKind.Category)
        {
            draft = new NewValueDraft(attribute, null, null) { ColourText = AttributeDraft.PaletteColour(attribute.Choices.Count) };
        }
        else if (attribute.Kind == AttributeKind.States)
        {
            draft = new NewValueDraft(attribute, null, null) { What = "state", ColourText = AttributeDraft.PaletteColour(attribute.States.Count) };
        }
        else if (attribute.Kind == AttributeKind.Groups && groupLevelId != null && attribute.LevelIndex(groupLevelId) >= 0)
        {
            draft = ForGroup(attribute, groupLevelId, painted);
        }

        if (draft != null)
        {
            draft.Favourite = favourite;
        }

        return draft;
    }

    // A group on one level; its larger group is that of the group painted with, if it is on the same level.
    private static NewValueDraft ForGroup(AttributeDefinition family, string levelId, AttributeValue? painted)
    {
        int index = family.LevelIndex(levelId);
        GroupLevel level = family.Levels[index];
        GroupLevel? larger = index + 1 < family.Levels.Count ? family.Levels[index + 1] : null;
        int onLevel = 0;
        foreach (ProvinceGroup group in family.Groups)
        {
            if (group.LevelId == levelId)
            {
                onLevel++;
            }
        }

        NewValueDraft draft = new NewValueDraft(family, level, larger)
        {
            What = level.Name.Trim().Length > 0 ? level.Name.Trim().ToLowerInvariant() : "group",
            ColourText = AttributeDraft.PaletteColour(onLevel),
        };
        ProvinceGroup? paintedGroup = painted?.ChoiceId == null ? null : family.FindGroup(painted.ChoiceId);
        if (larger != null && paintedGroup != null && paintedGroup.LevelId == levelId)
        {
            draft.LargerGroupId = paintedGroup.ParentId;
        }

        return draft;
    }

    /// <summary>Checks the typing.</summary>
    /// <returns>Null when all is right, otherwise a sentence saying what to fix.</returns>
    public string? FindProblem()
    {
        string name = Name.Trim();
        if (name.Length == 0)
        {
            return "Type a name.";
        }

        if (!MapColour.TryParse(ColourText.Trim(), out MapColour _))
        {
            return "\"" + ColourText.Trim() + "\" is not a colour: write it as #rrggbb, for example #3a7bd5.";
        }

        if (LargerGroupId != null && (attribute.FindGroup(LargerGroupId) == null || LargerLevel == null))
        {
            return "The larger group no longer exists: choose another.";
        }

        // The same name twice in one list is almost always a slip: the
        // value already exists and should be picked instead. (Two areas
        // "North" in two different regions are fine.)
        if (NameIsTaken(name))
        {
            return "There is already a " + What + " called \"" + name + "\" here: pick it in the list instead.";
        }

        return null;
    }

    private bool NameIsTaken(string name)
    {
        if (level != null)
        {
            foreach (ProvinceGroup group in attribute.Groups)
            {
                if (group.LevelId == level.Id && group.ParentId == LargerGroupId && SameName(group.Name, name))
                {
                    return true;
                }
            }

            return false;
        }

        foreach (CategoryChoice choice in attribute.Choices)
        {
            if (SameName(choice.Name, name))
            {
                return true;
            }
        }

        foreach (PoliticalState state in attribute.States)
        {
            if (SameName(state.Name, name))
            {
                return true;
            }
        }

        return false;
    }

    private static bool SameName(string a, string b)
    {
        return string.Equals(a.Trim(), b, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Builds the command that adds the value, and the value to paint with. Call only when <see cref="FindProblem"/> gives null.</summary>
    /// <param name="value">The new value, to give the Paint tool.</param>
    /// <returns>The command (one undo step).</returns>
    /// <exception cref="InvalidOperationException">When the typing has a problem.</exception>
    public IAttributeCommand Build(out AttributeValue value)
    {
        string? problem = FindProblem();
        if (problem != null)
        {
            throw new InvalidOperationException(problem);
        }

        string name = Name.Trim();
        MapColour.TryParse(ColourText.Trim(), out MapColour colour);
        if (level != null)
        {
            ProvinceGroup group = new ProvinceGroup(StableIds.NewGroupId(), name, colour, level.Id, LargerGroupId, favourite: Favourite);
            value = AttributeValue.FromGroup(group.Id);
            return new AddGroupCommand(attribute.Id, group);
        }

        if (attribute.Kind == AttributeKind.States)
        {
            PoliticalState state = new PoliticalState(StableIds.NewStateId(), name, colour, null, null, favourite: Favourite);
            value = AttributeValue.FromState(state.Id);
            return new AddStateCommand(attribute.Id, state);
        }

        CategoryChoice choice = new CategoryChoice(StableIds.NewChoiceId(), name, colour, favourite: Favourite);
        value = AttributeValue.FromChoice(choice.Id);
        return new AddChoiceCommand(attribute.Id, choice);
    }

    /// <summary>For a group: the groups of the larger level that the new group may lie in, for the window's list.</summary>
    /// <returns>Their rows (the short list of that level: favourites and recently used first, with the default one); empty when there is no larger level.</returns>
    public List<GroupRow> LargerGroupRows()
    {
        return LargerLevel == null ? new List<GroupRow>() : GroupListing.ShortList(attribute, LargerLevel.Id, LargerGroupId);
    }
}
