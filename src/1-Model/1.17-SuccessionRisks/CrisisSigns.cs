// CrisisSigns.cs
//
// WHAT: the warnings of the group "succession crisis", but the empty throne:
//   - about whoever took the office: a child, a distant relative, someone else
//     than the lawful heir, or someone who could not be elected;
//   - about the others: no heir at all, two equal claims, and rivals.
//
// The rivals are found in CrisisSignsRivals.cs.
//
// DISTANT: 4 steps or more through the family tree and not a descendant, so
// from a first cousin on (inferred: a brother is 2 steps away, a nephew 3).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Finds what makes a succession uncertain (see the file header).</summary>
internal sealed partial class CrisisSigns
{
    private const int DistantSteps = 4;

    private readonly CharacterBook book;
    private readonly Succession succession;
    private readonly SuccessionLaw law;
    private readonly int ageOfMajority;
    private readonly IReadOnlySet<string> leftOut;
    private readonly Character before;

    /// <summary>Prepares the search for one succession.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="succession">The succession.</param>
    /// <param name="ageOfMajority">Whoever comes to office under this age is a child.</param>
    /// <param name="leftOut">The IDs of those who cannot take the seat (they hold another one of the same office).</param>
    public CrisisSigns(CharacterBook book, Succession succession, int ageOfMajority, IReadOnlySet<string> leftOut)
    {
        this.book = book;
        this.succession = succession;
        this.ageOfMajority = ageOfMajority;
        law = succession.Law;
        this.leftOut = leftOut;
        before = succession.Seat.Before;
    }

    /// <summary>All the warnings, the most serious first.</summary>
    /// <param name="rivals">What Rivals found.</param>
    /// <returns>A new list.</returns>
    public List<SuccessionWarning> All(IReadOnlyList<(Character Person, string Claim)> rivals)
    {
        List<SuccessionWarning> warnings = new List<SuccessionWarning>();
        AddLawful(warnings, rivals);
        AddTaker(warnings);
        AddOthers(warnings, rivals);
        return warnings;
    }

    // Whether the law was followed.
    private void AddLawful(List<SuccessionWarning> warnings, IReadOnlyList<(Character Person, string Claim)> rivals)
    {
        Character taker = succession.Taker;
        int place = new List<Character>(succession.Line).FindIndex(person => person.Id == taker.Id) + 1;
        if (place == 0 && OnlyMissesABirth())
        {
            return;
        }

        if (succession.Line.Count == 0 && (law.FollowsBlood || law.FollowsDynasty))
        {
            bool noDynasty = law.FollowsDynasty && before.LineageId == null;
            warnings.Add(new SuccessionWarning(WarningKind.NoHeir, noDynasty
                ? book.WholeNameOf(before) + " belonged to no dynasty."
                : "Nobody alive could inherit from " + book.WholeNameOf(before) + "."));
        }
        else if (succession.Heir != null && place != 1)
        {
            List<string> why = new List<string> { place > 0 ? "number " + place + " in line" : "not in line" };
            foreach ((Character person, string claim) in rivals)
            {
                if (person.Id == taker.Id)
                {
                    why.Add("the first " + claim);
                }
            }

            warnings.Add(new SuccessionWarning(WarningKind.HeirPassedOver,
                book.WholeNameOf(taker) + " took office, not " + book.WholeNameOf(succession.Heir) + " (" + string.Join("; ", why) + ")."));
        }
        else if (law.Rule is SuccessionRule.ElectedFromDynasty or SuccessionRule.ElectedFromEveryone && place == 0)
        {
            warnings.Add(new SuccessionWarning(WarningKind.NotACandidate, book.WholeNameOf(taker) + " could not be elected under the law."));
        }
    }

