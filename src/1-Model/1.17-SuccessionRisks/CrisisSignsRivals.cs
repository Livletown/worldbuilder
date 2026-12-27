// CrisisSignsRivals.cs
//
// WHAT: the part of CrisisSigns ("partial class") that finds the rivals of the
// lawful heir.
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

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Finds those with a rival claim (see the file header).</summary>
internal sealed partial class CrisisSigns
{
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
            .Exists(relative => relative.Up == 0 && LifeSpan.IsAliveAt(relative.Person, succession.LineAt));
    }

    private Character? FirstUnder(SuccessionLaw other)
    {
        List<Character> line = NextHolder.LineOf(book, succession.SeatOfLine, other, new SeededRandom(1), leftOut);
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
}
