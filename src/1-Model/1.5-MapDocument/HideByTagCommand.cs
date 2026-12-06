// HideByTagCommand.cs
//
// WHAT: the command "hide (or show) everything tagged X": every attribute
// and every group carrying the tag becomes hidden, or shown again
// (format 1.11). Example: hide "draft" leaves the draft religions and
// regions out of the lists until they are shown again.
//
// WHY: the project owner's request after 0.18.0: "tag and organise groups
// and attributes so that the user does not feel overwhelmed; he can hide
// some, following a tag, or even without". Hiding one item at a time is
// done in the attribute and group windows; this command does a whole tag
// at once. "Hidden" is saved on each item, so a map reopens as it was left.
// It is a command (rule 6 of CLAUDE.md): Ctrl+Z takes it back.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Hides or shows every attribute and group with a tag. Example: <c>new HideByTagCommand("draft", true)</c>.</summary>
public sealed class HideByTagCommand : IAttributeCommand
{
    private readonly string tag;
    private readonly bool hidden;

    /// <summary>Prepares the command.</summary>
    /// <param name="tag">The tag (capitals ignored).</param>
    /// <param name="hidden">True to hide, false to show again.</param>
    public HideByTagCommand(string tag, bool hidden)
    {
        ArgumentNullException.ThrowIfNull(tag);
        this.tag = tag;
        this.hidden = hidden;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return hidden ? "Hide tag" : "Show tag"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeBook result = book;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            AttributeDefinition changed = attribute;
            if (TagList.Has(attribute.Tags, tag) && attribute.Hidden != hidden)
            {
                changed = changed.WithLabels(attribute.Tags, hidden);
            }

            if (attribute.Kind == AttributeKind.Groups)
            {
                changed = WithGroupsHidden(changed);
            }

            if (attribute.Kind == AttributeKind.States)
            {
                changed = WithStatesHidden(changed);
            }

            if (!ReferenceEquals(changed, attribute))
            {
                result = result.WithChangedAttribute(changed);
            }
        }

        return ReferenceEquals(result, book)
            ? AttributeEdit.Refused("Nothing has the tag '" + tag.Trim() + "', or it is already " + (hidden ? "hidden." : "shown."))
            : AttributeEdit.Done(result);
    }

    // The States attribute with its tagged states hidden or shown (format
    // 1.12); the same object when none changes.
    private AttributeDefinition WithStatesHidden(AttributeDefinition attribute)
    {
        List<PoliticalState> states = new List<PoliticalState>();
        bool any = false;
        foreach (PoliticalState state in attribute.States)
        {
            bool change = TagList.Has(state.Tags, tag) && state.Hidden != hidden;
            states.Add(change ? state.WithLabels(state.Tags, hidden) : state);
            any = any || change;
        }

        return any ? attribute.WithStates(attribute.LinkKinds, states) : attribute;
    }

    // The family with its tagged groups hidden or shown; the same object when none changes.
    private AttributeDefinition WithGroupsHidden(AttributeDefinition family)
    {
        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        bool any = false;
        foreach (ProvinceGroup group in family.Groups)
        {
            bool change = TagList.Has(group.Tags, tag) && group.Hidden != hidden;
            groups.Add(change ? group.WithLabels(group.Tags, hidden) : group);
            any = any || change;
        }

        return any ? family.WithFamily(family.Levels, groups) : family;
    }
}
