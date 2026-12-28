// LinkFinder.cs
//
// WHAT: lists the ways to link two people. It works in three steps:
//   1. ideas: every pair of relatives and every recipe that the years allow
//      (LinkIdeas.cs);
//   2. trial: each idea is really made once, in memory (LinkMaker.cs), and
//      those that fail are dropped, as well as those that come to the same as another
//      (the new parents of Robert, who are also Hugh's, are the new parents of Hugh);
//   3. order: the kinds one after the other; in each kind, the closest link first, then the one with
//      the fewest new people.
//
// HOW MANY: at most MostOfAKind of each kind. Two large families could give hundreds of weddings
// between cousins; the closest ones say more.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>Finds the ways to link two people (see the file header).</summary>
public sealed class LinkFinder
{
    /// <summary>How many ways of each kind are listed at most.</summary>
    public const int MostOfAKind = 10;

    private readonly LinkRequest request;
    private readonly LinkMaker maker;
    private readonly CharacterBook book;
    private readonly FamilyCircle first;
    private readonly FamilyCircle second;
    private readonly CancellationToken stop;

    private LinkFinder(LinkRequest request, CancellationToken stop)
    {
        this.request = request;
        this.stop = stop;
        maker = new LinkMaker(request with { Seed = LinkMaker.SearchSeed }, stop);
        book = maker.Families;
        first = new FamilyCircle(book, request.FirstId);
        second = new FamilyCircle(book, request.SecondId);
    }

    /// <summary>Why no link can be looked for between two people, or null when it can.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="firstId">One of them, or null.</param>
    /// <param name="secondId">The other one, or null.</param>
    /// <returns>A whole sentence, or null.</returns>
    public static string? ProblemWith(CharacterBook book, string? firstId, string? secondId)
    {
        ArgumentNullException.ThrowIfNull(book);
        Character? one = book.Find(firstId);
        Character? other = book.Find(secondId);
        if (one == null || other == null)
        {
            return "Choose two people.";
        }

        if (one.Id == other.Id)
        {
            return "Choose two different people.";
        }

        Character? undated = one.Birth.Number == null ? one : other.Birth.Number == null ? other : null;
        return undated == null ? null : book.ShortNameOf(undated) + " has no year of birth: give them one first.";
    }

    /// <summary>Finds them.</summary>
    /// <param name="request">The two people, who have a year of birth (see ProblemWith), and how people live. Its seed changes nothing.</param>
    /// <param name="stop">Stops the work when the user changes the choices meanwhile.</param>
    /// <returns>How they are linked today, and the ways to link them.</returns>
    /// <exception cref="ArgumentException">When ProblemWith has something to say.</exception>
    /// <exception cref="OperationCanceledException">When stopped.</exception>
    public static LinksFound Find(LinkRequest request, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        string? problem = ProblemWith(request.Book, request.FirstId, request.SecondId);
        return problem == null ? new LinkFinder(request, stop).FindAll() : throw new ArgumentException(problem);
    }

    private LinksFound FindAll()
    {
        LinkIdeas ideas = new LinkIdeas(book, first, second, request.Settings.Numbers.Checked());
        List<LinkProposal> found = new List<LinkProposal>();
        HashSet<string> alreadyFound = new HashSet<string>(StringComparer.Ordinal);
        foreach (List<LinkIdea> group in ideas.All())
        {
            int kept = 0;
            foreach (LinkIdea idea in group)
            {
                stop.ThrowIfCancellationRequested();
                LinkMade? made = kept < MostOfAKind ? maker.Try(idea, null, LinkMaker.SearchAttempts) : null;
                if (made != null)
                {
                    if (alreadyFound.Add(WhatChanges(made)))
                    {
                        found.Add(ProposalOf(made, ideas));
                        kept++;
                    }
                }
            }
        }

        List<LinkProposal> ordered = found.OrderBy(one => one.Kind).ThenBy(one => one.Steps).ThenBy(one => one.NewPeople).ToList();
        List<LinkProposal> listed = ordered.Where((one, place) => ordered.Take(place).Count(before => before.Kind == one.Kind) < MostOfAKind).ToList();
        return new LinksFound(maker.Today, listed, ideas.WhyNoWedding);
    }

    private LinkProposal ProposalOf(LinkMade made, LinkIdeas ideas)
    {
        return new LinkProposal(made.Idea, KindOf(made), TitleOf(made), made.Link.Words, made.Link.Steps, made.Additions.People.Count, ideas.YearsOf(made.Idea));
    }

