// LineageRule.cs
//
// WHAT: each lineage's rule for newborns (spec 1.4): which parent's lineage
// a child joins. How the rules of the father's and the mother's lineages
// are combined is in LineageInheritance.cs.
//
// WHY THE ORDER OF THE VALUES MATTERS: the file stores a word, not the
// number, so the order can change without breaking files; the window's
// list shows the values in this order.

namespace Worldbuilder.Model.Characters;

/// <summary>Which parent's lineage a newborn joins (see the file header).</summary>
public enum LineageRule
{
    /// <summary>The father's lineage (patrilineal; the usual medieval rule).</summary>
    Father,

    /// <summary>The mother's lineage (matrilineal).</summary>
    Mother,

    /// <summary>
    /// The lineage of the higher-ranked parent. Until functions exist (the
    /// next part of the spec), the father counts as the higher-ranked parent.
    /// </summary>
    HigherRanked,
}
