// HeadFamily.cs
//
// WHAT: makes the family around one head: a husband or wife, their children,
// and, when an heir of a fitting age is needed, one more child born in the right years.
//
// THE COUPLE: the first husband or wife on the map who could have had a child
// at the right time; else a new one, if the head has none. A head who was
// married on the map and has no fitting spouse gets a new one only when the
// earlier ones are dead by then.
//
// THE WEDDING IS TIMED FOR THE HEIR: a king who needs a son of six in 1120
// marries early enough, but not so early that his wife is too old in 1114.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>The years between which a child must be born.</summary>
/// <param name="First">The first year.</param>
/// <param name="Last">The last year.</param>
internal sealed record BirthYears(double First, double Last);

/// <summary>Makes the family of one head (see the file header).</summary>
internal sealed class HeadFamily
{
    private readonly LineWorld world;
    private readonly LineageSettings numbers;
    private readonly string headId;

    /// <summary>Prepares the family of a head whose year of death is decided.</summary>
    /// <param name="world">The people.</param>
    /// <param name="headId">The head.</param>
    public HeadFamily(LineWorld world, string headId)
    {
        this.world = world;
        this.headId = headId;
        numbers = world.Settings.Numbers;
    }

    private Character Head
    {
        get { return world.Person(headId); }
    }

    private bool HeadIsMother
    {
        get { return Head.Sex == Sex.Female; }
    }

    /// <summary>The first and last years in which this head can have a child at all.</summary>
    /// <returns>The years; First is after Last when there are none.</returns>
    public BirthYears ChildYears()
    {
        double birth = world.BirthOf(headId);
        double last = Head.Death.Number ?? (birth + numbers.LifespanMax);
        if (HeadIsMother)
        {
            last = Math.Min(last, birth + numbers.LastChildAge);
        }

        return new BirthYears(birth + numbers.MarriageAgeMin + 1, last);
    }

    /// <summary>
    /// Makes the husband or wife (unless "nobody around" is chosen) and the children.
    /// </summary>
    /// <param name="heirYears">When a needed heir should be born, or null when none is needed.</param>
    /// <param name="mayHaveChildren">False for a head who leaves nobody: then no child is drawn.</param>
    public void Make(BirthYears? heirYears, bool mayHaveChildren)
    {
        if (world.Settings.Around == PeopleAround.Nobody)
        {
            return;
        }

        ParentPair? pair = PairOnTheMap(null) ?? NewPair(heirYears);
        bool everyChild = world.Settings.Around == PeopleAround.SpousesAndChildren;
        if (pair != null && everyChild && mayHaveChildren && world.MayChange(OtherOf(pair).Id))
        {
            MakeChildren(pair);
        }
    }

    /// <summary>Makes one child with a chosen sex, born in given years and alive at a given number.</summary>
    /// <param name="sex">The sex, or null for either.</param>
    /// <param name="years">When the child is born.</param>
    /// <param name="aliveAt">The child lives at least some years longer than this.</param>
    /// <returns>The child, or null when this head can have none in these years.</returns>
    public Character? AddChild(Sex? sex, BirthYears years, double aliveAt)
    {
        BirthYears possible = ChildYears();
        BirthYears wanted = new BirthYears(Math.Max(years.First, possible.First), Math.Min(years.Last, possible.Last));
        if (Math.Ceiling(wanted.First) > Math.Floor(wanted.Last))
        {
            return null;
        }

        ParentPair? pair = PairOnTheMap(wanted);
        if (pair == null && world.Settings.Around != PeopleAround.Nobody)
        {
            pair = NewPair(wanted);
        }

        if (pair != null)
        {
            BirthYears together = YearsOf(pair);
            wanted = new BirthYears(Math.Max(wanted.First, together.First), Math.Min(wanted.Last, together.Last));
        }
        else if (world.Settings.Around != PeopleAround.Nobody && world.MayChange(headId))
        {
            return null;
        }

        if (Math.Ceiling(wanted.First) > Math.Floor(wanted.Last))
        {
            return null;
        }

        double birth = FreeYear(wanted);
        Character child = MakeOne(pair, sex, birth, aliveAt);
        world.Add(new[] { child });
        return child;
    }

