// SuccessionWarning.cs
//
// WHAT: one thing that can go wrong in a succession, with the sentence that
// says it: "Child heir: Hugh is aged 3."
//
// TWO GROUPS, the two halves of the project owner's request:
//   - foreign inheritance: the office may go to someone of another realm or
//     another dynasty;
//   - succession crisis: nobody, or not surely one person, can take it.

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>What a warning is about.</summary>
public enum WarningKind
{
    /// <summary>The heir already rules a state of another realm.</summary>
    ForeignRuler,

    /// <summary>The heir holds an office, but not the throne, in another realm.</summary>
    ForeignOffice,

    /// <summary>The heir is also first in line in another realm.</summary>
    HeirOfTwoRealms,

    /// <summary>The heir is married to the ruler of another realm.</summary>
    ForeignMarriage,

    /// <summary>Someone with a rival claim rules another realm.</summary>
    ForeignClaim,

    /// <summary>The heir is of another dynasty.</summary>
    OtherDynasty,

    /// <summary>Nobody can inherit under the law.</summary>
    NoHeir,

    /// <summary>The heir is not of age.</summary>
    ChildHeir,

    /// <summary>The heir is a cousin or someone further away.</summary>
    DistantHeir,

    /// <summary>Two people stand at the same place, for example twins.</summary>
    EqualClaim,

    /// <summary>Someone else would inherit under a slightly different law.</summary>
    RivalClaim,

    /// <summary>Someone else than the heir took the office.</summary>
    HeirPassedOver,

    /// <summary>The office stayed empty for more than a year.</summary>
    EmptyThrone,
}

/// <summary>A warning about one succession (see the file header).</summary>
/// <param name="Kind">What it is about.</param>
/// <param name="Text">A whole sentence for the user.</param>
public sealed record SuccessionWarning(WarningKind Kind, string Text)
{
    /// <summary>True for the foreign inheritances, false for the crises.</summary>
    public bool IsForeign
    {
        get
        {
            return Kind is WarningKind.ForeignRuler or WarningKind.ForeignOffice or WarningKind.HeirOfTwoRealms
                or WarningKind.ForeignMarriage or WarningKind.ForeignClaim or WarningKind.OtherDynasty;
        }
    }

    /// <summary>The kind in two or three words, for example "Child heir".</summary>
    public string Title
    {
        get
        {
            return Kind switch
            {
                WarningKind.ForeignRuler => "Foreign ruler",
                WarningKind.ForeignOffice => "Office abroad",
                WarningKind.HeirOfTwoRealms => "Heir of two realms",
                WarningKind.ForeignMarriage => "Foreign marriage",
                WarningKind.ForeignClaim => "Foreign claim",
                WarningKind.OtherDynasty => "Other dynasty",
                WarningKind.NoHeir => "No heir",
                WarningKind.ChildHeir => "Child heir",
                WarningKind.DistantHeir => "Distant heir",
                WarningKind.EqualClaim => "Equal claims",
                WarningKind.RivalClaim => "Rival claim",
                WarningKind.HeirPassedOver => "Heir passed over",
                _ => "Empty throne",
            };
        }
    }
}
