// LandHistory.cs
//
// WHAT: who holds the provinces at the first date, at the second date, and at
// each date between them where something about the states changes.
//
// WHY ONLY THOSE DATES: a map may have a hundred dates, most of them about
// cultures or roads. The others look exactly like the one before them, so
// they are skipped, and each date is read only when it is asked for.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.Conquests;

/// <summary>The states of the provinces from one date to another (see the file header).</summary>
internal sealed class LandHistory
{
    private readonly TimedAttributes timed;
    private readonly string statesId;
    private readonly List<string?> dateIds = new List<string?>();
    private readonly List<double> orders = new List<double>();
    private readonly List<LandAtDate?> lands = new List<LandAtDate?>();

    /// <summary>Prepares the dates from the first to the second.</summary>
    /// <param name="timed">The attributes with their history.</param>
    /// <param name="statesId">The States attribute.</param>
    /// <param name="firstDateId">The first date, or null for the start.</param>
    /// <param name="lastDateId">The second date, later than the first.</param>
    public LandHistory(TimedAttributes timed, string statesId, string? firstDateId, string lastDateId)
    {
        this.timed = timed;
        this.statesId = statesId;
        double first = timed.Timeline.Find(firstDateId)?.Order ?? double.NegativeInfinity;
        double last = timed.Timeline.Find(lastDateId)!.Order;
        HashSet<string> changing = DatesThatChangeStates(timed, statesId);
        Add(firstDateId, first);
        foreach (HistoryDate date in timed.Timeline.Dates)
        {
            if (date.Order > first && date.Order < last && changing.Contains(date.Id))
            {
                Add(date.Id, date.Order);
            }
        }

        Add(lastDateId, last);
    }

    /// <summary>How many dates are kept, the first and the second included.</summary>
    public int Count
    {
        get { return dateIds.Count; }
    }

    /// <summary>The land at the first date.</summary>
    public LandAtDate First
    {
        get { return At(0); }
    }

    /// <summary>The land at the second date.</summary>
    public LandAtDate Last
    {
        get { return At(Count - 1); }
    }

    /// <summary>The land at one of the dates kept.</summary>
    /// <param name="index">Its place, 0 for the first date.</param>
    /// <returns>The land.</returns>
    public LandAtDate At(int index)
    {
        LandAtDate? land = lands[index];
        if (land == null)
        {
            land = new LandAtDate(timed, statesId, dateIds[index]);
            lands[index] = land;
        }

        return land;
    }

    /// <summary>The place of the last date kept whose number is below a number (or equal to it).</summary>
    /// <param name="number">The number.</param>
    /// <param name="orEqual">True to accept a date with that very number.</param>
    /// <returns>Its place; 0, the first date, when all are later.</returns>
    public int LastBefore(double number, bool orEqual)
    {
        int found = 0;
        for (int i = 1; i < Count; i++)
        {
            if (orders[i] < number || (orEqual && orders[i] == number))
            {
                found = i;
            }
        }

        return found;
    }

    /// <summary>The number of the first date of the map after a number.</summary>
    /// <param name="number">The number.</param>
    /// <returns>That date's number, or infinity when there is none.</returns>
    public double NextDateAfter(double number)
    {
        foreach (HistoryDate date in timed.Timeline.Dates)
        {
            if (date.Order > number)
            {
                return date.Order;
            }
        }

        return double.PositiveInfinity;
    }

    private void Add(string? dateId, double order)
    {
        dateIds.Add(dateId);
        orders.Add(order);
        lands.Add(null);
    }

    // The dates at which a province changes state, or a state changes its link.
    private static HashSet<string> DatesThatChangeStates(TimedAttributes timed, string statesId)
    {
        HashSet<string> found = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in timed.Log.ChangesOf(statesId))
        {
            foreach (ValueChange change in entry.Value)
            {
                found.Add(change.DateId);
            }
        }

        AttributeDefinition? states = timed.Starting.Find(statesId);
        if (states != null)
        {
            foreach (PoliticalState state in states.States)
            {
                foreach (StateLinkChange change in state.LinkChanges)
                {
                    found.Add(change.DateId);
                }
            }
        }

        return found;
    }
}
