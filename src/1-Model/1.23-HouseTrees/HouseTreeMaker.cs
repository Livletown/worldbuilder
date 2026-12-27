// HouseTreeMaker.cs
//
// WHAT: makes the people of a tree of houses: first each house from its founder to
// its last head, the older houses first (a branch needs its parent); then the
// weddings between houses, in the order of time; last, the younger branches of the
// houses that should be full.
//
// WHY THE WEDDINGS COME AFTER THE HEADS: a bride may have to be made, as a
// younger child of a head; the line of the heads does not depend on her.
//
// ATTEMPTS: each house and each wedding is tried again with other random numbers when the
// people drawn do not allow it (Attempts.cs, subset 1.21).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.HouseTrees;

/// <summary>Makes the people of a tree of houses (see the file header).</summary>
public sealed class HouseTreeMaker
{
    private const string TooFew = "The people of the older houses do not allow it: another year, or another seed, may.";

    private readonly HouseTreeRequest request;
    private readonly HouseTreePlan plan;
    private readonly Dictionary<string, MadeHouse> made = new Dictionary<string, MadeHouse>(StringComparer.Ordinal);
    private LineWorld world;
    private int step;

    private HouseTreeMaker(HouseTreeRequest request, CancellationToken stop)
    {
        this.request = request;
        plan = request.Plan;
        List<string> people = new List<string>();
        foreach (HousePlan house in plan.Houses)
        {
            if (house.DynastyId != null)
            {
                people.AddRange(request.Book.MembersOf(house.DynastyId).ConvertAll(member => member.Id));
            }
        }

        LineSettings settings = request.Settings with { Numbers = request.Settings.Numbers.Checked() };
        world = new LineWorld(request.Book, SmallBook.Of(request.Book, people, null), settings, new SeededRandom(request.Seed)) { LastYear = plan.Until, Stop = stop };
    }

    /// <summary>Makes the tree.</summary>
    /// <param name="request">What is asked for. Rows with a problem (HouseCheck) are left out.</param>
    /// <param name="stop">Stops the work when the user changes the tree meanwhile.</param>
    /// <returns>The tree with its people.</returns>
    /// <exception cref="ArgumentException">When the whole tree is impossible.</exception>
    /// <exception cref="OperationCanceledException">When stopped.</exception>
    public static HouseTree Make(HouseTreeRequest request, CancellationToken stop = default)
    {
        string? problem = HouseCheck.Problem(request);
        if (problem != null)
        {
            throw new ArgumentException(problem);
        }

        return new HouseTreeMaker(request, stop).MakeAll(stop);
    }

    private HouseTree MakeAll(CancellationToken stop)
    {
        foreach (HousePlan house in plan.Houses.OrderBy(house => house.DynastyId == null ? house.From : double.NegativeInfinity))
        {
            made[house.Key] = house.DynastyId != null
                ? new MadeHouse(house.Key, house.DynastyId, new List<string>(), HouseCheck.Problem(request, house) ?? "")
                : MakeHouse(house, stop);
            if (EndsInTree(house) && made[house.Key].DynastyId is string dying)
            {
                world.DyingOut.Add(dying);
            }
        }

        Dictionary<WeddingPlan, MadeWedding> weddings = new Dictionary<WeddingPlan, MadeWedding>(ReferenceEqualityComparer.Instance);
        foreach (WeddingPlan wedding in plan.Weddings.OrderBy(wedding => wedding.Year))
        {
            weddings[wedding] = MakeWedding(wedding, stop);
        }

        foreach (HousePlan house in plan.Houses)
        {
            stop.ThrowIfCancellationRequested();
            string? dynasty = made[house.Key].DynastyId;
            if (house.Fullness == HouseFullness.Everyone && house.DynastyId == null && dynasty != null)
            {
                UseHouse(world, house);
                YoungerBranches.Make(world, dynasty, LastYear(house), EndsInTree(house));
            }
        }

        // A house already made may have given a wife to a younger one: she dies with her house too.
        foreach (HousePlan house in plan.Houses.Where(house => house.DynastyId == null && EndsInTree(house) && made[house.Key].DynastyId != null))
        {
            world.Book.MembersOf(made[house.Key].DynastyId!).ForEach(member => YoungerBranches.DieBefore(world, member.Id, LastYear(house)));
        }

        BookAdditions additions = world.AdditionsTo(request.Book);
        return new HouseTree(request.Seed, additions, additions.AddTo(request.Book), plan.Houses.Select(house => made[house.Key]).ToList(),
            plan.Weddings.Select(wedding => weddings[wedding]).ToList(), world.Notes);
    }