    /// <summary>The husband or wife with whom this person can have children; made when there is none.</summary>
    /// <returns>Their ID, or null when nobody is possible.</returns>
    public string? SpouseId()
    {
        ParentPair? pair = PairOnTheMap(null) ?? NewPair(null);
        return pair == null ? null : OtherOf(pair).Id;
    }

    /// <summary>
    /// Makes children with a given partner, as the numbers give them (some die young), in years where the couple has no child yet.
    /// </summary>
    /// <param name="partnerId">The other parent, who has a year of birth.</param>
    /// <param name="count">How many; fewer when the years are full.</param>
    /// <returns>The new children.</returns>
    public List<Character> AddChildrenWith(string partnerId, int count)
    {
        ParentPair pair = PairOf(world.Person(partnerId));
        BirthYears years = YearsOf(pair);
        HashSet<int> taken = new HashSet<int>();
        foreach (Character parent in new[] { pair.Father, pair.Mother })
        {
            foreach (Character child in world.Book.ChildrenOf(parent.Id, adoptive: false))
            {
                taken.Add((int)Math.Floor(child.Birth.Number ?? double.MinValue));
            }
        }

        List<int> free = new List<int>();
        for (int year = (int)Math.Ceiling(years.First); year <= Math.Min(years.Last, world.LastYear); year++)
        {
            if (!taken.Contains(year))
            {
                free.Add(year);
            }
        }

        List<Character> children = new List<Character>();
        for (int i = 0; i < count && free.Count > 0; i++)
        {
            int drawn = world.Random.NextBelow(free.Count);
            children.Add(world.Maker.MakeChild(world.Book, pair, HeadIsMother, free[drawn]));
            free.RemoveAt(drawn);
        }

        world.Add(children);
        return children;
    }

    private Character OtherOf(ParentPair pair)
    {
        return pair.Father.Id == headId ? pair.Mother : pair.Father;
    }

    // One child whose sex and lifespan are decided; the rest comes from PersonMaker.
    private Character MakeOne(ParentPair? pair, Sex? sex, double birth, double aliveAt)
    {
        Sex chosen = sex ?? (world.Random.Chance(50) ? Sex.Male : Sex.Female);
        double shortest = Math.Max(numbers.LifespanMin, aliveAt - birth + world.Settings.FewYears + 1);
        double life = world.Random.Between((int)Math.Ceiling(shortest), Math.Max((int)Math.Ceiling(shortest), numbers.LifespanMax));
        string? fatherId = pair?.Father.Id ?? (HeadIsMother ? null : headId);
        string? motherId = pair?.Mother.Id ?? (HeadIsMother ? headId : null);
        return world.Maker.MakeDecidedChild(world.Book, fatherId, motherId, chosen, birth, birth + life);
    }

    // The year of birth: early in the years wanted, and not the year of a brother or sister when possible.
    private double FreeYear(BirthYears years)
    {
        int first = (int)Math.Ceiling(years.First);
        int last = Math.Min((int)Math.Floor(years.Last), first + (numbers.MarriageAgeMax - numbers.MarriageAgeMin));
        int drawn = world.Random.Between(first, last);
        List<Character> children = world.Book.ChildrenOf(headId, adoptive: false);
        for (int i = 0; i <= last - first; i++)
        {
            int year = first + ((drawn - first + i) % (last - first + 1));
            if (!children.Exists(child => child.Birth.Number != null && Math.Abs(child.Birth.Number.Value - year) < 1))
            {
                return year;
            }
        }

        return drawn;
    }

    // A marriage of the book in which a child can be born (in the years given, when some are).
    private ParentPair? PairOnTheMap(BirthYears? years)
    {
        foreach (Marriage marriage in world.Book.MarriagesOf(headId))
        {
            Character? spouse = world.Book.Find(marriage.OtherThan(headId));
            if (spouse?.Birth.Number == null || (spouse.Sex != Sex.Unknown && spouse.Sex == Head.Sex))
            {
                continue;
            }

            ParentPair pair = PairOf(spouse);
            BirthYears together = YearsOf(pair);
            double first = Math.Max(together.First, years?.First ?? together.First);
            double last = Math.Min(together.Last, years?.Last ?? together.Last);
            if (Math.Ceiling(first) <= Math.Floor(last))
            {
                return pair;
            }
        }

        return null;
    }

