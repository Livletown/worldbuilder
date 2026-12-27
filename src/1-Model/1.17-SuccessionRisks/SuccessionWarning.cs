// SuccessionWarning.cs
//
// WHAT: one thing that was wrong in a succession, with the sentence that
// says it: "Child heir: Hugh came to office aged 3."
//
// THREE GROUPS, from the project owner's requests:
//   - second office: whoever took it already held an office in another state. These are
//     in a list of their own (Succession.SecondOffices): they may be no trouble at all;
//   - foreign inheritance: the office went to someone, or was claimed by someone, of another realm or
//     another dynasty;
//   - succession crisis: who took it was a child, a distant relative or not the lawful
//     heir, others had a claim, or nobody came for years.

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>What a warning is about.</summary>
public enum WarningKind
{
    /// <summary>Second office: whoever took it already ruled another state.</summary>
    RulerElsewhere,

    /// <summary>Second office: whoever took it already held an office, but not the throne, in another state.</summary>
    OfficeElsewhere,

    /// <summary>Whoever took it already ruled a state of another realm.</summary>
    ForeignRuler,

    /// <summary>Whoever took it held an office, but not the throne, in another realm.</summary>
    ForeignOffice,

    /// <summary>Whoever took it was married to the ruler of another realm.</summary>
    ForeignMarriage,

    /// <summary>The lawful heir passed over, or someone with a rival claim, ruled another realm.</summary>
    ForeignClaim,

    /// <summary>Whoever took it was of another dynasty.</summary>
    OtherDynasty,

    /// <summary>Nobody could inherit under the law.</summary>
    NoHeir,

    /// <summary>Whoever took it was not of age.</summary>
    ChildHeir,

    /// <summary>Whoever took it was a cousin of the one before, or further away.</summary>
    DistantHeir,

    /// <summary>Two people stood at the same place, for example twins.</summary>
    EqualClaim,

    /// <summary>Someone else would have inherited under a slightly different law.</summary>
    RivalClaim,

    /// <summary>Someone else than the lawful heir took the office.</summary>
    HeirPassedOver,

    /// <summary>The law was an election, and whoever took it could not be elected.</summary>
    NotACandidate,

    /// <summary>The office stayed empty for more than a year.</summary>
    EmptyThrone,
}

/// <summary>A warning about one succession (see the file header).</summary>
/// <param name="Kind">What it is about.</param>
/// <param name="Text">A whole sentence for the user.</param>
public sealed record SuccessionWarning(WarningKind Kind, string Text)
{
    /// <summary>Among <see cref="Succession.Warnings"/>: true for the foreign inheritances, false for the crises.</summary>
    public bool IsForeign
    {
        get
        {
            return Kind is WarningKind.ForeignRuler or WarningKind.ForeignOffice or WarningKind.ForeignMarriage
                or WarningKind.ForeignClaim or WarningKind.OtherDynasty;
        }
    }

    /// <summary>The kind in two or three words, for example "Child heir".</summary>
    public string Title
    {
        get
        {
            return Kind switch
            {
                WarningKind.RulerElsewhere => "Ruler elsewhere",
                WarningKind.OfficeElsewhere => "Office elsewhere",
                WarningKind.ForeignRuler => "Foreign ruler",
                WarningKind.ForeignOffice => "Office abroad",
                WarningKind.ForeignMarriage => "Foreign marriage",
                WarningKind.ForeignClaim => "Foreign claim",
                WarningKind.OtherDynasty => "Other dynasty",
                WarningKind.NoHeir => "No heir",
                WarningKind.ChildHeir => "Child heir",
                WarningKind.DistantHeir => "Distant heir",
                WarningKind.EqualClaim => "Equal claims",
                WarningKind.RivalClaim => "Rival claim",
                WarningKind.HeirPassedOver => "Heir passed over",
                WarningKind.NotACandidate => "Not a candidate",
                _ => "Empty throne",
            };
        }
    }
}