    private double LastYear(HousePlan house)
    {
        return Math.Min(house.Until ?? plan.Until, plan.Until);
    }

    private bool EndsInTree(HousePlan house)
    {
        return house.Until != null && house.Until <= plan.Until;
    }

    private void UseHouse(LineWorld used, HousePlan house)
    {
        used.Settings = used.Settings with
        {
            Around = house.Fullness == HouseFullness.HeadsOnly ? PeopleAround.Spouses : PeopleAround.SpousesAndChildren,
        };
    }

    // One house from its founder to its last head.
    private MadeHouse MakeHouse(HousePlan house, CancellationToken stop)
    {
        string? problem = HouseCheck.Problem(request, house);
        if (problem != null)
        {
            return new MadeHouse(house.Key, null, new List<string>(), problem);
        }

        return KeepBest(attempt => OneHouse(attempt, house), stop);
    }

    // What one attempt made, and the people as they are after it.
    private sealed record Attempt<T>(LineWorld World, T Made);

    // Tries a step several times; the people of the best attempt become those of the tree.
    private T KeepBest<T>(Func<LineWorld, T> make, CancellationToken stop)
    {
        step++;
        Attempt<T> best = Attempts.Best(request.Seed, step, seed =>
        {
            LineWorld copy = world.CopyFor(seed);
            return new Attempt<T>(copy, make(copy));
        }, attempt => attempt.World.Faults, stop);
        world = best.World;
        return best.Made;
    }

    private MadeHouse OneHouse(LineWorld attempt, HousePlan house)
    {
        UseHouse(attempt, house);
        (string? headId, double from, string? dynastyId) = Begin(attempt, house);
        if (headId == null || dynastyId == null)
        {
            attempt.AddFault(HeirMaking.Missed);
            return new MadeHouse(house.Key, null, new List<string>(), TooFew);
        }

        bool ends = EndsInTree(house);
        List<string> heads = new List<string> { headId };
        if (from < LastYear(house))
        {
            WalkOrder order = new WalkOrder(headId, from, LastYear(house), ends ? LineAim.NobodyLeft : LineAim.GrownUpHeir) 
            {
                LastHeadDies = ends,
                OnlyDynasty = dynastyId,
            };
            heads = LineWalker.Walk(attempt, order).ConvertAll(span => span.PersonId);
        }

        if (ends)
        {
            // Those who never could inherit, such as a child born out of wedlock, die out too.
            attempt.Book.MembersOf(dynastyId).ForEach(member => YoungerBranches.DieBefore(attempt, member.Id, LastYear(house)));
        }

        return new MadeHouse(house.Key, dynastyId, heads, attempt.Faults >= HeirMaking.Missed ? TooFew : "");
    }

    // The first head, from when they are the head, and the new dynasty; nulls when it cannot be done.
    private (string? HeadId, double From, string? DynastyId) Begin(LineWorld attempt, HousePlan house)
    {
        string? first = made.GetValueOrDefault(house.FirstParent ?? house.SecondParent ?? "")?.DynastyId;
        if (house.FirstParent == null && house.SecondParent == null)
        {
            string founder = Newcomers.Founder(attempt, house.From, house.Name, null);
            return (founder, house.From, attempt.Person(founder).LineageId);
        }

        if (first == null)
        {
            return (null, 0, null);
        }

        MadeHouse? other = made.GetValueOrDefault(house.SecondParent ?? "");
        if (other is { DynastyId: null })
        {
            return (null, 0, null);  // asked from two houses, one of which could not be made
        }

        Sex heir = attempt.Settings.PreferredSex ?? (attempt.Random.Chance(50) ? Sex.Male : Sex.Female);
        string? second = other?.DynastyId;
        if (second == null || second == first)
        {
            string? branch = HouseMembers.FindOrMake(attempt, first, heir, house.From, mustBeNew: true, null);
            return branch == null
                ? (null, 0, null)
                : (branch, house.From, HouseNames.Found(attempt, branch, house.Name, house.From, new[] { first }).Id);
        }

        return FromWedding(attempt, house, heir, first, second);
    }