    // A new husband or wife, or null when the head is still married then or dies too young.
    private ParentPair? NewPair(BirthYears? childYears)
    {
        double birth = world.BirthOf(headId);
        double earliest = birth + numbers.MarriageAgeMin;
        double death = Head.Death.Number ?? (birth + numbers.LifespanMax);
        double married = birth + world.Random.Between(numbers.MarriageAgeMin, numbers.MarriageAgeMax);
        if (childYears != null)
        {
            married = Math.Min(married, childYears.Last - 1);
            if (!HeadIsMother)
            {
                // A wife is at most MarriageAgeMax at the wedding: later than this, she can still have the child.
                married = Math.Max(married, childYears.First - (numbers.LastChildAge - numbers.MarriageAgeMax));
            }
        }

        married = Math.Max(married, earliest);
        foreach (Marriage before in world.Book.MarriagesOf(headId))
        {
            Character? spouse = world.Book.Find(before.OtherThan(headId));
            double? over = before.Divorced.Number ?? spouse?.Death.Number;
            if (over == null)
            {
                return null;  // still married, as far as the map says
            }

            married = Math.Max(married, over.Value + 1);
        }

        if (married >= death || married > world.LastYear || (childYears != null && married >= childYears.Last))
        {
            return null;
        }

        Sex sex = HeadIsMother ? Sex.Male : Sex.Female;
        Character made = world.Maker.MakeGrownUp(world.Book, sex, married, null, MapSpouses.ValuesAt(world.Book, Head, null, married));
        if (childYears != null && made.Death.Number <= childYears.Last)
        {
            made = made with { Death = new CharacterDate(childYears.Last + world.Settings.FewYears, "") };  // alive for the child needed
        }

        world.Add(new[] { made }, PersonMaker.MakeMarriage(Head, made, married));
        return PairOf(made);
    }

    private ParentPair PairOf(Character spouse)
    {
        Character father = HeadIsMother ? spouse : Head;
        Character mother = HeadIsMother ? Head : spouse;
        return new ParentPair(father, LastYearOf(father), mother, mother.Birth.Number!.Value, LastYearOf(mother));
    }

    private double LastYearOf(Character person)
    {
        return person.Death.Number ?? (person.Birth.Number!.Value + numbers.LifespanMax);
    }

    // From the wedding to the mother's last child, or to the first death.
    private BirthYears YearsOf(ParentPair pair)
    {
        Marriage? marriage = world.Book.MarriagesOf(headId).Find(one => one.Joins(OtherOf(pair).Id));
        double youngest = Math.Max(pair.MotherBirth, pair.Father.Birth.Number!.Value) + numbers.MarriageAgeMin;
        double first = Math.Max(youngest, marriage?.Married.Number ?? youngest) + 1;
        double last = Math.Min(pair.MotherBirth + numbers.LastChildAge, Math.Min(pair.MotherDeath, pair.FatherDeath));
        return new BirthYears(first, Math.Min(last, marriage?.Divorced.Number ?? last));
    }

    // The children the numbers give, one after another; adopted children and children out of wedlock included.
    private void MakeChildren(ParentPair pair)
    {
        int count = world.Random.Between(numbers.ChildrenMin, numbers.ChildrenMax);
        double birth = YearsOf(pair).First - 1;

        // Added all at once: every change of the book checks everyone in it again.
        List<Character> children = new List<Character>();
        for (int i = 0; i < count; i++)
        {
            birth += Math.Max(1, world.Random.Between(numbers.YearsBetweenChildrenMin, numbers.YearsBetweenChildrenMax));
            if (birth > world.LastYear || world.Maker.TooLateForChild(pair, birth))
            {
                break;
            }

            children.Add(world.Maker.MakeChild(world.Book, pair, HeadIsMother, birth));
        }

        world.Add(children);
    }
}
