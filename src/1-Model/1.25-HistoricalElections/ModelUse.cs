// ModelUse.cs
//
// WHAT: gives a country the offices of a model that the user chose: finds or adds the
// traits they need, writes their laws, and adds the parties of the model if asked.
// What the country had stays: its people, its parties, its other elections.
//
// A MODEL ON AN ELECTION THAT EXISTS is a reform: one more law, from a year on. The
// laws before it stay, so the history until that year does too.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>What the user takes from a model.</summary>
/// <param name="Model">The model.</param>
/// <param name="Offices">The offices taken, and what each becomes.</param>
/// <param name="Fits">The answer to each need (<see cref="ModelFit"/>); a need without an answer is left out.</param>
/// <param name="WithParties">True to add the parties of the model.</param>
/// <param name="From">The year from which the law of an existing election changes, and in which parties join an existing country.</param>
public sealed record ModelChoice(HistoricalModel Model, IReadOnlyList<(ModelOffice Office, OfficeTarget Target)> Offices, IReadOnlyDictionary<TraitRole, TraitFit> Fits, bool WithParties, double From);

/// <summary>Uses a model (see the file header).</summary>
public static partial class ModelUse
{
    /// <summary>The country with what was chosen.</summary>
    /// <param name="society">The country.</param>
    /// <param name="choice">What is taken from the model.</param>
    /// <param name="book">The provinces' values at the date shown.</param>
    /// <param name="numberId">The number attribute that counts the people, for a trait made from the map; or null.</param>
    /// <returns>The country; its new elections have no office yet when <see cref="OfficeTarget.IsNew"/>.</returns>
    public static Society Apply(Society society, ModelChoice choice, AttributeBook book, string? numberId)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(book);
        Dictionary<TraitRole, string> traitIds = new Dictionary<TraitRole, string>();
        HashSet<string> madeHere = new HashSet<string>(StringComparer.Ordinal);
        foreach (ModelTrait trait in choice.Model.Traits)
        {
            TraitFit? fit = choice.Fits.GetValueOrDefault(trait.Role);
            if (fit == null || fit.Kind == FitKind.LeftOut)
            {
                continue;
            }

            if (fit.Kind == FitKind.FromMap)
            {
                society = MapTraits.Added(book, society, fit.Source!, numberId);
            }
            else if (fit.Kind == FitKind.Added)
            {
                society = SocietyEditing.WithTrait(society, MakeTrait(trait, FreeName(trait.Name, choice.Model, new List<Trait>(society.Traits).ConvertAll(one => one.Name))));
                madeHere.Add(society.Traits[^1].Id);
            }

            traitIds[trait.Role] = fit.Kind == FitKind.Own ? fit.TraitId! : society.Traits[^1].Id;
        }

        society = choice.WithParties ? WithParties(society, choice, traitIds) : society;
        foreach (Trait trait in new List<Trait>(society.Traits).FindAll(one => madeHere.Contains(one.Id) && one.Id == traitIds.GetValueOrDefault(TraitRole.Region)))
        {
            society = HasTastes(society, trait) ? society : LocalTastes.In(society, trait.Id);
        }

        foreach ((ModelOffice office, OfficeTarget target) in choice.Offices)
        {
            society = WithOffice(society, choice, office, target, traitIds);
        }

        return society;
    }

    private static Society WithOffice(Society society, ModelChoice choice, ModelOffice office, OfficeTarget target, Dictionary<TraitRole, string> traitIds)
    {
        ElectionLaw law = ModelLaw.Make(society, choice.Model, office, traitIds);
        law = target.Seats > 0 ? law.ForSeats(target.Seats) : law;
        OfficeElection? existing = society.FindElection(target.ElectionId);
        if (existing != null)
        {
            // From the start, or before it: nothing of the old laws would be left to see.
            if (choice.From <= society.Start)
            {
                return SocietyEditing.WithElection(society, existing with { Laws = new List<ElectionLaw> { law } });
            }

            ElectionLaw? sameYear = new List<ElectionLaw>(existing.Laws).Find(one => one.From == choice.From);
            return SocietyEditing.WithElection(society, SocietyEditing.WithLaw(existing, sameYear, law with { From = choice.From }));
        }

        string name = target.IsNew ? FreeName(office.Name, choice.Model, new List<OfficeElection>(society.Elections).ConvertAll(one => one.Name)) : target.Name;
        bool someoneGoverns = new List<OfficeElection>(society.Elections).Exists(one => one.Governs);
        return SocietyEditing.WithElection(society, new OfficeElection(SocietyBook.NewId("el"), name)
        {
            OfficeId = target.OfficeId, Governs = office.Governs && !someoneGoverns, Laws = new List<ElectionLaw> { law },
        });
    }

    private static Trait MakeTrait(ModelTrait trait, string name)
    {
        List<TraitValue> values = new List<TraitValue>();
        NumberTable starts = NumberTable.Empty;
        foreach (ModelValue value in trait.Values)
        {
            TraitValue made = new TraitValue(SocietyBook.NewId("tv"), value.Name) { Colour = ElectionColours.At(values.Count) };
            values.Add(value.Years > 0 ? made with { Years = value.Years } : made);
            starts = starts.With(NumberTable.Key("", made.Id), value.Share);
        }

        return new Trait(SocietyBook.NewId("tr"), name) { Change = trait.Role == TraitRole.Age ? TraitChange.Ages : TraitChange.Never, Values = values, Starts = starts };
    }

    // "Senate", or "Senate (Brazil)" when there is a Senate already.
    private static string FreeName(string name, HistoricalModel model, List<string> taken)
    {
        string free = taken.Contains(name) ? name + " (" + model.Name + ")" : name;
        for (int number = 2; taken.Contains(free); number++)
        {
            free = name + " (" + model.Name + " " + number + ")";
        }

        return free;
    }
}
