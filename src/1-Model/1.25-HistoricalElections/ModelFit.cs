// ModelFit.cs
//
// WHAT: what the offices of a model need from the people ("regions", "nobles and the
// others", "an age"), and what a country can answer: a trait it has, one that the map
// can give it (its substates), or the trait of the model itself.
//
// WHY THE COUNTRY'S OWN TRAIT COMES FIRST (the project owner's request): a user who has
// drawn forty states wants a senate of THEIR states, not of those of history.
//
// WHY A TRAIT OF THE SAME KIND IS NOT ALWAYS ENOUGH: "only nobles vote" needs a value
// named Nobles. When the country's own estates have other names, the model's trait is
// proposed first, and the country's own one second.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Where the answer to a need comes from.</summary>
public enum FitKind
{
    /// <summary>A trait that the country has.</summary>
    Own,

    /// <summary>A trait that the map gives.</summary>
    FromMap,

    /// <summary>The trait of the model, added to the country.</summary>
    Added,

    /// <summary>Nothing: the model does without it.</summary>
    LeftOut,
}

/// <summary>One thing the model needs from the people.</summary>
/// <param name="Trait">The trait, as the model has it.</param>
/// <param name="ForSeats">Its values each elect their own seats.</param>
/// <param name="ForVoters">It says who can vote, or who can be elected.</param>
public sealed record ModelNeed(ModelTrait Trait, bool ForSeats, bool ForVoters);

/// <summary>One answer to a need.</summary>
/// <param name="Kind">Where it comes from.</param>
/// <param name="TraitId">For <see cref="FitKind.Own"/>: the trait of the country.</param>
/// <param name="Source">For <see cref="FitKind.FromMap"/>: what the map makes it from.</param>
/// <param name="Name">The name of the trait.</param>
public sealed record TraitFit(FitKind Kind, string? TraitId, TraitSource? Source, string Name);

/// <summary>Finds what a model needs in a country (see the file header).</summary>
public static class ModelFit
{
    /// <summary>What some offices and parties of a model need.</summary>
    /// <param name="model">The model.</param>
    /// <param name="offices">The offices taken.</param>
    /// <param name="withParties">True when its parties are taken too: then what they are liked for counts.</param>
    /// <returns>The needs, in the order of the model's traits.</returns>
    public static List<ModelNeed> Needs(HistoricalModel model, IReadOnlyList<ModelOffice> offices, bool withParties)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(offices);
        List<ModelNeed> needs = new List<ModelNeed>();
        foreach (ModelTrait trait in model.Traits)
        {
            bool forSeats = false;
            bool forVoters = false;
            foreach (ModelOffice office in offices)
            {
                forSeats = forSeats || office.SeatsBy == trait.Role;
                forVoters = forVoters || (trait.Role == TraitRole.Age && (office.VotingAge > 0 || office.SittingAge > 0))
                    || new List<ModelCondition>(office.Voters).Exists(one => one.Role == trait.Role)
                    || (office.Sitters != null && new List<ModelCondition>(office.Sitters).Exists(one => one.Role == trait.Role));
            }

            if (forSeats || forVoters || (withParties && IsLikedFor(model, trait)))
            {
                needs.Add(new ModelNeed(trait, forSeats, forVoters));
            }
        }

