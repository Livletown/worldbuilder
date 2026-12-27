// CrisisSigns.cs
//
// WHAT: the warnings of the group "succession crisis", but the empty throne:
//   - about whoever took the office: a child, a distant relative, someone else
//     than the lawful heir, or someone who could not be elected;
//   - about the others: no heir at all, two equal claims, and rivals.
//
// WHO IS A RIVAL: a law is clear, and yet wars were fought over successions,
// because a neighbouring law named someone else. So the line is worked out again
// under the nearest other laws; when another person comes first there, they
// have a claim. The three disputes looked at, with a case of history for each
// (established):
//   - men or women: Stephen against Matilda (England, 1135), or Edward III of
//     England, a claimant through his mother, against Philip VI (France, 1328);
//   - the child of a dead elder child against a closer relative: Arthur of
//     Brittany against his uncle John (England, 1199);
//   - a child born out of wedlock, when the holder leaves no other: Monmouth
//     (England, 1685).
// Where the law treats men and women alike, or follows another order on purpose
// (closest relative, brothers first), the matching dispute is not raised: it
// would come up at nearly every succession, and mean nothing (inferred).
//
// DISTANT: 4 steps or more through the family tree and not a descendant, so
// from a first cousin on (inferred: a brother is 2 steps away, a nephew 3).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Finds what makes a succession uncertain (see the file header).</summary>
internal sealed class CrisisSigns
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
        else if (law.Rule is SuccessionRule.ElectedFromDynasty or SuccessionRule.ElectedFromEveryone && place == 0 && taker.Birth.Number != null)
        {
            // Without a year of birth nobody is ever a candidate (NextHolder.cs): that proves nothing.
            warnings.Add(new SuccessionWarning(WarningKind.NotACandidate, book.WholeNameOf(taker) + " could not be elected under the law."));
        }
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
                    KinWords.Describe(book, person, before, succession.Seat.At) + ", would have inherited " + claim + "."));
            }
        }
    }

    /// <summary>Those who would have inherited under a neighbouring law (see the file header).</summary>
    /// <returns>A new list: each rival once, with their claim in words, such as "as the closest relative".</returns>
    public List<(Character Person, string Claim)> Rivals()
    {
        List<(Character Person, string Claim)> rivals = new List<(Character Person, string Claim)>();
        if (!law.NamesAnHeir)
        {
            return rivals;  // an election: nobody was the heir, so nobody disputes it
        }

        SuccessionLaw? otherSexes = WithOtherSexes();
        if (otherSexes != null)
        {
            Character? first = FirstUnder(otherSexes);
            bool stricter = otherSexes.Sexes is SuccessionSexes.MenOnly or SuccessionSexes.WomenOnly;
            AddRival(rivals, first, first == null ? "" : ClaimBySex(stricter));
        }

        if (law.Rule is SuccessionRule.EldestChild or SuccessionRule.YoungestChild)
        {
            AddRival(rivals, FindCloser(), "as a closer relative");
        }

        if (law.FollowsBlood && !law.OutOfWedlock && !HasDescendant())
        {
            Character? first = FirstUnder(law with { OutOfWedlock = true });
            bool descends = first != null && Kinship.NearestWay(book, before, first) is { Up: 0 };
            AddRival(rivals, descends ? first : null, "if birth out of wedlock did not count");
        }

        return rivals;
    }

    // "Men first" is disputed by "men only", and the reverse; the same for women. Null when they are alike.
    private SuccessionLaw? WithOtherSexes()
    {
        return law.Sexes switch
        {
            SuccessionSexes.MenFirst => law with { Sexes = SuccessionSexes.MenOnly },
            SuccessionSexes.MenOnly => law with { Sexes = SuccessionSexes.MenFirst },
            SuccessionSexes.WomenFirst => law with { Sexes = SuccessionSexes.WomenOnly },
            SuccessionSexes.WomenOnly => law with { Sexes = SuccessionSexes.WomenFirst },
            _ => null,
        };
    }

    private string ClaimBySex(bool stricter)
    {
        bool men = law.Sexes is SuccessionSexes.MenFirst or SuccessionSexes.MenOnly;
        if (stricter)
        {
            return men ? "if only men counted" : "if only women counted";
        }

        return men ? "if women counted too" : "if men counted too";
    }

    private void AddRival(List<(Character Person, string Claim)> rivals, Character? person, string claim)
    {
        if (person == null || person.Id == succession.Heir?.Id)
        {
            return;
        }

        int known = rivals.FindIndex(rival => rival.Person.Id == person.Id);
        if (known >= 0)
        {
            rivals[known] = (person, rivals[known].Claim + ", or " + claim);
            return;
        }

        rivals.Add((person, claim));
    }

    // Whether a descendant born in wedlock is alive, of either sex, even one whom the law leaves out.
    private bool HasDescendant()
    {
        SuccessionLaw everyone = law with { Rule = SuccessionRule.EldestChild, Sexes = SuccessionSexes.Alike };
        return BloodLine.Of(book, before, succession.Office.Id, everyone)
            .Exists(relative => relative.Up == 0 && LifeSpan.IsAliveAt(relative.Person, succession.Seat.At));
    }

    private Character? FirstUnder(SuccessionLaw other)
    {
        List<Character> line = NextHolder.LineOf(book, succession.Seat, other, new SeededRandom(1), leftOut);
        return line.Count == 0 ? null : line[0];
    }

    // The nearest relative in line who is fewer steps away than the heir, on the
    // same side of the family (both descendants, or both from the holder's parents...),
    // and not of the sex that comes second: the elder son's child against the second son.
    private Character? FindCloser()
    {
        Character? heir = succession.Heir;
        (int Up, int Down)? way = heir == null ? null : Kinship.NearestWay(book, before, heir);
        if (heir == null || way == null)
        {
            return null;
        }

        HashSet<string> inLine = new HashSet<string>(StringComparer.Ordinal);
        foreach (Character person in succession.Line)
        {
            inLine.Add(person.Id);
        }

        foreach (BloodRelative relative in BloodLine.Of(book, before, succession.Office.Id, law with { Rule = SuccessionRule.ClosestRelative }))
        {
            if (relative.Up + relative.Down >= way.Value.Up + way.Value.Down)
            {
                return null;  // the list goes from the nearest to the furthest
            }

            if (relative.Up == way.Value.Up && inLine.Contains(relative.Person.Id)
                && BloodLine.SexPlace(law, relative.Person.Sex) <= BloodLine.SexPlace(law, heir.Sex))
            {
                return relative.Person;
            }
        }

        return null;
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
        List<Character> line = NextHolder.LineOf(otherwise, succession.Seat, law, new SeededRandom(1), leftOut);
        return line.Count > 0 && line[0].Id == other.Id;
    }
}
