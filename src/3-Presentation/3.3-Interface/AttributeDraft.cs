// AttributeDraft.cs
//
// WHAT: what the user is typing in the attribute window (AttributeDialog.cs)
// before pressing OK: a name, a kind, and the kind's settings (choices with
// colours, a number scale, yes/no colours), all as typed text. It checks
// the text and builds the finished attribute. For a group family (step 7
// part B), its levels and groups (FamilyDraft.cs). For States (format
// 1.12), its kinds of link (AttributeDraftStates.cs).
//
// WHY APART FROM THE WINDOW: the checks ("the high end must be above the
// low end", "#zz0000 is not a colour") are the part most likely to have
// mistakes; kept here, they can be tested without opening any window.
//
// New choices get a colour from a fixed list of 12 well-separated colours
// (taken in turn), so a fresh category already looks like a map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>An attribute being created or changed, as typed (see the file header).</summary>
public sealed partial class AttributeDraft
{
    // Twelve well-separated colours for new choices (soft enough that
    // borders stay visible on top of them).
    private static readonly string[] ChoicePalette =
    {
        "#3a7bd5", "#d5533a", "#4caf50", "#f2b134", "#8e5bc4", "#2bb3b1",
        "#e57aa8", "#8d6e4c", "#9ccc65", "#5c6bc0", "#ff8a50", "#78909c",
    };

    /// <summary>The attribute's ID: the existing one when editing, a new one when creating.</summary>
    public string Id { get; private set; } = StableIds.NewAttributeId();

    /// <summary>True when changing an existing attribute (its kind cannot change then).</summary>
    public bool IsEditing { get; private set; }

    /// <summary>The name as typed.</summary>
    public string Name { get; set; } = "";

    /// <summary>The kind chosen (fixed when editing).</summary>
    public AttributeKind Kind { get; set; } = AttributeKind.Category;

    /// <summary>For a category: the choices, in order.</summary>
    public List<ChoiceDraft> Choices { get; } = new List<ChoiceDraft>();

    /// <summary>For a number: the low end as typed.</summary>
    public string LowText { get; set; } = "0";

    /// <summary>For a number: the high end as typed.</summary>
    public string HighText { get; set; } = "100";

    /// <summary>For a number: the colour of low values as typed.</summary>
    public string LowColourText { get; set; } = "#ffffff";

    /// <summary>For a number: the colour of high values as typed.</summary>
    public string HighColourText { get; set; } = "#1b5e20";

    /// <summary>For yes/no: the colour of "yes" as typed.</summary>
    public string YesColourText { get; set; } = AttributeDefinition.UsualYesColour.ToHex();

    /// <summary>For yes/no: the colour of "no" as typed.</summary>
    public string NoColourText { get; set; } = AttributeDefinition.UsualNoColour.ToHex();

    /// <summary>Its tags as typed, separated by commas (format 1.11).</summary>
    public string TagsText { get; set; } = "";

    /// <summary>True when the attribute is hidden from the map mode list and the side panel (format 1.11).</summary>
    public bool Hidden { get; set; }

    /// <summary>For a group family: true when a group may lie in several larger groups (format 1.11).</summary>
    public bool GroupsMayOverlap { get; set; }

    /// <summary>For a group family: the levels, smallest first.</summary>
    public List<LevelDraft> Levels { get; } = new List<LevelDraft>();

    /// <summary>For a group family: the groups.</summary>
    public List<GroupDraft> Groups { get; } = new List<GroupDraft>();

    /// <summary>For a group family: the folders of its groups (format 1.30), changed with the draft and saved with it.</summary>
    public DraftFolders Folders { get; set; } = new DraftFolders(FolderBook.Empty);

    /// <summary>A colour of the fixed palette for new choices and groups, taken in turn.</summary>
    /// <param name="index">Any number of 0 or more (the palette repeats).</param>
    /// <returns>The colour, for example "#3a7bd5".</returns>
    public static string PaletteColour(int index)
    {
        return ChoicePalette[Math.Abs(index % ChoicePalette.Length)];
    }

