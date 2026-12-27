// AttributeDefinition.cs
//
// WHAT: one attribute that the user created, such as "Culture" (a
// category with choices), "Population" (a number with a colour scale),
// "Notes" (text) or "Coastal" (yes/no). It says what the attribute is,
// not which province has which value (that is in AttributeBook.cs).
//
// WHY THE USER CREATES THEM: the project owner's rule (5 December 2026): no attribute
// is built in; each one the user creates becomes its own map mode.
//
// WHY ONE CLASS FOR ALL KINDS: a list of attributes in the file and on
// screen is one list. Only the parts of the kind mean something: Choices
// for a category, Scale for a number, YesColour and NoColour for yes/no,
// Levels and Groups for a group family (AttributeDefinitionGroups.cs),
// LinkKinds and States for states (AttributeDefinitionStates.cs).
// The four "Make..." methods build each kind correctly.
//
// A definition is never changed: "With..." methods return a changed copy
// (undo keeps the old object, as for provinces and borders).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// An attribute created by the user (see the file header).
/// Example: <c>AttributeDefinition.MakeText(StableIds.NewAttributeId(), "Notes")</c>.
/// </summary>
public sealed partial class AttributeDefinition
{
    private static readonly MapColour DefaultYes = new MapColour(0x3C, 0x8D, 0x4F);
    private static readonly MapColour DefaultNo = new MapColour(0xC9, 0xCF, 0xD6);

    private AttributeDefinition(string id, string name, AttributeKind kind, IEnumerable<CategoryChoice> choices,
        NumberScale? scale, MapColour yesColour, MapColour noColour, string? rawJson, ExtraFields? extras,
        Family? family = null, StateSet? states = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(choices);
        Id = id;
        Name = name;
        Kind = kind;
        Choices = CopyChoices(choices);
        Scale = scale;
        YesColour = yesColour;
        NoColour = noColour;
        RawJson = rawJson;
        Extras = extras ?? ExtraFields.None;
        Family checkedFamily = family ?? Family.None;
        CheckFamily(checkedFamily);
        Levels = checkedFamily.Levels;
        Groups = checkedFamily.Groups;
        GroupsMayOverlap = checkedFamily.Overlapping;
        groupsById = new Dictionary<string, ProvinceGroup>(StringComparer.Ordinal);
        foreach (ProvinceGroup group in Groups)
        {
            groupsById[group.Id] = group;
        }

        StateSet checkedStates = states ?? StateSet.None;
        CheckStates(checkedStates);
        LinkKinds = checkedStates.Kinds;
        States = checkedStates.States;
        statesById = new Dictionary<string, PoliticalState>(StringComparer.Ordinal);
        statePositions = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (PoliticalState state in States)
        {
            statePositions[state.Id] = statesById.Count;
            statesById[state.Id] = state;
        }
    }

    /// <summary>The attribute's stable ID, such as "at-4n8q2w6e0r1t".</summary>
    public string Id { get; }

    /// <summary>The name shown to the user, such as "Culture".</summary>
    public string Name { get; }

    /// <summary>The kind of values it holds.</summary>
    public AttributeKind Kind { get; }

    /// <summary>For a category: its choices, in the user's order; otherwise empty.</summary>
    public IReadOnlyList<CategoryChoice> Choices { get; }

    /// <summary>For a number: its colour scale; otherwise null.</summary>
    public NumberScale? Scale { get; }

    /// <summary>For yes/no: the colour of "yes".</summary>
    public MapColour YesColour { get; }

    /// <summary>For yes/no: the colour of "no".</summary>
    public MapColour NoColour { get; }

