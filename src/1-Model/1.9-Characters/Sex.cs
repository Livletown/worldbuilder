// Sex.cs
//
// WHAT: a character's sex: unknown, male or female.
//
// WHY "UNKNOWN": rough data must work (spec 1.2: "rough data still works").
// A character typed in a hurry has no sex yet; the family tree still
// shows them. Later parts (lineage rules: "father's lineage") read it.

namespace Worldbuilder.Model.Characters;

/// <summary>A character's sex. Example: <c>Sex.Female</c>.</summary>
public enum Sex
{
    /// <summary>Not given yet.</summary>
    Unknown = 0,

    /// <summary>Male.</summary>
    Male = 1,

    /// <summary>Female.</summary>
    Female = 2,
}