    // A house of two: the couple marry in the year of the founding, and their children begin it.
    private (string? HeadId, double From, string? DynastyId) FromWedding(LineWorld attempt, HousePlan house, Sex heir, string first, string second)
    {
        Marriage? wedding = HouseWeddings.Marry(attempt, first, second, house.From);
        if (wedding == null)
        {
            return (null, 0, null);
        }

        DieWithTheirHouse(attempt, wedding.FirstId);
        DieWithTheirHouse(attempt, wedding.SecondId);
        Lineage lineage = HouseNames.Make(attempt, wedding.FirstId, house.Name, house.From, new[] { first, second });
        attempt.BecomesHead(wedding.FirstId);
        attempt.BecomesHead(wedding.SecondId);
        attempt.Settles(wedding.FirstId);
        HeadFamily couple = new HeadFamily(attempt, wedding.FirstId);
        couple.Make(null, mayHaveChildren: true);
        LineageSettings numbers = attempt.Settings.Numbers;
        BirthYears soon = new BirthYears(house.From + 1, Math.Min(house.From + (numbers.MarriageAgeMax - numbers.MarriageAgeMin), LastYear(house) - attempt.Settings.GrownUpAge));
        Character? child = couple.AddChild(heir, soon, house.From + attempt.Settings.GrownUpAge + numbers.MarriageAgeMax);
        foreach (Character own in attempt.Book.ChildrenOf(wedding.FirstId, adoptive: false))
        {
            attempt.Change(own with { LineageId = lineage.Id });
        }

        return child == null ? (null, 0, null) : (child.Id, child.Birth.Number!.Value + attempt.Settings.GrownUpAge, lineage.Id);
    }

    private MadeWedding MakeWedding(WeddingPlan wedding, CancellationToken stop)
    {
        string? problem = HouseCheck.Problem(request, wedding);
        string? first = made.GetValueOrDefault(wedding.FirstHouse)?.DynastyId;
        string? second = made.GetValueOrDefault(wedding.SecondHouse)?.DynastyId;
        if (problem != null || first == null || second == null)
        {
            return new MadeWedding(wedding, null, problem ?? "One of the houses could not be made.");
        }

        Marriage? marriage = KeepBest(attempt => OneWedding(attempt, wedding, first, second), stop);
        return new MadeWedding(wedding, marriage, marriage == null ? "Nobody of a marriage age could be found or made for this year." : "");
    }

    private Marriage? OneWedding(LineWorld attempt, WeddingPlan wedding, string first, string second)
    {
        Marriage? marriage = HouseWeddings.Marry(attempt, first, second, wedding.Year);
        if (marriage == null)
        {
            attempt.AddFault(HeirMaking.Missed);
            return null;
        }

        // Husband and wife die with their houses at the latest.
        DieWithTheirHouse(attempt, marriage.FirstId);
        DieWithTheirHouse(attempt, marriage.SecondId);
        string? husbands = attempt.Person(marriage.FirstId).LineageId;
        UseHouse(attempt, HouseCheck.Find(plan, husbands == first ? wedding.FirstHouse : wedding.SecondHouse)!);
        if (attempt.Settles(marriage.FirstId))
        {
            new HeadFamily(attempt, marriage.FirstId).Make(null, mayHaveChildren: true);
            List<Character> children = attempt.Book.ChildrenOf(marriage.FirstId, adoptive: false);
            children.AddRange(attempt.Book.ChildrenOf(marriage.FirstId, adoptive: true));
            children.ForEach(child => DieWithTheirHouse(attempt, child.Id));
        }

        return marriage;
    }

    private void DieWithTheirHouse(LineWorld attempt, string personId)
    {
        string? dynasty = attempt.Person(personId).LineageId;
        HousePlan? house = plan.Houses.FirstOrDefault(row => row.DynastyId == null && dynasty != null && made.GetValueOrDefault(row.Key)?.DynastyId == dynasty);
        if (house != null && EndsInTree(house))
        {
            YoungerBranches.DieBefore(attempt, personId, LastYear(house));
        }
    }
}
