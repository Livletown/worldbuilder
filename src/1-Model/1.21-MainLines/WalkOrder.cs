// WalkOrder.cs
//
// WHAT: what the line walker (LineWalker.cs) is asked to make: from which head,
// from when to when, and what the family must look like on the last day. And
// what it gives back: one LineSpan for each head.
//
// THE LAST DAY IS WHERE EVENTS HAPPEN: a coup in 1120 needs a ruler in 1120, a
// child ruler needs a ruler who dies then with a child as heir. So each stretch of
// calm between two events is one walk, with an aim for its last day.

using System.Collections.Generic;

namespace Worldbuilder.Model.MainLines;

/// <summary>What must be true on the last day of a walk.</summary>
internal enum LineAim
{
    /// <summary>Nothing special.</summary>
    Anything,

    /// <summary>A grown-up of the sex the law prefers is first in line.</summary>
    GrownUpHeir,

    /// <summary>A child of a given age is first in line.</summary>
    ChildHeir,

    /// <summary>The head leaves no child of the sex the law prefers, but one of the other sex.</summary>
    HeirOfOtherSex,

    /// <summary>Nobody is left in line.</summary>
    NobodyLeft,

    /// <summary>The head lives and goes on elsewhere (someone who takes a throne back): their family is made later.</summary>
    HeadGoesOn,
}

/// <summary>One stretch of a line to make (see the file header).</summary>
/// <param name="HeadId">The first head.</param>
/// <param name="From">When they become the head.</param>
/// <param name="Until">The last day.</param>
/// <param name="Aim">What must be true on it.</param>
internal sealed record WalkOrder(string HeadId, double From, double Until, LineAim Aim)
{
    /// <summary>For ChildHeir: the child's age.</summary>
    public int HeirAge { get; init; }

    /// <summary>True when the last head dies on the last day; false when they live longer.</summary>
    public bool LastHeadDies { get; init; } = true;

    /// <summary>The office whose law is followed, or "" for a house without an office.</summary>
    public string OfficeId { get; init; } = "";

    /// <summary>For a house: only members of this dynasty can be its heads, not the family it branched off from; null for a throne.</summary>
    public string? OnlyDynasty { get; init; }

    /// <summary>True when the heads hold the office (then each reign is written into the world's book).</summary>
    public bool HoldOffice { get; init; }

    /// <summary>True when the last head keeps the office after the last day: the reign then has no typed end.</summary>
    public bool KeepsOffice { get; init; }

    /// <summary>People who never inherit in this line, nor their descendants: the head of a rival line.</summary>
    public IReadOnlyList<string> LeftOut { get; init; } = new List<string>();

    /// <summary>
    /// Who founded this line, or "". When a son overthrows his father, the father and his other descendants are
    /// left out, but not the son's own family.
    /// </summary>
    public string FounderId { get; init; } = "";
}

/// <summary>One head of a line.</summary>
/// <param name="PersonId">The head.</param>
/// <param name="From">When they become the head.</param>
/// <param name="Until">When they stop.</param>
/// <param name="DiesThen">True when they stop because they die.</param>
internal sealed record LineSpan(string PersonId, double From, double Until, bool DiesThen);
