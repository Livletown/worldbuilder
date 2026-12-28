// ModelTree.cs
//
// WHAT: sorts the models into a tree: groups, the models in them, their offices.
// The groups follow ONE question at a time, chosen by the user: when, where, who
// votes, or how the votes count.
//
// WHY A MODEL CAN BE IN TWO GROUPS: the last two questions are about an office, not
// about a country. In Athens the council was drawn by lot and the generals were
// elected, so Athens is in both groups, each time with the office that belongs there.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>The question that makes the groups.</summary>
public enum ModelOrder
{
    /// <summary>When it was.</summary>
    Era,

    /// <summary>Where it was.</summary>
    Place,

    /// <summary>Who votes.</summary>
    Voters,

    /// <summary>How the votes count.</summary>
    Counting,
}

/// <summary>A model in a group, with its offices that belong there.</summary>
/// <param name="Model">The model.</param>
/// <param name="Offices">The offices.</param>
public sealed record ModelEntry(HistoricalModel Model, IReadOnlyList<ModelOffice> Offices);

/// <summary>A group of the tree.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Entries">The models in it.</param>
public sealed record ModelGroup(string Name, IReadOnlyList<ModelEntry> Entries);

/// <summary>Sorts the models (see the file header).</summary>
public static class ModelTree
{
    private static readonly string[] EraNames = { "Ancient world", "Middle Ages (500 to 1500)", "Early modern (1500 to 1815)", "19th century (1815 to 1914)", "20th century (1914 to 1990)", "Today" };
    private static readonly string[] PlaceNames = { "Europe", "Americas", "Asia", "Africa", "Oceania" };
    private static readonly string[] VoterNames = { "A few electors", "By birth or status", "By wealth", "All men", "All adults" };

    // In the order of the enum VotingSystem.
    private static readonly string[] CountingNames =
    {
        "In proportion", "In proportion, with a bonus", "Districts, one round", "Districts, two rounds", "One winner, one round", "One winner, two rounds", "Region by region, first takes all", "Electors", "Drawn by lot",
    };

    /// <summary>The name of an era.</summary>
    /// <param name="era">The era.</param>
    /// <returns>The name.</returns>
    public static string NameOf(HistoricalEra era)
    {
        return EraNames[(int)era];
    }

    /// <summary>The name of a place.</summary>
    /// <param name="place">The place.</param>
    /// <returns>The name.</returns>
    public static string NameOf(HistoricalPlace place)
    {
        return PlaceNames[(int)place];
    }

    /// <summary>The groups, without the empty ones.</summary>
    /// <param name="order">The question that makes them.</param>
    /// <param name="search">Words that a model must all have in its names, its text or its parties; "" for every model.</param>
    /// <returns>The groups.</returns>
    public static List<ModelGroup> By(ModelOrder order, string search)
    {
        ArgumentNullException.ThrowIfNull(search);
        string[] names = order switch
        {
            ModelOrder.Era => EraNames,
            ModelOrder.Place => PlaceNames,
            ModelOrder.Voters => VoterNames,
            _ => CountingNames,
        };
        List<ModelGroup> groups = new List<ModelGroup>();
        for (int i = 0; i < names.Length; i++)
        {
            List<ModelEntry> entries = new List<ModelEntry>();
            foreach (HistoricalModel model in HistoricalModels.All)
            {
                List<ModelOffice> offices = new List<ModelOffice>(model.Offices).FindAll(office => GroupOf(order, model, office) == i);
                if (offices.Count > 0 && Has(model, search))
                {
                    entries.Add(new ModelEntry(model, offices));
                }
            }

            if (entries.Count > 0)
            {
                groups.Add(new ModelGroup(names[i], entries));
            }
        }

        return groups;
    }

    private static int GroupOf(ModelOrder order, HistoricalModel model, ModelOffice office)
    {
        return order switch
        {
            ModelOrder.Era => (int)model.Era,
            ModelOrder.Place => (int)model.Place,
            ModelOrder.Voters => (int)office.Franchise,
            _ => (int)office.System,
        };
    }

    private static bool Has(HistoricalModel model, string search)
    {
        List<string> texts = new List<string> { model.Name, model.Years, model.Summary, NameOf(model.Era), NameOf(model.Place) };
        foreach (ModelOffice office in model.Offices)
        {
            texts.Add(office.Name + " " + CountingNames[(int)office.System] + " " + VoterNames[(int)office.Franchise]);
        }

        foreach (ModelParty party in model.Parties)
        {
            texts.Add(party.Name);
        }

        string all = string.Join(" ", texts);
        return Array.TrueForAll(search.Split(' ', StringSplitOptions.RemoveEmptyEntries), word => all.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
}