    /// <summary>The draft of an existing attribute, to change it.</summary>
    /// <param name="attribute">The attribute (not one from a newer app).</param>
    /// <returns>The draft, filled with the attribute's settings.</returns>
    public static AttributeDraft From(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        AttributeDraft draft = new AttributeDraft
        {
            Id = attribute.Id, IsEditing = true, Name = attribute.Name, Kind = attribute.Kind,
            TagsText = TagList.ToText(attribute.Tags), Hidden = attribute.Hidden, GroupsMayOverlap = attribute.GroupsMayOverlap,
        };
        foreach (CategoryChoice choice in attribute.Choices)
        {
            draft.Choices.Add(new ChoiceDraft { Id = choice.Id, Name = choice.Name, ColourText = choice.Colour.ToHex(), NameList = choice.NameList });
        }

        if (attribute.Scale != null)
        {
            draft.LowText = AttributeColours.FormatNumber(attribute.Scale.Low);
            draft.HighText = AttributeColours.FormatNumber(attribute.Scale.High);
            draft.LowColourText = attribute.Scale.LowColour.ToHex();
            draft.HighColourText = attribute.Scale.HighColour.ToHex();
        }

        draft.YesColourText = attribute.YesColour.ToHex();
        draft.NoColourText = attribute.NoColour.ToHex();
        foreach (GroupLevel level in attribute.Levels)
        {
            draft.Levels.Add(new LevelDraft { Id = level.Id, Name = level.Name });
        }

        foreach (LinkKind kind in attribute.LinkKinds)
        {
            draft.LinkKinds.Add(new LinkKindDraft { Id = kind.Id, Name = kind.Name, Colouring = kind.Colouring, NamedWithUpper = kind.NamedWithUpper });
        }

        foreach (ProvinceGroup group in attribute.Groups)
        {
            GroupDraft groupDraft = new GroupDraft
            {
                Id = group.Id, Name = group.Name, ColourText = group.Colour.ToHex(), LevelId = group.LevelId,
                Favourite = group.Favourite, TagsText = TagList.ToText(group.Tags), Hidden = group.Hidden,
            };
            groupDraft.OtherParentIds.AddRange(group.OtherParentIds);
            draft.Groups.Add(groupDraft);
        }

        return draft;
    }

    /// <summary>Adds an empty choice with the next colour of the palette.</summary>
    /// <returns>The new choice.</returns>
    public ChoiceDraft AddChoice()
    {
        ChoiceDraft choice = new ChoiceDraft { ColourText = PaletteColour(Choices.Count) };
        Choices.Add(choice);
        return choice;
    }

    /// <summary>Adds an empty level at one end of a group family.</summary>
    /// <param name="larger">True: on top (the largest level); false: at the bottom (the smallest).</param>
    /// <returns>The new level.</returns>
    public LevelDraft AddLevel(bool larger)
    {
        LevelDraft level = new LevelDraft();
        Levels.Insert(larger ? Levels.Count : 0, level);
        return level;
    }

    /// <summary>
    /// Inserts an empty level just below another one (between it and the
    /// next smaller level, 0.17.1). When the family is saved, each larger
    /// group with smaller groups inside gets one group on the new level
    /// (FamilyDraft.cs), so no province leaves any group.
    /// </summary>
    /// <param name="above">The level the new one goes just below.</param>
    /// <returns>The new level.</returns>
    /// <exception cref="ArgumentException">The level is not in <see cref="Levels"/>.</exception>
    public LevelDraft InsertLevelBelow(LevelDraft above)
    {
        ArgumentNullException.ThrowIfNull(above);
        int index = Levels.IndexOf(above);
        if (index < 0)
        {
            throw new ArgumentException("The level is not one of this family's.", nameof(above));
        }

        LevelDraft level = new LevelDraft();
        Levels.Insert(index, level);
        return level;
    }

    /// <summary>Removes a level and every group on it.</summary>
    /// <param name="level">The level.</param>
    public void RemoveLevel(LevelDraft level)
    {
        Levels.Remove(level);
        Groups.RemoveAll(group => group.LevelId == level.Id);
    }

    /// <summary>Adds an empty group on a level, with the next colour of the palette.</summary>
    /// <param name="levelId">The level's ID.</param>
    /// <returns>The new group.</returns>
    public GroupDraft AddGroup(string levelId)
    {
        GroupDraft group = new GroupDraft { LevelId = levelId, ColourText = PaletteColour(Groups.Count) };
        Groups.Add(group);
        return group;
    }

