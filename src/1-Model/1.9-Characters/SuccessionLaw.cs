// SuccessionLaw.cs
//
// WHAT: the choices that say who comes next in an office ("Next holder",
// 0.82.0): the rule, whether men or women come first, who is left out.
//
// WHERE THE RULES COME FROM: they are simple forms of customs of history
// (established). EldestChild is "primogeniture": a line is exhausted before the
// next one begins, so the son of a dead eldest son comes before the second
// son. YoungestChild is "ultimogeniture". BrothersFirst is "lateral"
// succession, as among the princes of Kiev. EldestOfDynasty is "seniority",
// as among the Ottomans after 1617. ElectedFromDynasty is close to the Irish
// and Scottish "tanistry". "Men only" also leaves out those related through
// women, as the French "Salic law" did.
//
// IN A DYNASTY OR AN ELECTION there is no way through the family tree to look
// at: only the person's own sex and own birth count, and "men first" puts every
// man before every woman.
//
// SAVED WITH AN OFFICE since format 1.36 (StateFunction.Law, 0.87.0): this is why the
// law lives here with the offices, and not in 1.10 with the code that follows it.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>How the next holder is found (see the file header).</summary>
public enum SuccessionRule
{
    /// <summary>The eldest child and their descendants, then the next child; then brothers and sisters, uncles and aunts...</summary>
    EldestChild,

    /// <summary>The same, with the youngest first.</summary>
    YoungestChild,

    /// <summary>The fewest steps away in the family tree; the elder first at the same distance.</summary>
    ClosestRelative,

    /// <summary>Brothers, sisters and cousins of the holder's generation first, then the generation after.</summary>
    BrothersFirst,

    /// <summary>The oldest living member of the holder's dynasty.</summary>
    EldestOfDynasty,

    /// <summary>A member of the holder's dynasty drawn at random.</summary>
    ElectedFromDynasty,

    /// <summary>Anyone of the map drawn at random.</summary>
    ElectedFromEveryone,

    /// <summary>Always a new person, from no known family.</summary>
    Stranger,
}

/// <summary>Whether men or women come first, or alone.</summary>
public enum SuccessionSexes
{
    /// <summary>Men and women alike.</summary>
    Alike,

    /// <summary>A son before every daughter, even an elder one.</summary>
    MenFirst,

    /// <summary>Only men, and only those related through men.</summary>
    MenOnly,

    /// <summary>A daughter before every son.</summary>
    WomenFirst,

    /// <summary>Only women, and only those related through women.</summary>
    WomenOnly,
}

/// <summary>
/// The whole law of succession (see the file header).
/// Example: <c>new SuccessionLaw { Rule = SuccessionRule.EldestChild, Sexes = SuccessionSexes.MenOnly }</c>.
/// </summary>
public sealed record SuccessionLaw
{
    /// <summary>How the next holder is found.</summary>
    public SuccessionRule Rule { get; init; } = SuccessionRule.EldestChild;

    /// <summary>Whether men or women come first, or alone.</summary>
    public SuccessionSexes Sexes { get; init; } = SuccessionSexes.MenFirst;

    /// <summary>True when people born out of wedlock, and those related through them, may succeed.</summary>
    public bool OutOfWedlock { get; init; }

    /// <summary>True when adopted children count as children of the family.</summary>
    public bool Adopted { get; init; } = true;

    /// <summary>The youngest age at which one may take the office (0: a baby may).</summary>
    public int YoungestAge { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>True when the law names one heir beforehand; false for the elections and for "someone new".</summary>
    public bool NamesAnHeir
    {
        get { return FollowsBlood || Rule == SuccessionRule.EldestOfDynasty; }
    }

    /// <summary>True for the rules that follow the family tree, and not a whole dynasty or an election.</summary>
    public bool FollowsBlood
    {
        get { return Rule is SuccessionRule.EldestChild or SuccessionRule.YoungestChild or SuccessionRule.ClosestRelative or SuccessionRule.BrothersFirst; }
    }

    /// <summary>True for the rules that choose inside the holder's dynasty.</summary>
    public bool FollowsDynasty
    {
        get { return Rule is SuccessionRule.EldestOfDynasty or SuccessionRule.ElectedFromDynasty; }
    }

    /// <summary>True when the throne stays in a family or a dynasty; false when anybody can come next (elected from everyone, always a stranger).</summary>
    public bool StaysInFamily
    {
        get { return FollowsBlood || FollowsDynasty; }
    }
}
