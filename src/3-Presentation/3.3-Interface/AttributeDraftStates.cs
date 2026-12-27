// AttributeDraftStates.cs (subset 3.3 Interface)
//
// WHAT: the part of AttributeDraft ("partial class") for attributes of
// kind States (format 1.12): the kinds of link as typed in the attribute
// window (a name, and how a state linked this way looks on the map), their
// checks, and how they become the finished attribute.
//
// WHAT THE WINDOW DOES NOT EDIT: the states themselves. They are made,
// renamed, linked and removed in the side panel and the States window
// (StatesWindow.cs), each change a command of its own, because a map may
// hold thousands of states. The window keeps the states as they are; a
// state linked by a kind removed here lies under no state from then on
// (AttributeDefinition.WithStatesCleaned).
//
// WHY NO KIND IS MADE FOR THE USER: the project owner's rule, no presets
// ("substate, vassal, tributary... kinds you create"). The window shows
// examples in its hint instead.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One kind of link between states as typed in the attribute window (format 1.12).</summary>
public sealed class LinkKindDraft
{
    /// <summary>The kind's ID (a new one for a kind added in the window).</summary>
    public string Id { get; set; } = StableIds.NewLinkKindId();

    /// <summary>The name as typed, such as "Vassal".</summary>
    public string Name { get; set; } = "";

    /// <summary>How a state linked this way is coloured on the map.</summary>
    public LinkColouring Colouring { get; set; } = LinkColouring.UpperColour;

    /// <summary>True when its name is written in italic with its upper state in brackets.</summary>
    public bool NamedWithUpper { get; set; }
}

/// <summary>The States part of the attribute window's draft (see the file header).</summary>
public sealed partial class AttributeDraft
{
    /// <summary>For States: the kinds of link, in the user's order.</summary>
    public List<LinkKindDraft> LinkKinds { get; } = new List<LinkKindDraft>();

    /// <summary>Adds an empty kind of link at the end of the list.</summary>
    /// <returns>The new kind.</returns>
    public LinkKindDraft AddLinkKind()
    {
        LinkKindDraft kind = new LinkKindDraft();
        LinkKinds.Add(kind);
        return kind;
    }

    // Every kind needs a name: a link shown as "(no name)" in every list would help nobody.
    private string? StatesProblem()
    {
        for (int i = 0; i < LinkKinds.Count; i++)
        {
            if (LinkKinds[i].Name.Trim().Length == 0)
            {
                return "Give kind of link " + (i + 1) + " a name (for example Substate or Vassal).";
            }
        }

        return null;
    }

    // The States attribute: the kinds as typed (an existing kind keeps its
    // extra fields), the states as they were.
    private AttributeDefinition BuildStates(string name, AttributeDefinition? previous)
    {
        List<LinkKind> kinds = new List<LinkKind>();
        foreach (LinkKindDraft draft in LinkKinds)
        {
            LinkKind? before = previous?.FindLinkKind(draft.Id);
            kinds.Add(new LinkKind(draft.Id, draft.Name.Trim(), draft.Colouring, draft.NamedWithUpper, before?.Extras));
        }

        IReadOnlyList<PoliticalState> states = previous != null && previous.Kind == AttributeKind.States
            ? previous.States : new List<PoliticalState>();
        AttributeDefinition empty = AttributeDefinition.MakeStates(Id, name, kinds, new PoliticalState[0], previous?.Extras);
        return empty.WithStatesCleaned(kinds, states);
    }
}
