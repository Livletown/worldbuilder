// StateOnMap.cs
//
// WHAT: reads a state of the map as people: which provinces it has, and what can
// be a trait of its people: a category (Religion), a yes/no attribute (Coastal),
// a level of a group family (Region), the substates of a state (Substates.cs). A province counts for as many people as a
// number attribute says (Population), or each for the same.
//
// THE VALUES KEEP THE IDS of the choices or groups they come from. That is how
// ProvinceVotes.cs finds again what the people of a province are.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>Something the provinces have that can become a trait of the people.</summary>
/// <param name="AttributeId">The attribute.</param>
/// <param name="LevelId">The level, for a group family; else null.</param>
/// <param name="Name">What to call it. Example: "Religion".</param>
public sealed record TraitSource(string AttributeId, string? LevelId, string Name)
{
    /// <summary>For the substates of a state (Substates.cs): that state; else null.</summary>
    public string? UnderStateId { get; init; }

    /// <summary>For substates: how many levels under that state.</summary>
    public int Depth { get; init; } = 1;
}

/// <summary>A state of the map, read as people (see the file header).</summary>
public static class StateOnMap
{
    /// <summary>The most values a trait gets: the others are counted together as "Others".</summary>
    public const int MostValues = 10;

    private const string Yes = "yes:";
    private const string No = "no:";
    private const string Others = "others:";

    /// <summary>The provinces of a state and of the states under it, in a fixed order.</summary>
    /// <param name="book">The provinces' values at a date.</param>
    /// <param name="stateId">The state.</param>
    /// <returns>The provinces' IDs.</returns>
    public static List<string> ProvincesOf(AttributeBook book, string stateId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<string> provinces = new List<string>();
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind != AttributeKind.States || attribute.FindState(stateId) == null)
            {
                continue;
            }

