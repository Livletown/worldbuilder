// KinMaker.cs
//
// WHAT: makes the relatives around some people of the map (KinRequest.cs).
//
// HOW, for each person: the husband or wife and the children first; then, for the
// relatives sideways, the parents are found or made (ParentMaker.cs), and the couple gets the
// children it lacks: the brothers and sisters. One generation higher, the same
// gives the uncles and aunts, whose own children are the cousins.
//
// WITHOUT A YEAR OF BIRTH nothing can be made around someone: a note names them.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.Relatives;

/// <summary>Makes relatives (see the file header).</summary>
public sealed class KinMaker
{
    private readonly KinRequest request;
    private readonly LineWorld world;

    private KinMaker(KinRequest request, CancellationToken stop)
    {
        this.request = request;
        LineSettings settings = request.Settings with { Numbers = request.Settings.Numbers.Checked(), Around = PeopleAround.SpousesAndChildren };
        world = new LineWorld(request.Book, SmallBook.Of(request.Book, request.PersonIds, null), settings, new SeededRandom(request.Seed)) { Stop = stop };
    }

    /// <summary>Makes them.</summary>
    /// <param name="request">What is asked for.</param>
    /// <param name="stop">Stops the work when the user changes the choices meanwhile.</param>
    /// <returns>The relatives.</returns>
    /// <exception cref="OperationCanceledException">When stopped.</exception>
    public static KinResult Make(KinRequest request, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        KinMaker maker = new KinMaker(request, stop);
        foreach (string id in request.PersonIds)
        {
            stop.ThrowIfCancellationRequested();
            Character? person = request.Book.Find(id);
            if (person?.Birth.Number != null)
            {
                maker.MakeAround(id);
            }
            else if (person != null)
            {
                maker.world.AddNote(maker.world.Book.ShortNameOf(person) + " has no year of birth: give them one first.");
            }
        }

        BookAdditions additions = maker.world.AdditionsTo(request.Book);
        return new KinResult(request.Seed, additions, additions.AddTo(request.Book), maker.world.Notes);
    }

    private bool Wants(KinKinds kind)
    {
        return (request.Kinds & kind) != 0;
    }

    private void MakeAround(string id)
    {
        if (Wants(KinKinds.Spouse) || Wants(KinKinds.Children))
        {
            MakeOwnFamily(id, Wants(KinKinds.Children));
        }

        bool unclesToo = Wants(KinKinds.UnclesAndAunts) || Wants(KinKinds.Cousins);
        if (!Wants(KinKinds.Siblings) && !unclesToo)
        {
            return;
        }

        ParentMaker parents = new ParentMaker(world);
        (string? father, string? mother) = parents.Of(id);
        if (Wants(KinKinds.Siblings))
        {
            FillCouple(father, mother, atLeast: 2);
        }

        foreach ((KinSide side, string? parent) in new[] { (KinSide.Father, father), (KinSide.Mother, mother) })
        {
            if (unclesToo && parent != null && (request.Side == KinSide.Both || request.Side == side))
            {
                MakeSide(parents, parent);
            }
        }
    }

    // A parent's brothers and sisters, and their children when cousins are wanted.
    private void MakeSide(ParentMaker parents, string parent)
    {
        (string? grandfather, string? grandmother) = parents.Of(parent);
        FillCouple(grandfather, grandmother, atLeast: 2);
        if (!Wants(KinKinds.Cousins))
        {
            return;
        }

        foreach (Character uncle in world.Book.SiblingsOf(parent))
        {
            bool alreadyParent = world.Book.ChildrenOf(uncle.Id, adoptive: false).Count > 0;
            if (uncle.Birth.Number != null && !alreadyParent && world.Random.Chance(world.Settings.Numbers.MarryPercent))
            {
                MakeOwnFamily(uncle.Id, withChildren: true);
            }
        }
    }

    // A husband or wife when there is none, and the children the couple lacks.
    private void MakeOwnFamily(string id, bool withChildren)
    {
        Character person = world.Person(id);
        double grownUp = person.Birth.Number!.Value + world.Settings.Numbers.MarriageAgeMin;
        if (person.Death.Number <= grownUp)
        {
            return;  // died a child
        }

        string? partner = new HeadFamily(world, id).SpouseId();
        if (partner == null)
        {
            world.AddNote(world.Book.ShortNameOf(person) + " has no husband or wife with whom children are possible: check the years of birth, death and marriage.");
        }
        else if (withChildren)
        {
            FillCouple(id, partner, atLeast: 1);
        }
    }

    // Gives a couple as many children as the numbers say, those it has included.
    private void FillCouple(string? one, string? other, int atLeast)
    {
        if (one == null || other == null)
        {
            return;
        }

        LineageSettings numbers = world.Settings.Numbers;
        int wanted = Math.Max(Math.Min(atLeast, Math.Max(numbers.ChildrenMax, 1)), world.Random.Between(numbers.ChildrenMin, numbers.ChildrenMax));
        int has = world.Book.ChildrenOf(one, adoptive: false).Count(child => child.FatherId == other || child.MotherId == other);
        if (wanted > has)
        {
            new HeadFamily(world, one).AddChildrenWith(other, wanted - has);
        }
    }
}
