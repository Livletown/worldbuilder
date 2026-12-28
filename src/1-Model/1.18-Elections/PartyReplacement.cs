// PartyReplacement.cs
//
// WHAT: in a given year, some parties end and others follow them. One form for
// everything that happens to parties:
//   one becomes one       the party changes its name, or is founded again;
//   one becomes several   it splits;
//   several become one    they merge;
//   one joins another     it dissolves into a party that exists already.
// With OldGoOn the first ones do not end: a group leaves them to found its own.
//
// THE SUPPORTERS: the new parties take over what people think of the old ones, so
// that together they are about as strong as before. One point of leaning doubles
// the chances of a party (1.19 Opinion.cs). So:
//   - the strength of a party is 2 to the power of its leaning of "everybody";
//   - the new ones share the strength of the old ones in equal parts: two parties
//     born from one have each a point less than it had;
//   - for each kind of people, the leaning is the average of the old ones, where a
//     strong party counts more.
// A party that exists already keeps its own leanings, since they are also those of
// the years before: the simulation adds the supporters of those that joined it from
// that year on (JoinedParties.cs).
// Where the leanings towards the old parties are written for later years too
// (Society.Dated), those of the new ones are written for the same years.
// Moods and waves of the moment are passed on by the simulation.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Parties that end and those that follow them (see the file header).</summary>
/// <param name="OldIds">The parties that end.</param>
/// <param name="NewNames">The long names of the parties founded; may be empty when the old ones join a party that exists.</param>
/// <param name="Year">The year it happens: the first year of the new parties.</param>
public sealed record PartyReplacement(IReadOnlyList<string> OldIds, IReadOnlyList<string> NewNames, double Year)
{
    private const int MostTenths = 30;  // the strongest leaning a user can give is 3
    private const double TenthOfADoubling = 1.0717734625362931;  // 2 to the power 1/10

    /// <summary>A party that exists already and that the old ones join, or null.</summary>
    public string? IntoId { get; init; }

    /// <summary>True when the old parties do not end: a part of their people leaves.</summary>
    public bool OldGoOn { get; init; }

    /// <summary>Why it is impossible, in a sentence for the user.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The reason, or null when it is possible.</returns>
    public string? Problem(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        if (OldIds.Count == 0)
        {
            return "Choose at least one party that ends.";
        }

        if (NewNames.Count == 0 && IntoId == null)
        {
            return "Name at least one party that follows.";
        }

        foreach (string id in OldIds)
        {
            Party? old = society.FindParty(id);
            if (old == null || id == IntoId)
            {
                return old == null ? "One of these parties is gone." : old.Name + " cannot join itself.";
            }

            if (!old.ExistsAt(Year) && old.Until != Year)
            {
                return old.Name + " does not exist in that year.";
            }

            if (!OldGoOn && old.From >= Year)
            {
                return old.Name + " is only founded in that year.";
            }
        }

        if (OldGoOn && IntoId != null)
        {
            return "A group that leaves founds a new party: it cannot join one that exists.";
        }

        Party? into = society.FindParty(IntoId);
        return IntoId != null && into?.ExistsAt(Year) != true ? (into?.Name ?? "That party") + " does not exist in that year." : null;
    }

    /// <summary>The country once it has happened.</summary>
    /// <param name="society">The country; <see cref="Problem"/> must be null.</param>
    /// <returns>The new country. The parties founded sit beside the old ones.</returns>
    /// <exception cref="ArgumentException">When it is impossible.</exception>
    public Society In(Society society)
    {
        string? problem = Problem(society);
        if (problem != null)
        {
            throw new ArgumentException(problem, nameof(society));
        }

        List<Party> parties = new List<Party>(society.Parties);
        List<Party> old = parties.FindAll(party => new List<string>(OldIds).Contains(party.Id));
        int place = parties.FindLastIndex(party => old.Contains(party)) + 1;
        parties = parties.ConvertAll(party => old.Contains(party) && !OldGoOn ? party with { Until = Year } : party);
        if (IntoId != null)
        {
            int into = parties.FindIndex(party => party.Id == IntoId);
            List<string> all = new List<string>(parties[into].Replaces);
            all.AddRange(new List<string>(OldIds).FindAll(id => !all.Contains(id)));
            parties[into] = parties[into] with { Replaces = all };
        }

        society = society with { Parties = parties };
        NumberTable leanings = society.Leanings;
        for (int i = 0; i < NewNames.Count; i++)
        {
            bool keepsColour = i == 0 && !OldGoOn;  // the first one is the heir: the eye follows it on the chart
            Party founded = new Party(SocietyBook.NewId("pa"), NewNames[i])
            {
                Colour = keepsColour ? Strongest(SettingsInTime.At(society, Year), old).Colour : ElectionColours.FreeIn(society, Year), From = Year, Replaces = new List<string>(OldIds),
            };
            leanings = WithTakenOver(society, leanings, old, founded.Id);
            society = society with { Dated = DatedTakenOver(society, old, founded.Id) };
            List<Party> more = new List<Party>(society.Parties);
            more.Insert(place + i, founded);
            society = society with { Parties = more };
        }

        return society with { Leanings = leanings };
    }