            foreach (KeyValuePair<string, AttributeValue> value in book.ValuesOf(attribute.Id))
            {
                if (value.Value.ChoiceId != null && attribute.UpperChain(value.Value.ChoiceId).Exists(state => state.Id == stateId))
                {
                    provinces.Add(value.Key);
                }
            }
        }

        provinces.Sort(StringComparer.Ordinal);
        return provinces;
    }

    /// <summary>What can become a trait, for the provinces given: only what has at least two different values among them.</summary>
    /// <param name="book">The provinces' values at a date.</param>
    /// <param name="provinces">The provinces.</param>
    /// <returns>The sources, in the order of the attributes.</returns>
    public static List<TraitSource> Sources(AttributeBook book, IReadOnlyList<string> provinces)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(provinces);
        List<TraitSource> all = new List<TraitSource>();
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind == AttributeKind.Category || attribute.Kind == AttributeKind.YesNo)
            {
                all.Add(new TraitSource(attribute.Id, null, attribute.Name));
            }

            foreach (GroupLevel level in attribute.Levels)
            {
                all.Add(new TraitSource(attribute.Id, level.Id, level.Name));
            }
        }

        return all.FindAll(source =>
        {
            HashSet<string> found = new HashSet<string>(StringComparer.Ordinal);
            foreach (string province in provinces)
            {
                found.Add(ValueId(book.Find(source.AttributeId)!, source.LevelId, book.ValueOf(source.AttributeId, province)));
            }

            return found.Count > 1;
        });
    }

    /// <summary>How many people each province counts for.</summary>
    /// <param name="book">The provinces' values at a date.</param>
    /// <param name="provinces">The provinces.</param>
    /// <param name="numberId">A number attribute, or null: each province then counts for 1.</param>
    /// <returns>One number per province; all 1 when the attribute gives nothing to any of them.</returns>
    public static List<double> PeopleOf(AttributeBook book, IReadOnlyList<string> provinces, string? numberId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<double> people = new List<double>();
        double sum = 0;
        foreach (string province in provinces)
        {
            double number = numberId == null ? 0 : Math.Max(0, book.ValueOf(numberId, province)?.Number ?? 0);
            people.Add(number);
            sum += number;
        }

        return sum > 0 ? people : people.ConvertAll(_ => 1.0);
    }

    /// <summary>
    /// Makes a trait from the provinces. Its shares can depend on a trait made before it: how many
    /// Catholics among the people of the north, among those of the south...
    /// </summary>
    /// <param name="book">The provinces' values at a date.</param>
    /// <param name="source">What it is made from.</param>
    /// <param name="provinces">The provinces.</param>
    /// <param name="people">How many people each counts for (<see cref="PeopleOf"/>).</param>
    /// <param name="first">The trait its shares depend on, or null.</param>
    /// <returns>The trait. Nobody changes it: the map says nothing about changes.</returns>
    public static Trait MakeTrait(AttributeBook book, TraitSource source, IReadOnlyList<string> provinces, IReadOnlyList<double> people, Trait? first)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(source);
        AttributeDefinition attribute = book.Find(source.AttributeId) ?? throw new ArgumentException("The map has no such attribute.", nameof(source));
        Dictionary<string, double> sums = new Dictionary<string, double>(StringComparer.Ordinal);
        for (int i = 0; i < provinces.Count; i++)
        {
            string id = ValueId(attribute, source, book.ValueOf(attribute.Id, provinces[i]));
            sums[id] = sums.GetValueOrDefault(id) + people[i];
        }

        List<string> ids = new List<string>(sums.Keys);
        ids.Sort((a, b) => sums[a] != sums[b] ? sums[b].CompareTo(sums[a]) : string.CompareOrdinal(a, b));
        string others = OthersId(attribute, source.LevelId);
        ids.Remove(others);
        int most = source.UnderStateId == null ? MostValues : Substates.Most;
        bool hasOthers = sums.ContainsKey(others) || ids.Count > most;
        ids = ids.GetRange(0, Math.Min(most, ids.Count));
        List<TraitValue> values = ids.ConvertAll(id => ValueOf(attribute, id));
        if (hasOthers)
        {
            values.Add(new TraitValue(others, "Others") { Colour = ElectionColours.At(ElectionColours.Count - 1) });
        }

        Trait trait = new Trait(SocietyBook.NewId("tr"), source.Name) { Values = values, AttributeId = attribute.Id, StartsVaryWith = first?.Id };
        NumberTable starts = NumberTable.Empty;
        for (int i = 0; i < provinces.Count; i++)
        {
            string given = first == null ? "" : ValueIdIn(book, first, provinces[i]) ?? "";
            string key = NumberTable.Key(given, ValueIdIn(book, trait, provinces[i])!);
            starts = starts.With(key, starts.Of(key) + people[i]);
        }

        return trait with { Starts = InPercent(first == null ? starts : WithEveryRow(starts, trait, first), trait) };
    }

    // People of the first trait who have no province now (a religion that lost its last one) are spread as everybody is.
    private static NumberTable WithEveryRow(NumberTable starts, Trait trait, Trait first)
    {
        NumberTable all = starts;
        foreach (TraitValue given in first.Values)
        {
            bool isEmpty = new List<TraitValue>(trait.Values).TrueForAll(value => starts.Of(NumberTable.Key(given.Id, value.Id)) <= 0);
            foreach (TraitValue value in trait.Values)
            {
                double people = 0;
                foreach (TraitValue one in first.Values)
                {
                    people += starts.Of(NumberTable.Key(one.Id, value.Id));
                }

                all = isEmpty ? all.With(NumberTable.Key(given.Id, value.Id), people) : all;
            }
        }

        return all;
    }

    /// <summary>Which value of a trait taken from the map the people of a province have.</summary>
    /// <param name="book">The provinces' values at a date.</param>
    /// <param name="trait">The trait.</param>
    /// <param name="province">The province.</param>
    /// <returns>The value's ID; null when the trait has none for it.</returns>
    public static string? ValueIdIn(AttributeBook book, Trait trait, string province)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(trait);
        AttributeDefinition? attribute = trait.AttributeId == null ? null : book.Find(trait.AttributeId);
        if (attribute == null)
        {
            return null;
        }

        if (attribute.Kind == AttributeKind.States)
        {
            return Substates.ValueIn(attribute, trait, book.ValueOf(attribute.Id, province)?.ChoiceId) ?? trait.FindValue(OthersId(attribute, null))?.Id;
        }

        // The level of a group family is that of the groups the trait holds.
        string? level = null;
        foreach (TraitValue value in trait.Values)
        {
            level ??= attribute.FindGroup(value.Id)?.LevelId;
        }

        string id = ValueId(attribute, level, book.ValueOf(attribute.Id, province));
        return trait.FindValue(id) != null ? id : trait.FindValue(OthersId(attribute, level))?.Id;
    }

    // Two levels of one group family can be two traits: each needs its own "Others".
    private static string OthersId(AttributeDefinition attribute, string? levelId)
    {
        return Others + attribute.Id + (levelId == null ? "" : ":" + levelId);
    }

    private static string ValueId(AttributeDefinition attribute, TraitSource source, AttributeValue? value)
    {
        return source.UnderStateId == null ? ValueId(attribute, source.LevelId, value)
            : Substates.StateAt(attribute, source.UnderStateId, source.Depth, value?.ChoiceId) ?? OthersId(attribute, null);
    }

    private static string ValueId(AttributeDefinition attribute, string? levelId, AttributeValue? value)
    {
        string? id = null;
        if (value != null && attribute.Kind == AttributeKind.YesNo)
        {
            id = (value.Yes ? Yes : No) + attribute.Id;
        }
        else if (value?.ChoiceId != null)
        {
            id = levelId == null ? attribute.FindChoice(value.ChoiceId)?.Id : attribute.GroupAtLevel(value.ChoiceId, levelId)?.Id;
        }

        return id ?? OthersId(attribute, levelId);
    }

    private static TraitValue ValueOf(AttributeDefinition attribute, string id)
    {
        if (attribute.Kind == AttributeKind.YesNo)
        {
            bool yes = id.StartsWith(Yes, StringComparison.Ordinal);
            return new TraitValue(id, yes ? "Yes" : "No") { Colour = yes ? attribute.YesColour : attribute.NoColour };
        }

        if (attribute.FindState(id) is PoliticalState state)
        {
            return new TraitValue(id, state.Name) { Colour = state.Colour };
        }

        ProvinceGroup? group = attribute.FindGroup(id);
        return group != null
            ? new TraitValue(id, group.Name) { Colour = group.Colour }
            : new TraitValue(id, attribute.FindChoice(id)!.Name) { Colour = attribute.FindChoice(id)!.Colour };
    }

    // From numbers of people to percents, with one decimal, under each "given" value.
    private static NumberTable InPercent(NumberTable people, Trait trait)
    {
        Dictionary<string, double> sums = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, double> number in people.All)
        {
            string given = number.Key.Substring(0, number.Key.IndexOf('|', StringComparison.Ordinal));
            sums[given] = sums.GetValueOrDefault(given) + number.Value;
        }

        NumberTable percents = NumberTable.Empty;
        foreach (string given in sums.Keys)
        {
            foreach (TraitValue value in trait.Values)
            {
                string key = NumberTable.Key(given, value.Id);
                percents = percents.With(key, sums[given] <= 0 ? 0 : Math.Round(people.Of(key) * 100 / sums[given], 1));
            }
        }

        return percents;
    }
}
