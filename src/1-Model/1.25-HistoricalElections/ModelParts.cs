// ModelParts.cs
//
// WHAT: small helpers that let the files Models...cs be read like a description:
// "regions named so, men and women, ages cut at 30".
//
// THE AGES: what share of the people is younger than 30 depends on how long people
// live and how many children they have. Two rough tables are enough here: one for
// the countries of the past and the young ones of today, one for the old ones of
// today. Between two lines of a table, the share is on the straight line.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Helpers to write models (see the file header).</summary>
internal static class ModelParts
{
    /// <summary>The value that stands for everybody in the likings of a party.</summary>
    public const string Everybody = "";

    /// <summary>The name of the value of men.</summary>
    public const string Men = "Men";

    /// <summary>The name of the value of women.</summary>
    public const string Women = "Women";

    private const int OldestAge = 80;

    // The percentage of the people younger than an age.
    private static readonly (int Age, double Younger)[] YoungPeople = { (0, 0), (15, 36), (20, 46), (25, 55), (30, 63), (40, 77), (50, 87), (60, 94), (80, 100) };
    private static readonly (int Age, double Younger)[] OldPeople = { (0, 0), (15, 16), (20, 22), (25, 28), (30, 34), (40, 47), (50, 60), (60, 74), (80, 100) };

    /// <summary>The page of Wikipedia with a title.</summary>
    /// <param name="title">The title as it stands in the address.</param>
    /// <returns>The address.</returns>
    public static string Page(string title)
    {
        return "https://en.wikipedia.org/wiki/" + title;
    }

    /// <summary>Men and women, half and half.</summary>
    /// <returns>The trait.</returns>
    public static ModelTrait Sexes()
    {
        return Trait(TraitRole.Sex, "Sex", (Men, 50), (Women, 50));
    }

    /// <summary>A trait with its values and their shares.</summary>
    /// <param name="role">What it is for.</param>
    /// <param name="name">Its name.</param>
    /// <param name="values">The values.</param>
    /// <returns>The trait.</returns>
    public static ModelTrait Trait(TraitRole role, string name, params (string Name, double Share)[] values)
    {
        return new ModelTrait(role, name, Array.ConvertAll(values, value => new ModelValue(value.Name, value.Share)));
    }

    /// <summary>Regions with as many people each.</summary>
    /// <param name="name">What they are called: "Tribe", "Canton".</param>
    /// <param name="regions">Their names.</param>
    /// <returns>The trait.</returns>
    public static ModelTrait Regions(string name, params string[] regions)
    {
        return new ModelTrait(TraitRole.Region, name, Array.ConvertAll(regions, region => new ModelValue(region, 1)));
    }

    /// <summary>Ages in a country where many are young: "Under 30", "30 to 59", "60 and over".</summary>
    /// <param name="cuts">The first age of each value but the first, going up.</param>
    /// <returns>The trait.</returns>
    public static ModelTrait Ages(params int[] cuts)
    {
        return AgesFrom(YoungPeople, cuts);
    }

    /// <summary>Ages in a country where people live long and have few children.</summary>
    /// <param name="cuts">The first age of each value but the first, going up.</param>
    /// <returns>The trait.</returns>
    public static ModelTrait AgesToday(params int[] cuts)
    {
        return AgesFrom(OldPeople, cuts);
    }

    /// <summary>A party.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="colour">Its colour (<see cref="ElectionColours"/>).</param>
    /// <param name="likings">Who likes it.</param>
    /// <returns>The party.</returns>
    public static ModelParty Party(string name, int colour, params (string Value, double Points)[] likings)
    {
        return new ModelParty(name, colour, likings);
    }

    /// <summary>A condition to vote.</summary>
    /// <param name="role">The trait it is about.</param>
    /// <param name="values">The values that can vote.</param>
    /// <returns>The condition.</returns>
    public static ModelCondition Only(TraitRole role, params string[] values)
    {
        return new ModelCondition(role, values);
    }

    private static ModelTrait AgesFrom((int Age, double Younger)[] table, int[] cuts)
    {
        List<ModelValue> values = new List<ModelValue>();
        int from = 0;
        for (int i = 0; i <= cuts.Length; i++)
        {
            int until = i < cuts.Length ? cuts[i] : OldestAge;
            string name = from == 0 ? "Under " + until : i == cuts.Length ? from + " and over" : from + " to " + (until - 1);
            values.Add(new ModelValue(name, YoungerThan(table, until) - YoungerThan(table, from), until - from));
            from = until;
        }

        return new ModelTrait(TraitRole.Age, "Generation", values);
    }

    private static double YoungerThan((int Age, double Younger)[] table, int age)
    {
        for (int i = 1; i < table.Length; i++)
        {
            if (age <= table[i].Age)
            {
                (int before, double youngerBefore) = table[i - 1];
                return youngerBefore + ((table[i].Younger - youngerBefore) * (age - before) / (table[i].Age - before));
            }
        }

        return 100;
    }
}