    private static Party Strongest(Society society, List<Party> parties)
    {
        Party strongest = parties[0];
        foreach (Party party in parties)
        {
            strongest = Strength(society, party) > Strength(society, strongest) ? party : strongest;
        }

        return strongest;
    }

    // 2 to the power of the leaning of everybody, in tenths of a point.
    private static double Strength(Society society, Party party)
    {
        return Doubled(society.Leanings.Of(NumberTable.Key(party.Id, "")));
    }

    private static double Doubled(double leaning)
    {
        int tenths = (int)Math.Round(Math.Clamp(leaning, -10, 10) * 10);
        double result = 1;
        for (int i = 0; i < Math.Abs(tenths); i++)
        {
            result *= TenthOfADoubling;
        }

        return tenths < 0 ? 1 / result : result;
    }

    // The leanings towards a new party (see the file header).
    private NumberTable WithTakenOver(Society society, NumberTable leanings, List<Party> old, string newId)
    {
        // Those who had joined the old parties before come too, each for its part.
        List<(Party Party, double Part)> before = new List<(Party, double)>();
        old.ForEach(party => before.AddRange(JoinedParties.With(society, party, Year)));
        double all = 0;
        before.ForEach(one => all += one.Part * Strength(society, one.Party));
        leanings = leanings.With(NumberTable.Key(newId, ""), LeaningOf(all / (NewNames.Count + (OldGoOn || IntoId != null ? 1 : 0))));
        foreach (Trait trait in society.Traits)
        {
            foreach (TraitValue value in trait.Values)
            {
                double sum = 0;
                before.ForEach(one => sum += one.Part * Strength(society, one.Party) * society.Leanings.Of(NumberTable.Key(one.Party.Id, value.Id)));
                leanings = leanings.With(NumberTable.Key(newId, value.Id), Math.Round(sum / all * 10) / 10);
            }
        }

        return leanings;
    }

    // The same for each year where something is written about the old parties, with the country as it is then.
    //
    // BETWEEN TWO YEARS a merged party goes in a straight line, as every setting does, while its old parties together
    // would follow a slightly curved one (strengths double with each point). So its share may differ by some points there.
    private List<DatedSettings> DatedTakenOver(Society society, List<Party> old, string newId)
    {
        List<string> before = new List<string>();
        old.ForEach(party => before.AddRange(JoinedParties.With(society, party, Year).ConvertAll(one => one.Party.Id)));
        List<DatedSettings> dated = new List<DatedSettings>();
        foreach (DatedSettings settings in society.Dated)
        {
            NumberTable numbers = settings.Numbers;
            if (IsAboutOneOf(before, numbers))
            {
                NumberTable then = WithTakenOver(SettingsInTime.At(society, settings.Year), NumberTable.EmptyWithZeros, old, newId);
                foreach ((string leaning, double number) in then.All)
                {
                    numbers = numbers.With(SettingKeys.OfLeaning(leaning), number);
                }
            }

            dated.Add(settings with { Numbers = numbers });
        }

        return dated;
    }

    // Whether a leaning towards one of these parties is written.
    private static bool IsAboutOneOf(List<string> partyIds, NumberTable numbers)
    {
        foreach (string key in numbers.All.Keys)
        {
            string? leaning = SettingKeys.LeaningIn(key);  // "party|value"
            if (leaning != null && partyIds.Contains(leaning.Split('|')[0]))
            {
                return true;
            }
        }

        return false;
    }

    // The leaning, to a tenth of a point, whose strength is the nearest to this one.
    private static double LeaningOf(double strength)
    {
        int tenths = -MostTenths;
        while (tenths < MostTenths && Math.Abs(Doubled((tenths + 1) / 10.0) - strength) < Math.Abs(Doubled(tenths / 10.0) - strength))
        {
            tenths++;
        }

        return tenths / 10.0;
    }
}
