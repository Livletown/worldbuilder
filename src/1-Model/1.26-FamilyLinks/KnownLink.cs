// KnownLink.cs
//
// WHAT: how two people are linked by the family tree: the shortest way from one
// to the other, over parents, children and weddings, and the sentence that says it:
//   "Hugh is the brother of Ada, the wife of Robert".
//
// HOW: a breadth-first search (in any book on algorithms: first everyone one step away,
// then two steps, and so on), so the first way found is the shortest. It is done twice:
// once over blood relatives only (up to an ancestor, then down), once over everything. When both
// ways are as short, blood wins.
//
// NEW PEOPLE have no name in the sentence: "Godiva is the mother of the husband of Wenna". The
// proposals of LinkFinder then stay true when other people are drawn.
//
// THE SENTENCE cuts the way into pieces: each wedding is a piece, and each blood
// relation (some steps up, then some steps down) is one too.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>How two people are linked (see the file header).</summary>
/// <param name="PathIds">Everyone on the way, from the first person to the second, both included.</param>
/// <param name="Words">The sentence, without a full stop.</param>
/// <param name="ByBlood">True when no wedding is on the way.</param>
public sealed record KnownLink(IReadOnlyList<string> PathIds, string Words, bool ByBlood)
{
    private enum Move
    {
        Up,
        Down,
        Wedding,
    }

    // One step of the way: to whom, how, and from which step.
    private sealed record Step(string Id, Move Move, bool Adoptive, Step? From);

    /// <summary>How many steps the way has.</summary>
    public int Steps
    {
        get { return PathIds.Count - 1; }
    }

    /// <summary>Finds the shortest way.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="firstId">The person the way starts at.</param>
    /// <param name="secondId">The person it leads to, whom the sentence is about.</param>
    /// <param name="map">Only the people of this book are called by their name; null for everybody.</param>
    /// <returns>The link, or null when they have none.</returns>
    public static KnownLink? Between(CharacterBook book, string firstId, string secondId, CharacterBook? map = null)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (firstId == secondId || book.Find(firstId) == null || book.Find(secondId) == null)
        {
            return null;
        }

        List<Step>? byBlood = Search(book, firstId, secondId, bloodOnly: true);
        List<Step>? any = Search(book, firstId, secondId, bloodOnly: false);
        List<Step>? way = byBlood != null && byBlood.Count <= any!.Count ? byBlood : any;
        if (way == null)
        {
            return null;
        }

        List<string> path = new List<string> { firstId };
        path.AddRange(way.ConvertAll(step => step.Id));
        return new KnownLink(path, InWords(book, firstId, way, map ?? book), !way.Exists(step => step.Move == Move.Wedding));
    }

    // The steps in order, or null. For blood, someone reached by going down is another place than
    // the same person reached by going up: from there one may no longer go up.
    private static List<Step>? Search(CharacterBook book, string firstId, string secondId, bool bloodOnly)
    {
        HashSet<(string Id, bool WentDown)> seen = new HashSet<(string Id, bool WentDown)> { (firstId, false) };
        Queue<Step> toVisit = new Queue<Step>();
        toVisit.Enqueue(new Step(firstId, Move.Up, false, null));
        while (toVisit.Count > 0)
        {
            Step at = toVisit.Dequeue();
            if (at.Id == secondId)
            {
                return StepsTo(at);
            }

            bool wentDown = bloodOnly && at.From != null && at.Move == Move.Down;
            foreach (Step next in NextSteps(book, at, mayGoUp: !wentDown, weddings: !bloodOnly))
            {
                if (seen.Add((next.Id, bloodOnly && next.Move == Move.Down)))
                {
                    toVisit.Enqueue(next);
                }
            }
        }

        return null;
    }

    private static List<Step> NextSteps(CharacterBook book, Step at, bool mayGoUp, bool weddings)
    {
        List<Step> next = new List<Step>();
        Character person = book.Find(at.Id)!;
        if (mayGoUp)
        {
            foreach (string parent in person.AllParentIds())
            {
                next.Add(new Step(parent, Move.Up, person.AdoptiveParentIds.Contains(parent), at));
            }
        }

        if (weddings)
        {
            foreach (Marriage marriage in book.MarriagesOf(at.Id))
            {
                next.Add(new Step(marriage.OtherThan(at.Id), Move.Wedding, false, at));
            }
        }

        foreach (bool adoptive in new[] { false, true })
        {
            foreach (Character child in book.ChildrenOf(at.Id, adoptive))
            {
                next.Add(new Step(child.Id, Move.Down, adoptive, at));
            }
        }

        return next;
    }

    private static List<Step> StepsTo(Step last)
    {
        List<Step> steps = new List<Step>();
        for (Step? step = last; step?.From != null; step = step.From)
        {
            steps.Insert(0, step);
        }

        return steps;
    }

    // The pieces of the way, then the sentence from the last person back to the first.
    private static string InWords(CharacterBook book, string firstId, List<Step> way, CharacterBook map)
    {
        List<(string FromId, string Word)> pieces = new List<(string FromId, string Word)>();
        string from = firstId;
        int at = 0;
        while (at < way.Count)
        {
            int up = 0;
            int down = 0;
            int begin = at;
            while (at < way.Count && way[at].Move == Move.Up)
            {
                (up, at) = (up + 1, at + 1);
            }

            while (at < way.Count && way[at].Move == Move.Down)
            {
                (down, at) = (down + 1, at + 1);
            }

            if (up + down == 0)
            {
                at++;
                pieces.Add((from, BloodWords.BySex(book.Find(way[begin].Id)!.Sex, "husband", "wife", "spouse")));
            }
            else
            {
                bool adopted = way.GetRange(begin, at - begin).Exists(step => step.Adoptive);
                pieces.Add((from, (adopted ? "adoptive " : "") + BloodWords.Of(up, down, book.Find(way[at - 1].Id)!.Sex)));
            }

            from = way[at - 1].Id;
        }

        StringBuilder words = new StringBuilder(NameOf(book, way[^1].Id)).Append(" is");
        bool named = false;
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            words.Append(named ? ", the " : " the ").Append(pieces[i].Word).Append(" of");
            named = map.Find(pieces[i].FromId) != null;
            words.Append(named ? " " + NameOf(book, pieces[i].FromId) : "");
        }

        return words.ToString();
    }

    private static string NameOf(CharacterBook book, string id)
    {
        return book.ShortNameOf(book.Find(id)!);
    }
}
