// AttributeKind.cs
//
// WHAT: the kinds of attribute a user can create (Alban's choice, decision
// card of 5 December 2026: categories, numbers, text, yes/no; no links yet),
// and (step 7 part B) group families: nested groups of provinces.
//
// WHY "FromNewerApp": a newer version of the app may add kinds (for example
// links to other entities). An older app cannot understand them, but it must
// not lose them either (design document, section 5: files are shared between
// friends with different versions). Such an attribute is kept unchanged, not
// shown, and written back as it was read.

namespace Worldbuilder.Model.Attributes;

/// <summary>The kind of an attribute: what its values look like.</summary>
public enum AttributeKind
{
    /// <summary>One value from a list, each with a colour. Example: culture = "Breton".</summary>
    Category,

    /// <summary>A number, shown as a colour gradient. Example: population = 12,000.</summary>
    Number,

    /// <summary>Free text, shown in the side panel, not as a colour. Example: notes.</summary>
    Text,

    /// <summary>Yes or no, each with a colour. Example: coastal = yes.</summary>
    YesNo,

    /// <summary>
    /// A family of nested province groups, with levels the user names
    /// (step 7 part B). Example: family "Geography", levels "Area" inside
    /// "Region"; a province is in the area "Léon", which is in the region
    /// "Brittany". See GroupFamily.cs.
    /// </summary>
    Groups,

    /// <summary>A kind made by a newer version of the app: kept unchanged, not shown (see the file header).</summary>
    FromNewerApp,
}