        return needs;
    }

    /// <summary>What can answer a need, the best answer first.</summary>
    /// <param name="need">The need.</param>
    /// <param name="society">The country.</param>
    /// <param name="book">The provinces' values at the date shown.</param>
    /// <param name="isNew">True for a country that is being made: a trait of the model does then not change a history the user knows.</param>
    /// <returns>The answers; the last one is to do without.</returns>
    public static List<TraitFit> Answers(ModelNeed need, Society society, AttributeBook book, bool isNew)
    {
        ArgumentNullException.ThrowIfNull(need);
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(book);
        List<TraitFit> good = new List<TraitFit>();
        List<TraitFit> others = new List<TraitFit>();
        foreach (Trait trait in society.Traits)
        {
            TraitFit fit = new TraitFit(FitKind.Own, trait.Id, null, trait.Name);
            bool isAge = trait.Change == TraitChange.Ages;
            if (isAge != (need.Trait.Role == TraitRole.Age) || trait.Values.Count == 0)
            {
                continue;
            }

            if (isAge || IsGood(need, trait, book))
            {
                good.Add(fit);
            }
            else if (!need.ForVoters || HasSome(trait, need.Trait))
            {
                others.Add(fit);  // without one name in common, the condition would mean nothing: everybody would vote
            }
        }

        AddFromMap(need, society, book, good);
        TraitFit added = new TraitFit(FitKind.Added, null, null, need.Trait.Name);
        TraitFit leftOut = new TraitFit(FitKind.LeftOut, null, null, "");

        // What only colours the opinion is not worth a change of the people the user has made, nor foreign regions on their map.
        bool isOnlyForLikings = !need.ForSeats && !need.ForVoters;
        bool isLeftOutFirst = isOnlyForLikings && (!isNew || (need.Trait.Role == TraitRole.Region && society.StateId != null));
        List<TraitFit> answers = new List<TraitFit>(good);
        if (isLeftOutFirst)
        {
            answers.Add(leftOut);
        }

        bool hasAges = need.Trait.Role == TraitRole.Age && good.Count > 0;
        if (!hasAges)
        {
            answers.Add(added);  // a country has one trait of ages at most
        }

        if (!isOnlyForLikings)
        {
            answers.AddRange(others);  // the user may know that "Blood" are the estates of their country
        }

        if (!isLeftOutFirst)
        {
            answers.Add(leftOut);
        }

        return answers;
    }

    /// <summary>Whether a trait has values with some names, whatever their capitals.</summary>
    /// <param name="trait">The trait.</param>
    /// <param name="names">The names.</param>
    /// <returns>True when none is missing.</returns>
    internal static bool HasAll(Trait trait, IEnumerable<string> names)
    {
        return new List<string>(names).TrueForAll(name => ValueNamed(trait, name) != null);
    }

    /// <summary>A value of a trait by its name, whatever its capitals; "Male" and "Men" are the same.</summary>
    /// <param name="trait">The trait.</param>
    /// <param name="name">The name.</param>
    /// <returns>The value, or null.</returns>
    internal static TraitValue? ValueNamed(Trait trait, string name)
    {
        return new List<TraitValue>(trait.Values).Find(value => string.Equals(UsualWord(value.Name), UsualWord(name), StringComparison.OrdinalIgnoreCase));
    }

    private static string UsualWord(string name)
    {
        return name.ToUpperInvariant() switch
        {
            "MALE" or "MALES" or "MAN" => ModelParts.Men,
            "FEMALE" or "FEMALES" or "WOMAN" => ModelParts.Women,
            _ => name,
        };
    }

    private static bool HasSome(Trait trait, ModelTrait model)
    {
        return new List<ModelValue>(model.Values).Exists(value => ValueNamed(trait, value.Name) != null);
    }

    private static bool IsLikedFor(HistoricalModel model, ModelTrait trait)
    {
        foreach (ModelParty party in model.Parties)
        {
            foreach ((string value, double _) in party.Likings)
            {
                if (new List<ModelValue>(trait.Values).Exists(one => one.Name == value))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The same values; or, when nobody's right to vote hangs on their names, a trait of the same kind.
    private static bool IsGood(ModelNeed need, Trait trait, AttributeBook book)
    {
        if (HasAll(trait, new List<ModelValue>(need.Trait.Values).ConvertAll(value => value.Name)))
        {
            return true;
        }

        bool isRegion = need.Trait.Role == TraitRole.Region && Substates.IsOfSubstates(book, trait);
        return need.ForSeats && !need.ForVoters && (isRegion || IsOfKind(need.Trait.Role, trait.Name));
    }

    private static void AddFromMap(ModelNeed need, Society society, AttributeBook book, List<TraitFit> good)
    {
        if (!need.ForSeats || need.ForVoters || society.StateId == null)
        {
            return;
        }

        List<TraitFit> found = new List<TraitFit>();
        foreach (TraitSource source in MapTraits.Free(book, society))
        {
            bool isSubstates = source.UnderStateId != null;
            if (isSubstates ? need.Trait.Role == TraitRole.Region : IsOfKind(need.Trait.Role, source.Name))
            {
                found.Add(new TraitFit(FitKind.FromMap, null, source, source.Name));
            }
        }

        // The substates come before a trait that is only called "Region": they are what the user has drawn.
        bool hasSubstates = Substates.TraitIn(book, society) != null;
        good.InsertRange(hasSubstates || need.Trait.Role != TraitRole.Region ? good.Count : 0, found);
    }

    // From its name: "Religion", "Faiths of the realm".
    private static bool IsOfKind(TraitRole role, string name)
    {
        string[] words = role switch
        {
            TraitRole.Region => new[] { "region", "province", "substate", "county", "canton", "district", "place", "tribe" },
            TraitRole.Estate => new[] { "estate", "order", "caste", "rank", "nobility" },
            TraitRole.Wealth => new[] { "wealth", "class", "income", "work", "land", "tax" },
            TraitRole.Religion => new[] { "relig", "faith", "church", "belief", "community" },
            TraitRole.Origin => new[] { "origin", "cultur", "ethni", "people", "langu", "species", "race" },
            TraitRole.Status => new[] { "status", "rank", "citizen", "function" },
            _ => new[] { "sex", "gender" },
        };
        return Array.Exists(words, word => name.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
}