    /// <summary>For an attribute made by a newer app: its whole raw file text; otherwise null.</summary>
    public string? RawJson { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>
    /// Its tags, for example "religion" (format 1.11, TagList.cs). Set only
    /// while a copy is made (WithLabels, CarryLabelsTo): never changed afterwards.
    /// </summary>
    public IReadOnlyList<string> Tags { get; private set; } = TagList.None;

    /// <summary>True when it is left out of the map mode list and the side panel (format 1.11).</summary>
    public bool Hidden { get; private set; }

    /// <summary>A copy with other tags, and hidden or not (format 1.11).</summary>
    /// <param name="tags">The new tags (cleaned by <see cref="TagList.Clean"/>).</param>
    /// <param name="hidden">True to hide it.</param>
    /// <returns>The copy.</returns>
    public AttributeDefinition WithLabels(IEnumerable<string> tags, bool hidden)
    {
        ArgumentNullException.ThrowIfNull(tags);
        AttributeDefinition copy = new AttributeDefinition(Id, Name, Kind, Choices, Scale, YesColour, NoColour, RawJson, Extras, SameFamily(), SameStates());
        copy.Tags = TagList.Clean(tags);
        copy.Hidden = hidden;
        return copy;
    }

    // Gives a copy this definition's tags and "hidden" (every "With..." method
    // goes through here, so no change of name or colours loses them).
    private AttributeDefinition CarryLabelsTo(AttributeDefinition copy)
    {
        copy.Tags = Tags;
        copy.Hidden = Hidden;
        return copy;
    }

    /// <summary>Makes a category attribute.</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="name">Its name.</param>
    /// <param name="choices">Its choices (IDs must differ; the list may be empty).</param>
    /// <param name="extras">Fields from newer versions, or null.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="ArgumentException">When two choices share an ID.</exception>
    public static AttributeDefinition MakeCategory(string id, string name, IEnumerable<CategoryChoice> choices, ExtraFields? extras = null)
    {
        return new AttributeDefinition(id, name, AttributeKind.Category, choices, null, DefaultYes, DefaultNo, null, extras);
    }

    /// <summary>Makes a number attribute.</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="name">Its name.</param>
    /// <param name="scale">Its colour scale.</param>
    /// <param name="extras">Fields from newer versions, or null.</param>
    /// <returns>The attribute.</returns>
    public static AttributeDefinition MakeNumber(string id, string name, NumberScale scale, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(scale);
        return new AttributeDefinition(id, name, AttributeKind.Number, new CategoryChoice[0], scale, DefaultYes, DefaultNo, null, extras);
    }

    /// <summary>Makes a text attribute.</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="name">Its name.</param>
    /// <param name="extras">Fields from newer versions, or null.</param>
    /// <returns>The attribute.</returns>
    public static AttributeDefinition MakeText(string id, string name, ExtraFields? extras = null)
    {
        return new AttributeDefinition(id, name, AttributeKind.Text, new CategoryChoice[0], null, DefaultYes, DefaultNo, null, extras);
    }

    /// <summary>Makes a yes/no attribute.</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="name">Its name.</param>
    /// <param name="yesColour">The colour of "yes".</param>
    /// <param name="noColour">The colour of "no".</param>
    /// <param name="extras">Fields from newer versions, or null.</param>
    /// <returns>The attribute.</returns>
    public static AttributeDefinition MakeYesNo(string id, string name, MapColour yesColour, MapColour noColour, ExtraFields? extras = null)
    {
        return new AttributeDefinition(id, name, AttributeKind.YesNo, new CategoryChoice[0], null, yesColour, noColour, null, extras);
    }

    /// <summary>Keeps an attribute of a kind this app does not know (made by a newer version).</summary>
    /// <param name="id">Its ID (read from the file).</param>
    /// <param name="name">Its name, if the file gave one, else empty.</param>
    /// <param name="rawJson">The whole attribute exactly as written in the file.</param>
    /// <returns>The attribute.</returns>
    public static AttributeDefinition KeepFromNewerApp(string id, string name, string rawJson)
    {
        ArgumentNullException.ThrowIfNull(rawJson);
        return new AttributeDefinition(id, name, AttributeKind.FromNewerApp, new CategoryChoice[0], null, DefaultYes, DefaultNo, rawJson, null);
    }

    /// <summary>The usual "yes" colour for a new yes/no attribute (green).</summary>
    public static MapColour UsualYesColour
    {
        get { return DefaultYes; }
    }

    /// <summary>The usual "no" colour for a new yes/no attribute (light grey).</summary>
    public static MapColour UsualNoColour
    {
        get { return DefaultNo; }
    }

    /// <summary>Finds a choice of a category by ID.</summary>
    /// <param name="choiceId">The choice's ID.</param>
    /// <returns>The choice, or null when this attribute has none with that ID.</returns>
    public CategoryChoice? FindChoice(string choiceId)
    {
        foreach (CategoryChoice choice in Choices)
        {
            if (choice.Id == choiceId)
            {
                return choice;
            }
        }

        return null;
    }

    /// <summary>A copy with another name.</summary>
    /// <param name="name">The new name.</param>
    /// <returns>The copy.</returns>
    public AttributeDefinition WithName(string name)
    {
        return CarryLabelsTo(new AttributeDefinition(Id, name, Kind, Choices, Scale, YesColour, NoColour, RawJson, Extras, SameFamily(), SameStates()));
    }

    /// <summary>A copy of a category with other choices.</summary>
    /// <param name="choices">The new choices.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="InvalidOperationException">When this is not a category.</exception>
    public AttributeDefinition WithChoices(IEnumerable<CategoryChoice> choices)
    {
        RequireKind(AttributeKind.Category);
        return CarryLabelsTo(new AttributeDefinition(Id, Name, Kind, choices, Scale, YesColour, NoColour, RawJson, Extras, SameFamily(), SameStates()));
    }

    /// <summary>A copy of a number attribute with another colour scale.</summary>
    /// <param name="scale">The new scale.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="InvalidOperationException">When this is not a number attribute.</exception>
    public AttributeDefinition WithScale(NumberScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        RequireKind(AttributeKind.Number);
        return CarryLabelsTo(new AttributeDefinition(Id, Name, Kind, Choices, scale, YesColour, NoColour, RawJson, Extras, SameFamily(), SameStates()));
    }

    /// <summary>A copy of a yes/no attribute with other colours.</summary>
    /// <param name="yesColour">The colour of "yes".</param>
    /// <param name="noColour">The colour of "no".</param>
    /// <returns>The copy.</returns>
    /// <exception cref="InvalidOperationException">When this is not a yes/no attribute.</exception>
    public AttributeDefinition WithYesNoColours(MapColour yesColour, MapColour noColour)
    {
        RequireKind(AttributeKind.YesNo);
        return CarryLabelsTo(new AttributeDefinition(Id, Name, Kind, Choices, Scale, yesColour, noColour, RawJson, Extras, SameFamily(), SameStates()));
    }

    /// <summary>True when two definitions say exactly the same thing (used to see whether an edit changed anything).</summary>
    /// <param name="other">The other definition.</param>
    /// <returns>True when ID, name, kind, choices, scale, colours and kept text are all the same.</returns>
    public bool SameAs(AttributeDefinition other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Id != other.Id || Name != other.Name || Kind != other.Kind || !Equals(Scale, other.Scale)
            || YesColour != other.YesColour || NoColour != other.NoColour || RawJson != other.RawJson
            || !ReferenceEquals(Extras, other.Extras) || Choices.Count != other.Choices.Count || !SameFamilyAs(other) || !SameStatesAs(other)
            || !TagList.Same(Tags, other.Tags) || Hidden != other.Hidden)
        {
            return false;
        }

        for (int i = 0; i < Choices.Count; i++)
        {
            CategoryChoice mine = Choices[i];
            CategoryChoice theirs = other.Choices[i];
            if (mine.Id != theirs.Id || mine.Name != theirs.Name || mine.Colour != theirs.Colour || !ReferenceEquals(mine.Extras, theirs.Extras)
                || mine.Favourite != theirs.Favourite)
            {
                return false;
            }
        }

        return true;
    }

    private void RequireKind(AttributeKind kind)
    {
        if (Kind != kind)
        {
            throw new InvalidOperationException("The attribute '" + Name + "' is not of the kind " + kind + ".");
        }
    }

    private static List<CategoryChoice> CopyChoices(IEnumerable<CategoryChoice> choices)
    {
        List<CategoryChoice> copy = new List<CategoryChoice>();
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (CategoryChoice choice in choices)
        {
            ArgumentNullException.ThrowIfNull(choice);
            if (!ids.Add(choice.Id))
            {
                throw new ArgumentException("Two choices share the ID '" + choice.Id + "'.", nameof(choices));
            }

            copy.Add(choice);
        }

        return copy;
    }
}
