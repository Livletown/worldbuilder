// KnownLink.cs
//
// WHAT: how two people are linked by the family tree: the shortest way from one
// to the other, over parents, children and weddings, and the sentence that says it:
//   "Hugh is the brother of Ada, the wife of Robert".
//
// HOW: a breadth-first search (in any book on algorithms: first everyone one step away,
// then two steps, and so on), so the first way found is the shortest. It is done twice:
// once over blood relatives only (up to an ancestor, then down), once over everything. When both
// ways are as short, blood wins. Adoptions count as blood here, and are said: "the adoptive son".
//
// A DIVORCE is said too: "the former wife". Such a link may be made again by a second wedding (HasEnded).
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
/// <param name="HasEnded">True when a wedding on the way ended by a divorce.</param>
public sealed record KnownLink(IReadOnlyList<string> PathIds, string Words, bool HasEnded)
{
    private enum Move
    {
        Up,
        Down,
        Wedding,
    }

    // One step of the way: to whom, how, and from which step. "Adoptive" for parents and children, "Divorced" for weddings.
    private sealed record Step(string Id, Move Move, bool Adoptive, bool Divorced, Step? From);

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
    /// <param name="bloodOnly">True to look only at ancestors and their descendants, not at weddings.</param>
    /// <returns>The link, or null when they have none.</returns>
    public static KnownLink? Between(CharacterBook book, string firstId, string secondId, CharacterBook? map = null, bool bloodOnly = false)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (firstId == secondId || book.Find(firstId) == null || book.Find(secondId) == null)
        {
            return null;
        }

        List<Step>? byBlood = Search(book, firstId, secondId, bloodOnly: true);
        List<Step>? any = bloodOnly ? byBlood : Search(book, firstId, secondId, bloodOnly: false);
        List<Step>? way = byBlood != null && byBlood.Count <= any!.Count ? byBlood : any;
        if (way == null)
        {
            return null;
        }

        List<string> path = new List<string> { firstId };
        path.AddRange(way.ConvertAll(step => step.Id));
        return new KnownLink(path, InWords(book, firstId, way, map ?? book), way.Exists(step => step.Divorced));
    }

    /// <summary>What a relative is to somebody, in one word or two.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="ofId">The person.</param>
    /// <param name="relativeId">A blood relative of theirs, or one by adoption.</param>
    /// <returns>Example: "sister", "adoptive father"; "" when they are not related.</returns>
    internal static string RelativeWord(CharacterBook book, string ofId, string relativeId)
    {
        List<Step>? way = ofId == relativeId ? null : Search(book, ofId, relativeId, bloodOnly: true);
        return way == null ? "" : PiecesOf(book, ofId, way)[0].Word;
    }

    // The steps in order, or null. For blood, someone reached by going down is another place than
    // the same person reached by going up: from there one may no longer go up.
    private static List<Step>? Search(CharacterBook book, string firstId, string secondId, bool bloodOnly)
    {
        HashSet<(string Id, bool WentDown)> seen = new HashSet<(string Id, bool WentDown)> { (firstId, false) };
        Queue<Step> toVisit = new Queue<Step>();
        toVisit.Enqueue(new Step(firstId, Move.Up, false, false, null));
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
                next.Add(new Step(parent, Move.Up, person.AdoptiveParentIds.Contains(parent), false, at));
            }
        }

        if (weddings)
        {
            // The same two may marry again after a divorce: they are divorced only when every marriage ended so.
            foreach (IGrouping<string, Marriage> withOne in book.MarriagesOf(at.Id).GroupBy(marriage => marriage.OtherThan(at.Id)))
            {
                next.Add(new Step(withOne.Key, Move.Wedding, false, withOne.All(marriage => !marriage.Divorced.IsUnknown), at));
            }
        }

        foreach (bool adoptive in new[] { false, true })
        {
            foreach (Character child in book.ChildrenOf(at.Id, adoptive))
            {
                next.Add(new Step(child.Id, Move.Down, adoptive, false, at));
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

    // Each wedding is a piece, and each blood relation too: whom it starts from, and what the next person is to them.
    private static List<(string FromId, string Word)> PiecesOf(CharacterBook book, string firstId, List<Step> way)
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
                pieces.Add((from, (way[begin].Divorced ? "former " : "") + BloodWords.BySex(book.Find(way[begin].Id)!.Sex, "husband", "wife", "spouse")));
            }
            else
            {
                bool adopted = way.GetRange(begin, at - begin).Exists(step => step.Adoptive);
                pieces.Add((from, (adopted ? "adoptive " : "") + BloodWords.Of(up, down, book.Find(way[at - 1].Id)!.Sex)));
            }

            from = way[at - 1].Id;
        }

        return pieces;
    }

    // The sentence, from the last person back to the first.
    private static string InWords(CharacterBook book, string firstId, List<Step> way, CharacterBook map)
    {
        List<(string FromId, string Word)> pieces = PiecesOf(book, firstId, way);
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
