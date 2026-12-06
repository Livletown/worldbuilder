// ChoiceDraft.cs (subset 3.3 Interface)
//
// WHAT: one choice of a category attribute as typed in the attribute
// window (AttributeDraft.cs builds the finished choices from these).
//
// WHY A FILE OF ITS OWN: AttributeDraft.cs stays near the 300-line limit.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One choice of a category being edited: its ID (kept when editing), name, colour text and list of names.</summary>
public sealed class ChoiceDraft
{
    /// <summary>The choice's ID: an existing one when editing, a new one otherwise.</summary>
    public string Id { get; set; } = StableIds.NewChoiceId();

    /// <summary>The name as typed.</summary>
    public string Name { get; set; } = "";

    /// <summary>The colour as typed, for example "#3a7bd5".</summary>
    public string ColourText { get; set; } = "#3a7bd5";

    /// <summary>The list of names for this value (format 1.17), or "" for none.</summary>
    public string NameList { get; set; } = "";
}
