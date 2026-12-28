// HistoricalChoice.cs
//
// WHAT: for the tests, the choices that the app proposes first for a model: the first
// answer to each need, the first office for each office.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.HistoricalElections;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>First choices for a model (see the file header).</summary>
internal static class HistoricalChoice
{
    /// <summary>The first choices.</summary>
    /// <param name="model">The model.</param>
    /// <param name="society">The country.</param>
    /// <param name="book">The attributes of the map.</param>
    /// <param name="characters">The offices of the map.</param>
    /// <param name="withParties">Whether to take the parties too.</param>
    /// <param name="isNew">Whether the country is being made.</param>
    /// <returns>The choice.</returns>
    public static ModelChoice First(HistoricalModel model, Society society, AttributeBook book, CharacterBook characters, bool withParties, bool isNew)
    {
        List<(ModelOffice Office, OfficeTarget Target)> offices = new List<(ModelOffice Office, OfficeTarget Target)>();
        List<string> taken = new List<string>();
        foreach (ModelOffice office in model.Offices)
        {
            List<OfficeTarget> targets = ModelOffices.Targets(office, society, characters);
            OfficeTarget target = targets[ModelOffices.FirstChoice(office, targets, characters, taken)];
            taken.Add(target.OfficeId ?? "");
            offices.Add((office, target));
        }

        Dictionary<TraitRole, TraitFit> fits = ModelFit.Needs(model, model.Offices, withParties).ToDictionary(need => need.Trait.Role, need => ModelFit.Answers(need, society, book, isNew)[0]);
        return new ModelChoice(model, offices, fits, withParties, society.Start);
    }
}
