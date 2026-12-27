// FamilyTreeGrowth.cs
//
// WHAT: a family tree that GROWS (0.72.0). It starts as the tree around one
// person (FamilyTreeLayout) and remembers the steps taken since:
//   - Open: show all the direct relatives of a person already shown;
//   - Fold: hide the people reached THROUGH a person;
//   - Reach: show someone further away, with the relatives in between.
// Everyone already shown stays shown when the tree opens or reaches.
// "Build" gives the boxes and lines after all the steps (TreeGrower.cs).
//
// WHY (the project owner's request, December 2026): drawing the whole tree
// again around each person clicked made people disappear, and one's
// bearings with them.
//
// WHY STEPS and not a list of the people shown: the map can change while
// the tree is open. Doing the steps again on the new characters shows a
// child just added to an opened person, and forgets someone removed.
//
// A growth can also start from an OFFICE (0.82.0): the tree then begins with
// all its holders and the relatives between them (TreeFamilies.cs), and grows
// by the same steps.
//
// A growth never changes: each step gives a new one. "Back" in the window
// is then simple: keep the old one.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>What a step of the tree's growth does (see FamilyTreeGrowth).</summary>
public enum TreeStepKind
{
    /// <summary>Shows all the direct relatives of a person.</summary>
    Open,

    /// <summary>Hides the people reached through a person.</summary>
    Fold,

    /// <summary>Shows a person further away and the relatives in between.</summary>
    Reach,
}

/// <summary>One step of the tree's growth. Example: <c>new TreeStep(TreeStepKind.Open, "ch-3")</c>.</summary>
/// <param name="Kind">What is done.</param>
/// <param name="CharacterId">The person it is done to.</param>
public sealed record TreeStep(TreeStepKind Kind, string CharacterId);

/// <summary>A family tree that grows step by step (see the file header).</summary>
public sealed class FamilyTreeGrowth
{
    private readonly List<TreeStep> steps;

    /// <summary>A tree around one person, without any step yet.</summary>
    /// <param name="startId">The person the tree starts from.</param>
    public FamilyTreeGrowth(string startId)
        : this(startId, null, new List<TreeStep>())
    {
    }

    private FamilyTreeGrowth(string startId, string? officeId, List<TreeStep> steps)
    {
        ArgumentNullException.ThrowIfNull(startId);
        StartId = startId;
        OfficeId = officeId;
        this.steps = steps;
    }

    /// <summary>The tree of the holders of an office, without any step yet.</summary>
    /// <param name="officeId">The office's ID (a StateFunction).</param>
    /// <returns>The growth; its holders are read again each time it is built.</returns>
    public static FamilyTreeGrowth OfOffice(string officeId)
    {
        ArgumentException.ThrowIfNullOrEmpty(officeId);
        return new FamilyTreeGrowth("", officeId, new List<TreeStep>());
    }

    /// <summary>The person the tree started from; "" for the tree of an office.</summary>
    public string StartId { get; }

    /// <summary>The office whose holders the tree shows, or null for the tree around a person.</summary>
    public string? OfficeId { get; }

    /// <summary>The steps taken since, oldest first.</summary>
    public IReadOnlyList<TreeStep> Steps
    {
        get { return steps; }
    }

    /// <summary>The same tree with one more step.</summary>
    /// <param name="kind">What is done.</param>
    /// <param name="characterId">The person it is done to.</param>
    /// <returns>The new growth; this one is not changed.</returns>
    public FamilyTreeGrowth With(TreeStepKind kind, string characterId)
    {
        ArgumentNullException.ThrowIfNull(characterId);
        return new FamilyTreeGrowth(StartId, OfficeId, new List<TreeStep>(steps) { new TreeStep(kind, characterId) });
    }

    /// <summary>The boxes and lines after all the steps.</summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="generationsUp">Generations of ancestors shown at the start (see FamilyTreeLayout.Build; not used for an office).</param>
    /// <param name="generationsDown">Generations of descendants shown at the start.</param>
    /// <returns>The tree; empty when the start person is not in the book. A step about someone not shown is skipped.</returns>
    public GrownTree Build(CharacterBook book, int generationsUp, int generationsDown)
    {
        ArgumentNullException.ThrowIfNull(book);
        TreeFamilies families = OfficeId != null
            ? TreeFamilies.OfOffice(book, OfficeId)
            : TreeFamilies.AroundPerson(book, FamilyTreeLayout.Build(book, StartId, generationsUp, generationsDown));
        foreach (TreeStep step in steps)
        {
            families.Do(step);
        }

        return families.Result();
    }
}