    /// <summary>Checks what was typed.</summary>
    /// <returns>Null when everything is fine; otherwise the first problem, in plain words.</returns>
    public string? FindProblem()
    {
        if (Name.Trim().Length == 0)
        {
            return "Give the attribute a name.";
        }

        if (Kind == AttributeKind.Category)
        {
            for (int i = 0; i < Choices.Count; i++)
            {
                if (!MapColour.TryParse(Choices[i].ColourText.Trim(), out _))
                {
                    return "Choice " + (i + 1) + ": '" + Choices[i].ColourText + "' is not a colour like #3a7bd5.";
                }
            }
        }
        else if (Kind == AttributeKind.Number)
        {
            if (!AttributeColours.TryReadNumber(LowText, out double low) || !AttributeColours.TryReadNumber(HighText, out double high))
            {
                return "The low and high ends must be numbers, such as 0 and 100000.";
            }

            if (!NumberScale.IsValid(low, high))
            {
                return "The high end must be above the low end.";
            }

            return ColourProblem(LowColourText, "low colour") ?? ColourProblem(HighColourText, "high colour");
        }
        else if (Kind == AttributeKind.YesNo)
        {
            return ColourProblem(YesColourText, "yes colour") ?? ColourProblem(NoColourText, "no colour");
        }
        else if (Kind == AttributeKind.Groups)
        {
            return FamilyProblem();
        }
        else if (Kind == AttributeKind.States)
        {
            return StatesProblem();  // AttributeDraftStates.cs
        }

        return null;
    }

    /// <summary>Builds the finished attribute (call only when <see cref="FindProblem"/> gives null).</summary>
    /// <param name="previous">The attribute being changed, to keep its extra fields; null when creating.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="InvalidOperationException">When the draft has a problem.</exception>
    public AttributeDefinition Build(AttributeDefinition? previous)
    {
        string? problem = FindProblem();
        if (problem != null)
        {
            throw new InvalidOperationException(problem);
        }

        // Tags and "hidden" go on whatever kind was built (format 1.11).
        return BuildKind(previous).WithLabels(TagList.FromText(TagsText), Hidden);
    }

    // The attribute of the draft's kind, without its tags.
    private AttributeDefinition BuildKind(AttributeDefinition? previous)
    {
        string name = Name.Trim();
        ExtraFields? extras = previous?.Extras;
        switch (Kind)
        {
            case AttributeKind.Category:
                return AttributeDefinition.MakeCategory(Id, name, BuildChoices(previous), extras);
            case AttributeKind.Number:
                AttributeColours.TryReadNumber(LowText, out double low);
                AttributeColours.TryReadNumber(HighText, out double high);
                NumberScale scale = new NumberScale(low, high, Colour(LowColourText), Colour(HighColourText));
                return AttributeDefinition.MakeNumber(Id, name, scale, extras);
            case AttributeKind.YesNo:
                return AttributeDefinition.MakeYesNo(Id, name, Colour(YesColourText), Colour(NoColourText), extras);
            case AttributeKind.Groups:
                return FamilyBuilding.Build(Id, name, Levels, Groups, previous, Colour, GroupsMayOverlap);
            case AttributeKind.States:
                return BuildStates(name, previous);  // AttributeDraftStates.cs
            default:
                return AttributeDefinition.MakeText(Id, name, extras);
        }
    }

    private List<CategoryChoice> BuildChoices(AttributeDefinition? previous)
    {
        List<CategoryChoice> choices = new List<CategoryChoice>();
        foreach (ChoiceDraft draft in Choices)
        {
            // An existing choice keeps its extra fields (from newer versions)
            // and its star (format 1.11: stars are given in the Paint row).
            CategoryChoice? before = previous?.FindChoice(draft.Id);
            choices.Add(new CategoryChoice(draft.Id, draft.Name.Trim(), Colour(draft.ColourText), before?.Extras, before != null && before.Favourite, draft.NameList));
        }

        return choices;
    }

    private string? FamilyProblem()
    {
        if (Levels.Count == 0)
        {
            return "Add at least one level (for example Region).";
        }

        for (int i = 0; i < Levels.Count; i++)
        {
            if (Levels[i].Name.Trim().Length == 0)
            {
                return "Give level " + (i + 1) + " a name (for example Area or Region).";
            }
        }

        foreach (GroupDraft group in Groups)
        {
            if (!MapColour.TryParse(group.ColourText.Trim(), out _))
            {
                return "The group '" + group.Name + "': '" + group.ColourText + "' is not a colour like #3a7bd5.";
            }
        }

        return null;
    }

    private static string? ColourProblem(string text, string what)
    {
        return MapColour.TryParse(text.Trim(), out _) ? null : "The " + what + " '" + text + "' is not a colour like #3a7bd5.";
    }

    private static MapColour Colour(string text)
    {
        MapColour.TryParse(text.Trim(), out MapColour colour);
        return colour;
    }
}
