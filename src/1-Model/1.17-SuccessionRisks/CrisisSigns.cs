// CrisisSigns.cs
//
// WHAT: the warnings of the group "succession crisis" that can be seen before
// anyone takes the office: no heir, a child, a distant relative, two equal
// claims, and rivals.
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
    private readonly CheckChoices choices;
    private readonly IReadOnlySet<string> leftOut;
    private readonly Character before;

    /// <summary>Prepares the search for one succession.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="succession">The succession.</param>
    /// <param name="choices">The law and the age of majority.</param>
    /// <param name="leftOut">The IDs of those who cannot take the seat (they hold another one of the same office).</param>
    public CrisisSigns(CharacterBook book, Succession succession, CheckChoices choices, IReadOnlySet<string> leftOut)
    {
        this.book = book;
        this.succession = succession;
        this.choices = choices;
        this.leftOut = leftOut;
        before = succession.Seat.Before;
    }

    /// <summary>The warnings about the heir alone, without the rivals.</summary>
    /// <returns>A new list, the most serious first.</returns>
    public List<SuccessionWarning> OfHeir()
    {
        List<SuccessionWarning> warnings = new List<SuccessionWarning>();
        Character? heir = succession.Heir;
        if (heir == null)
        {
            bool noDynasty = choices.Law.FollowsDynasty && before.LineageId == null;
            warnings.Add(new SuccessionWarning(WarningKind.NoHeir, noDynasty
                ? book.WholeNameOf(before) + " belongs to no dynasty."
                : "Nobody alive can inherit from " + book.WholeNameOf(before) + "."));
            return warnings;
        }

        string name = book.WholeNameOf(heir);
        double? age = LifeSpan.AgeAt(heir, succession.Seat.At);
        if (age < choices.AgeOfMajority)
        {
            warnings.Add(new SuccessionWarning(WarningKind.ChildHeir, name + " is aged " + CharacterDate.NumberText(Math.Floor(age.Value)) + "."));
        }

        (int Up, int Down)? way = choices.Law.FollowsBlood ? Kinship.NearestWay(book, before, heir) : null;
        if (way != null && way.Value.Up > 0 && way.Value.Up + way.Value.Down >= DistantSteps)
        {
            warnings.Add(new SuccessionWarning(WarningKind.DistantHeir, name + " is only a " + KinWords.Of(book, heir, before) + "."));
        }

        Character? equal = FindEqual(heir);
        if (equal != null)
        {
            bool sameYear = heir.Birth.Number != null && equal.Birth.Number != null;
            warnings.Add(new SuccessionWarning(WarningKind.EqualClaim, name + " and " + book.WholeNameOf(equal)
                + (sameYear ? " were born in the same year." : ": nobody knows who is the elder.")));
        }

        return warnings;
    }

    /// <summary>Those who would inherit under a neighbouring law (see the file header).</summary>
    /// <returns>A new list: each rival once, with their claim in words, such as "as the closest relative".</returns>
    public List<(Character Person, string Claim)> Rivals()
    {
        List<(Character Person, string Claim)> rivals = new List<(Character Person, string Claim)>();
        SuccessionLaw law = choices.Law;
        SuccessionLaw? otherSexes = WithOtherSexes(law);
        if (otherSexes != null)
        {
            Character? first = FirstUnder(otherSexes);
            bool stricter = otherSexes.Sexes is SuccessionSexes.MenOnly or SuccessionSexes.WomenOnly;
            AddRival(rivals, first, first == null ? "" : ClaimBySex(law, stricter));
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
    private static SuccessionLaw? WithOtherSexes(SuccessionLaw law)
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

    private static string ClaimBySex(SuccessionLaw law, bool stricter)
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
        SuccessionLaw everyone = choices.Law with { Rule = SuccessionRule.EldestChild, Sexes = SuccessionSexes.Alike };
        return BloodLine.Of(book, before, succession.Office.Id, everyone)
            .Exists(relative => relative.Up == 0 && LifeSpan.IsAliveAt(relative.Person, succession.Seat.At));
    }

    private Character? FirstUnder(SuccessionLaw law)
    {
        List<Character> line = NextHolder.LineOf(book, succession.Seat, law, new SeededRandom(1), leftOut);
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

        foreach (BloodRelative relative in BloodLine.Of(book, before, succession.Office.Id, choices.Law with { Rule = SuccessionRule.ClosestRelative }))
        {
            if (relative.Up + relative.Down >= way.Value.Up + way.Value.Down)
            {
                return null;  // the list goes from the nearest to the furthest
            }

            if (relative.Up == way.Value.Up && inLine.Contains(relative.Person.Id)
                && BloodLine.SexPlace(choices.Law, relative.Person.Sex) <= BloodLine.SexPlace(choices.Law, heir.Sex))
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
        double tried = choices.Law.Rule == SuccessionRule.YoungestChild ? around + 0.5 : around - 0.5;
        CharacterBook otherwise = book.WithChanged(other with { Birth = new CharacterDate(tried, "") });
        List<Character> line = NextHolder.LineOf(otherwise, succession.Seat, choices.Law, new SeededRandom(1), leftOut);
        return line.Count > 0 && line[0].Id == other.Id;
    }
}