    // Two ideas that give the same words come to the same: who does what for a wedding, and for
    // parents, who receives which ones.
    private string WhatChanges(LinkMade made)
    {
        IReadOnlyList<ParentLink> links = made.Additions.Parents;
        if (links.Count == 0)
        {
            return made.Idea.ToString();
        }

        if (made.Idea.Recipe == LinkRecipe.NewAncestors)
        {
            string[] pair = { made.Idea.OneId, made.Idea.OtherId };
            Array.Sort(pair, StringComparer.Ordinal);
            return "new ancestors of " + pair[0] + " and " + pair[1] + ": " + made.Link.Steps + " steps";
        }

        IEnumerable<string> received = links
            .Select(link => link.ChildId + " from " + NameOrNew(link.FatherId) + " and " + NameOrNew(link.MotherId))
            .OrderBy(words => words, StringComparer.Ordinal);
        return string.Join(", ", received) + ": " + made.Link.Steps + " steps, " + made.Additions.People.Count + " new" + (KindOf(made) == FamilyLinkKind.Marriage ? ", wedding" : "");
    }

    private string NameOrNew(string? id)
    {
        return book.Find(id) == null ? "someone new" : id!;
    }

    private FamilyLinkKind KindOf(LinkMade made)
    {
        switch (made.Idea.Recipe)
        {
            case LinkRecipe.ChildTogether:
                return FamilyLinkKind.ChildTogether;
            case LinkRecipe.Adoption:
                return FamilyLinkKind.Adoption;
            case LinkRecipe.NewAncestors:
            case LinkRecipe.Parent:
            case LinkRecipe.Descendants:
                (int Up, int Down)? way = Kinship.NearestWay(made.Preview, made.Preview.Find(request.FirstId)!, made.Preview.Find(request.SecondId)!);
                return way is (0, _) or (_, 0) ? FamilyLinkKind.Descent : FamilyLinkKind.CommonAncestor;
            default:
                return FamilyLinkKind.Marriage;
        }
    }

    // What happens, in a few words.
    private string TitleOf(LinkMade made)
    {
        LinkIdea idea = made.Idea;
        string one = NameOf(idea.OneId);
        string other = NameOf(idea.OtherId);
        Sex otherSex = book.Find(idea.OtherId)!.Sex;
        switch (idea.Recipe)
        {
            case LinkRecipe.Wedding:
                return one + " marries " + other;
            case LinkRecipe.WeddingOfNewChild:
                return "A new " + (otherSex == Sex.Male ? "daughter" : "son") + " of " + one + " marries " + other;
            case LinkRecipe.WeddingOfNewSibling:
                return "A new " + (otherSex == Sex.Male ? "sister" : "brother") + " of " + one + " marries " + other;
            case LinkRecipe.WeddingOfNewChildren:
                return "New children of " + one + " and " + other + " marry";
            case LinkRecipe.ChildTogether:
                return one + " and " + other + " have a child without being married";
            case LinkRecipe.Parent:
                return other + " becomes a child of " + one + OtherParentOf(made);
            case LinkRecipe.Descendants:
                return other + " descends from " + one;
            case LinkRecipe.Adoption:
                return one + " adopts " + other;
            default:
                return TitleOfAncestors(made, one, other);
        }
    }

    // " and Edith" when the other parent is on the map and was not known to be one, else "".
    private string OtherParentOf(LinkMade made)
    {
        ParentLink link = made.Additions.Parents.First(one => one.ChildId == made.Idea.OtherId);
        string? otherId = made.Additions.Parents.Where(one => one.ChildId == link.ChildId)
            .SelectMany(one => new[] { one.FatherId, one.MotherId })
            .FirstOrDefault(id => id != null && id != made.Idea.OneId && book.Find(id) != null);
        return otherId == null ? "" : " and " + book.ShortNameOf(book.Find(otherId)!);
    }

    // "New grandparents of both Robert and Hugh", or "New parents of Robert, grandparents of Hugh".
    private static string TitleOfAncestors(LinkMade made, string one, string other)
    {
        Character first = made.Preview.Find(made.Idea.OneId)!;
        Character second = made.Preview.Find(made.Idea.OtherId)!;
        (int up, int down) = Kinship.NearestWay(made.Preview, first, second)!.Value;
        string aboveOne = BloodWords.Of(up, 0, Sex.Unknown) + "s";
        return up == down
            ? "New " + aboveOne + " of both " + one + " and " + other
            : "New " + aboveOne + " of " + one + ", who are " + BloodWords.Of(down, 0, Sex.Unknown) + "s of " + other;
    }

    private string NameOf(string id)
    {
        Relative? ofFirst = first.Find(id);
        Relative? ofSecond = second.Find(id);
        bool closerToFirst = ofFirst != null && (ofSecond == null || ofFirst.Steps <= ofSecond.Steps);
        return closerToFirst ? first.NameOf(ofFirst!) : second.NameOf(ofSecond!);
    }
}
