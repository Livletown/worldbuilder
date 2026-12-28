// ModelLaw.cs
//
// WHAT: writes the law of an office of a model with the traits of a country: who can
// vote as blocks, how many seats each region has.
//
// AGES: "from 30 on" must also work in a country whose ages are Children, Adults and
// Elders. A value counts when the middle of its years is old enough; when none is,
// the nearest one does, because an election needs voters.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Writes laws (see the file header).</summary>
internal static class ModelLaw
{
    private const double Oldest = 1000;  // no end

    /// <summary>The law.</summary>
    /// <param name="society">The country, with all its traits.</param>
    /// <param name="model">The model.</param>
    /// <param name="office">The office of the model.</param>
    /// <param name="traitIds">The trait of the country for each trait of the model; those left out are missing.</param>
    /// <returns>The law, from the start.</returns>
    public static ElectionLaw Make(Society society, HistoricalModel model, ModelOffice office, IReadOnlyDictionary<TraitRole, string> traitIds)
    {
        Trait? regions = office.SeatsBy is TraitRole role ? society.FindTrait(traitIds.GetValueOrDefault(role)) : null;
        int modelRegions = office.SeatsBy is TraitRole other ? model.FindTrait(other)!.Values.Count : 1;
        int seats = office.Seats > 0 ? office.Seats : Math.Min(ElectionLaw.MostSeats, office.SeatsEach * (regions?.Values.Count ?? modelRegions));
        ElectionLaw law = new ElectionLaw
        {
            TermYears = office.Term, System = regions == null ? WithoutRegions(office.System) : office.System, Seats = Math.Max(1, seats), Threshold = office.Threshold,
            Parts = office.Parts, Compulsory = office.Compulsory, WhoVotes = Rule(society, model, office.VotingAge, office.Voters, traitIds),
        };
        if (office.SittingAge > 0 || office.Sitters != null)
        {
            law = law with { WhoCanSit = Rule(society, model, office.SittingAge > 0 ? office.SittingAge : office.VotingAge, office.Sitters ?? office.Voters, traitIds) };
        }

        law = office.Bonus > 0 ? law with { Bonus = office.Bonus } : law;
        if (regions == null)
        {
            return law.ForSeats(law.Seats);
        }

        law = law with { SeatsByTrait = regions.Id, Sharing = office.Sharing, SeatsForEach = office.ForEach, ElectorCount = office.Electors > 0 ? office.Electors : regions.Values.Count };
        return office.Sharing == SeatSharing.Chosen ? WithNumbers(law, office, regions) : law.ForSeats(law.Seats);
    }

    /// <summary>The IDs of the values of a trait that stand for some values of the model.</summary>
    /// <param name="trait">The trait of the country.</param>
    /// <param name="model">The same trait in the model.</param>
    /// <param name="names">The names of the values in the model.</param>
    /// <returns>The IDs; empty when the trait has no such value.</returns>
    public static List<string> ValuesNamed(Trait trait, ModelTrait model, IEnumerable<string> names)
    {
        List<string> ids = new List<string>();
        foreach (string name in names)
        {
            if (model.Role == TraitRole.Age && trait.Change == TraitChange.Ages)
            {
                (double from, double until) = YearsOf(model, name);
                ids.AddRange(AgesBetween(trait, from, until));
            }
            else if (ModelFit.ValueNamed(trait, name) is TraitValue value)
            {
                ids.Add(value.Id);
            }
        }

        return ids;
    }

    /// <summary>The ages of a country between two years of life.</summary>
    /// <param name="ages">The trait.</param>
    /// <param name="from">The first year.</param>
    /// <param name="until">The year after the last one.</param>
    /// <returns>The IDs of the values whose middle is between them; the nearest one when none is.</returns>
    public static List<string> AgesBetween(Trait ages, double from, double until)
    {
        List<string> ids = new List<string>();
        string? nearest = null;
        double smallest = double.MaxValue;
        double age = 0;
        foreach (TraitValue value in ages.Values)
        {
            double middle = age + (value.Years / 2);
            if (middle >= from && middle < until)
            {
                ids.Add(value.Id);
            }

            double distance = middle < from ? from - middle : Math.Abs(middle - until);
            if (distance < smallest)
            {
                smallest = distance;
                nearest = value.Id;
            }

            age += value.Years;
        }

        return ids.Count > 0 || nearest == null ? ids : new List<string> { nearest };
    }

    // "First takes all" region by region, or electors, mean nothing without regions.
    private static VotingSystem WithoutRegions(VotingSystem system)
    {
        return system switch
        {
            VotingSystem.RegionsFirst => VotingSystem.Proportional,
            VotingSystem.Electors => VotingSystem.OneWinnerOneRound,
            _ => system,
        };
    }

    // The numbers of the model, when the country has the same values; else in proportion to its people.
    private static ElectionLaw WithNumbers(ElectionLaw law, ModelOffice office, Trait regions)
    {
        NumberTable numbers = NumberTable.Empty;
        if (!ModelFit.HasAll(regions, new List<(string Value, int Seats)>(office.SeatsOf).ConvertAll(one => one.Value)))
        {
            return law with { Sharing = SeatSharing.ByPeople };
        }

        foreach ((string value, int seats) in office.SeatsOf)
        {
            numbers = numbers.With(ModelFit.ValueNamed(regions, value)!.Id, seats);
        }

        return law with { SeatsOf = numbers };
    }

    // An age and some conditions, all of them needed.
    private static RuleGroup Rule(Society society, HistoricalModel model, int age, IReadOnlyList<ModelCondition> conditions, IReadOnlyDictionary<TraitRole, string> traitIds)
    {
        List<VoterRule> blocks = new List<VoterRule>();
        if (age > 0 && society.FindTrait(traitIds.GetValueOrDefault(TraitRole.Age)) is Trait ages)
        {
            AddBlock(blocks, ages, AgesBetween(ages, age, Oldest));
        }

        foreach (ModelCondition condition in conditions)
        {
            if (society.FindTrait(traitIds.GetValueOrDefault(condition.Role)) is Trait trait)
            {
                AddBlock(blocks, trait, ValuesNamed(trait, model.FindTrait(condition.Role)!, condition.Values));
            }
        }

        return blocks.Count == 0 ? RuleGroup.Everybody : new RuleGroup(RuleGroupKind.All, blocks);
    }

    // Said the shorter way: "is not Children" rather than "is Adults or Elders". Without any value, there is no condition.
    private static void AddBlock(List<VoterRule> blocks, Trait trait, List<string> valueIds)
    {
        if (valueIds.Count == 0 || valueIds.Count == trait.Values.Count)
        {
            return;
        }

        List<string> others = new List<TraitValue>(trait.Values).ConvertAll(value => value.Id).FindAll(id => !valueIds.Contains(id));
        bool isShorter = others.Count < valueIds.Count;
        blocks.Add(new RuleIs(trait.Id, isShorter ? others : valueIds, isShorter));
    }

    private static (double From, double Until) YearsOf(ModelTrait ages, string name)
    {
        double age = 0;
        foreach (ModelValue value in ages.Values)
        {
            if (value.Name == name)
            {
                return (age, value == ages.Values[^1] ? Oldest : age + value.Years);
            }

            age += value.Years;
        }

        return (0, Oldest);
    }
}