    // Whether the one who took it is out of line only because the map has no year of birth
    // for them: a law with a youngest age, or that compares ages or votes in a
    // dynasty, then leaves them out (NextHolder.cs). That proves nothing against them.
    private bool OnlyMissesABirth()
    {
        Character taker = succession.Taker;
        if (taker.Birth.Number != null)
        {
            return false;
        }

        if (law.FollowsBlood)
        {
            return law.YoungestAge > 0
                && NextHolder.LineOf(book, succession.SeatOfLine, law with { YoungestAge = 0 }, new SeededRandom(1), leftOut).Exists(person => person.Id == taker.Id);
        }

        return !law.FollowsDynasty || (before.LineageId != null && taker.LineageId == before.LineageId);
    }

    // How old whoever took it was, and how near to the one before.
    private void AddTaker(List<SuccessionWarning> warnings)
    {
        Character taker = succession.Taker;
        string name = book.WholeNameOf(taker);
        double? age = LifeSpan.AgeAt(taker, succession.TakenAt);
        if (age < ageOfMajority)
        {
            warnings.Add(new SuccessionWarning(WarningKind.ChildHeir, name + " came to office aged " + CharacterDate.NumberText(Math.Floor(age.Value)) + "."));
        }

        (int Up, int Down)? way = law.FollowsBlood ? Kinship.NearestWay(book, before, taker) : null;
        if (way != null && way.Value.Up > 0 && way.Value.Up + way.Value.Down >= DistantSteps)
        {
            warnings.Add(new SuccessionWarning(WarningKind.DistantHeir, name + " was only a " + KinWords.Of(book, taker, before) + "."));
        }
    }

    // Those who had an equal claim, or a rival one.
    private void AddOthers(List<SuccessionWarning> warnings, IReadOnlyList<(Character Person, string Claim)> rivals)
    {
        Character? heir = succession.Heir;
        Character? equal = heir == null ? null : FindEqual(heir);
        if (heir != null && equal != null)
        {
            bool sameYear = heir.Birth.Number != null && equal.Birth.Number != null;
            warnings.Add(new SuccessionWarning(WarningKind.EqualClaim, book.WholeNameOf(heir) + " and " + book.WholeNameOf(equal)
                + (sameYear ? " were born in the same year." : ": nobody knows who was the elder.")));
        }

        foreach ((Character person, string claim) in rivals)
        {
            if (person.Id != succession.Taker.Id)
            {
                warnings.Add(new SuccessionWarning(WarningKind.RivalClaim,
                    KinWords.Describe(book, person, before, succession.LineAt) + ", would have inherited " + claim + "."));
            }
        }
    }

    // Someone in line whom only an unknown or equal birth year puts after the heir.
    private Character? FindEqual(Character heir)
    {
        HashSet<string> siblings = new HashSet<string>(StringComparer.Ordinal);
        foreach (Character sibling in book.SiblingsOf(heir.Id))
        {
            siblings.Add(sibling.Id);
        }

        for (int i = 1; i < succession.Line.Count; i++)
        {
            Character other = succession.Line[i];
            bool birthDoubtful = heir.Birth.Number == null || other.Birth.Number == null || heir.Birth.Number == other.Birth.Number;
            if (birthDoubtful && (i == 1 || siblings.Contains(other.Id)) && WouldComeFirst(other, heir))
            {
                return other;
            }
        }

        return null;
    }

    // Tries it out: had the other been born a little before the heir (after, where
    // the youngest inherits), would they come first? The sex, a half-brother on the
    // other side of the family and all the rest of the law then count by themselves.
    private bool WouldComeFirst(Character other, Character heir)
    {
        double around = heir.Birth.Number ?? before.Birth.Number ?? 0;
        double tried = law.Rule == SuccessionRule.YoungestChild ? around + 0.5 : around - 0.5;
        CharacterBook otherwise = book.WithChanged(other with { Birth = new CharacterDate(tried, "") });
        List<Character> line = NextHolder.LineOf(otherwise, succession.SeatOfLine, law, new SeededRandom(1), leftOut);
        return line.Count > 0 && line[0].Id == other.Id;
    }
}
