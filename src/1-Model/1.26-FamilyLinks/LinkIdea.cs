// LinkIdea.cs
//
// WHAT: the words shared by this subset: an idea of a link (what to do, with whom), and
// the same idea once it was tried (LinkProposal), as the user sees it in the list.
//
// WHY AN IDEA HOLDS ONLY IDS AND A NUMBER: two equal ideas are then the same idea ("record"
// compares the contents). The window finds the one the user chose again after the map or the seed changed.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>The kinds of link, in the order in which they are listed.</summary>
public enum FamilyLinkKind
{
    /// <summary>A wedding between them, or between their families.</summary>
    Marriage,

    /// <summary>They share an ancestor.</summary>
    CommonAncestor,

    /// <summary>One descends from the other.</summary>
    Descent,

    /// <summary>A child of both, without a wedding.</summary>
    ChildTogether,

    /// <summary>One adopts the other.</summary>
    Adoption,
}

/// <summary>What is done to make a link. "One" and "other" are the two people of LinkIdea.</summary>
public enum LinkRecipe
{
    /// <summary>One marries the other; both are on the map.</summary>
    Wedding,

    /// <summary>A new child of one marries the other.</summary>
    WeddingOfNewChild,

    /// <summary>A new brother or sister of one marries the other.</summary>
    WeddingOfNewSibling,

    /// <summary>A new child of one marries a new child of the other.</summary>
    WeddingOfNewChildren,

    /// <summary>One is the father or mother of the other.</summary>
    Parent,

    /// <summary>The other descends from one, through new people.</summary>
    Descendants,

    /// <summary>New ancestors of one are also ancestors of the other.</summary>
    NewAncestors,

    /// <summary>They have a child without being married.</summary>
    ChildTogether,

    /// <summary>One adopts the other.</summary>
    Adoption,
}

/// <summary>One way to link two people (see the file header).</summary>
/// <param name="Recipe">What is done.</param>
/// <param name="OneId">The first person concerned: one of the two people, or a relative.</param>
/// <param name="OtherId">The second one.</param>
/// <param name="Up">For new ancestors: how many generations above "one" they stand (1 = parents). Else 0.</param>
public sealed record LinkIdea(LinkRecipe Recipe, string OneId, string OtherId, int Up = 0);

/// <summary>The first and the last year in which something can happen.</summary>
/// <param name="First">The first year.</param>
/// <param name="Last">The last year.</param>
public sealed record PossibleYears(double First, double Last);

/// <summary>An idea that was tried and works.</summary>
/// <param name="Idea">The idea.</param>
/// <param name="Kind">Under which heading it is listed.</param>
/// <param name="Title">What happens. Example: "Ada (sister of Robert) marries Hugh".</param>
/// <param name="After">What they are to each other afterwards. Example: "Hugh is the husband of Ada, the sister of Robert".</param>
/// <param name="Steps">How far they are then, in steps of the family tree (1 for husband and wife).</param>
/// <param name="NewPeople">How many people had to be made.</param>
/// <param name="Years">When it can happen, if the user may choose the year; else null.</param>
public sealed record LinkProposal(LinkIdea Idea, FamilyLinkKind Kind, string Title, string After, int Steps, int NewPeople, PossibleYears? Years);

/// <summary>What LinkFinder found.</summary>
/// <param name="Today">How the two people are linked on the map, or null.</param>
/// <param name="Proposals">The ways to link them, by kind, the closest first.</param>
/// <param name="WhyNoWedding">Why the two people cannot marry each other, or "" when they can.</param>
public sealed record LinksFound(KnownLink? Today, IReadOnlyList<LinkProposal> Proposals, string WhyNoWedding);

/// <summary>What is needed to look for links and to make them.</summary>
/// <param name="Book">The map's characters.</param>
/// <param name="FirstId">One of the two people.</param>
/// <param name="SecondId">The other one.</param>
/// <param name="Settings">How people live and what they are called.</param>
/// <param name="Seed">The seed.</param>
public sealed record LinkRequest(CharacterBook Book, string FirstId, string SecondId, LineSettings Settings, long Seed);

/// <summary>A link that was made; nothing is added to the map yet.</summary>
/// <param name="Idea">The idea.</param>
/// <param name="Additions">Everything to add to the map.</param>
/// <param name="Preview">The map's characters with all of it added.</param>
/// <param name="Link">How the two people are linked now.</param>
/// <param name="Notes">Remarks for the user.</param>
public sealed record LinkMade(LinkIdea Idea, BookAdditions Additions, CharacterBook Preview, KnownLink Link, IReadOnlyList<string> Notes)
{
    /// <summary>The link in a whole sentence, with the names of the new people.</summary>
    public string Sentence { get; init; } = "";
}
