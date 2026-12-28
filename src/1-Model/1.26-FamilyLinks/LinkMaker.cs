// LinkMaker.cs
//
// WHAT: makes one idea of a link: the weddings, the people missing, the parents who were
// not known. How each kind is made is in LinkBuilder.cs and LinkBuilderAncestors.cs.
//
// ATTEMPTS, as in 1.21 (Attempts.cs): some draws lead nowhere (a daughter born too late to
// marry). Each attempt starts from a fresh copy of the people with other random numbers; the
// first one that works is kept.
//
// WHAT IS CHECKED AT THE END, whatever the kind (IsSound):
//   - the two people are linked, and closer than they were. A new ancestor is compared with the
//     ancestors they shared, a wedding with every link: two brothers-in-law may become cousins;
//   - no husband and wife become close kin (Kinship.cs: brother and sister, uncle and niece...), and nobody
//     new marries such a relative;
//   - a person of the map who receives parents belongs to the dynasty that their parents'
//     dynasties give, or to a younger branch of it, or to none: the project owner
//     decided that children follow the law of their dynasty, without exceptions.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>Makes a link between two people (see the file header).</summary>
public sealed class LinkMaker
{
    /// <summary>The seed with which the list is made: always the same, so that the list is too.</summary>
    internal const long SearchSeed = 1;

    /// <summary>How many times each idea is tried for the list.</summary>
    internal const int SearchAttempts = 12;

    private const int MostAttempts = 40;

    private readonly LinkRequest request;
    private readonly LineWorld start;
    private readonly KnownLink? today;
    private readonly KnownLink? todayByBlood;

    /// <summary>Prepares the people; the same maker can then try many ideas.</summary>
    /// <param name="request">The two people and how people live.</param>
    /// <param name="stop">Stops the work.</param>
    internal LinkMaker(LinkRequest request, CancellationToken stop)
    {
        this.request = request;
        LineSettings settings = request.Settings with { Numbers = request.Settings.Numbers.Checked(), Around = PeopleAround.Spouses };
        CharacterBook families = SmallBook.Of(request.Book, new[] { request.FirstId, request.SecondId }, null);
        start = new LineWorld(request.Book, families, settings, new SeededRandom(request.Seed)) { Stop = stop };
        today = KnownLink.Between(families, request.FirstId, request.SecondId);
        todayByBlood = KnownLink.Between(families, request.FirstId, request.SecondId, bloodOnly: true);
    }

    /// <summary>The two families, before anything is made.</summary>
    internal CharacterBook Families
    {
        get { return start.Book; }
    }

    /// <summary>How the two people are linked on the map, or null.</summary>
    internal KnownLink? Today
    {
        get { return today; }
    }

    /// <summary>Makes an idea.</summary>
    /// <param name="request">The two people and how people live.</param>
    /// <param name="idea">The idea.</param>
    /// <param name="year">The year of the wedding or of the birth, or null to let the app choose.</param>
    /// <param name="stop">Stops the work when the user changes the choices meanwhile.</param>
    /// <returns>What was made, or null when it cannot be made in this year.</returns>
    /// <exception cref="OperationCanceledException">When stopped.</exception>
    public static LinkMade? Make(LinkRequest request, LinkIdea idea, double? year = null, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(idea);

        // When the seed of the user leads nowhere, the one of the list does: the idea was tried with it.
        return new LinkMaker(request, stop).Try(idea, year, MostAttempts)
            ?? new LinkMaker(request with { Seed = SearchSeed }, stop).Try(idea, year, SearchAttempts);
    }

    /// <summary>Tries an idea some times.</summary>
    /// <param name="idea">The idea.</param>
    /// <param name="year">The year chosen, or null.</param>
    /// <param name="attempts">How many times at most.</param>
    /// <returns>What was made, or null when no attempt worked.</returns>
    internal LinkMade? Try(LinkIdea idea, double? year, int attempts)
    {
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            start.Stop.ThrowIfCancellationRequested();
            LineWorld world = start.CopyFor(unchecked((request.Seed * 1000003) + attempt));
            bool byBlood = IsByBlood(idea.Recipe);
            KnownLink? link = Build(world, idea, year) ? KnownLink.Between(world.Book, request.FirstId, request.SecondId, start.Book, byBlood) : null;
            if (link != null && IsCloser(link, byBlood ? todayByBlood : today) && IsSound(world))
            {
                BookAdditions additions = world.AdditionsTo(request.Book);
                if (idea.Recipe == LinkRecipe.Adoption)
                {
                    additions = additions with { Adoptions = new[] { new AdoptionLink(idea.OtherId, idea.OneId) } };
                }

                return new LinkMade(idea, additions, additions.AddTo(request.Book), link, world.Notes)
                {
                    Sentence = KnownLink.Between(world.Book, request.FirstId, request.SecondId, null, byBlood)!.Words + ".",
                };
            }
        }

        return null;
    }

    private static bool Build(LineWorld world, LinkIdea idea, double? year)
    {
        try
        {
            return new LinkBuilder(world, year).Build(idea);
        }
        catch (ArgumentException)
        {
            return false;  // the rules of the book refuse it: someone would be their own ancestor, for example
        }
    }

    // Whether the idea makes them relatives, by descent or adoption, rather than relatives by a wedding.
    private static bool IsByBlood(LinkRecipe recipe)
    {
        return recipe is LinkRecipe.Parent or LinkRecipe.Descendants or LinkRecipe.NewAncestors or LinkRecipe.Adoption;
    }

    // Closer than before; or as close, when the link of before had ended by a divorce.
    private static bool IsCloser(KnownLink link, KnownLink? before)
    {
        return before == null || link.Steps < before.Steps || (link.Steps == before.Steps && before.HasEnded && !link.HasEnded);
    }

    private bool IsSound(LineWorld world)
    {
        if (CouplesCheck.MakesKinOfACouple(start.Book, world.Book))
        {
            return false;
        }

        foreach (Character before in start.Book.Characters)
        {
            Character after = world.Person(before.Id);
            bool newParent = after.FatherId != before.FatherId || after.MotherId != before.MotherId;
            if (newParent && !DynastyFits(world.Book, after))
            {
                return false;
            }
        }

        return true;
    }

    // See the file header.
    private static bool DynastyFits(CharacterBook book, Character child)
    {
        string? byLaw = LineageInheritance.LineageOfChild(book, child.FatherId, child.MotherId, child.Birth.Number);
        if (byLaw == null || child.LineageId == null || byLaw == child.LineageId)
        {
            return true;
        }

        Queue<string> elders = new Queue<string>(book.FindLineage(child.LineageId)!.ParentIds());
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        while (elders.Count > 0)
        {
            string elder = elders.Dequeue();
            if (elder == byLaw)
            {
                return true;
            }

            if (seen.Add(elder) && book.FindLineage(elder) is Lineage found)
            {
                found.ParentIds().ForEach(elders.Enqueue);
            }
        }

        return false;
    }
}
