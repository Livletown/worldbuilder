// Realms.cs
//
// WHAT: which states belong together at a number of the history's scale. Two
// states are of the same REALM when the same top state stands above both (or
// is one of them), whatever the kind of link: a vassal is of its overlord's
// realm.
//
// WHY: a duke who inherits the crown above him is no foreigner (inferred);
// the king of the neighbour is.
//
// States of two different States attributes (for example the kingdoms and the
// dioceses) are never foreign to each other: they are two ways of dividing the
// same land, so nothing can be said (inferred).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Says which states belong to the same realm at a number (see the file header).</summary>
public sealed class Realms
{
    private readonly List<AttributeDefinition> stored = new List<AttributeDefinition>();
    private readonly Dictionary<string, double> orders = new Dictionary<string, double>(StringComparer.Ordinal);

    // The states as they are at a number, by the date in force then: many successions fall between the same two dates.
    private readonly Dictionary<double, List<AttributeDefinition>> atDates = new Dictionary<double, List<AttributeDefinition>>();

    /// <summary>Reads the states of a map.</summary>
    /// <param name="timed">The attributes and dates of the map.</param>
    public Realms(TimedAttributes timed)
    {
        ArgumentNullException.ThrowIfNull(timed);
        foreach (AttributeDefinition attribute in timed.Starting.Attributes)
        {
            if (attribute.Kind == AttributeKind.States)
            {
                stored.Add(attribute);
            }
        }

        foreach (HistoryDate date in timed.Timeline.Dates)
        {
            orders[date.Id] = date.Order;
        }
    }

    /// <summary>
    /// Whether two versions of a map have the same states, names, links and dates. Painting
    /// provinces makes a new version each time, which changes nothing here.
    /// </summary>
    /// <param name="first">One version.</param>
    /// <param name="second">The other.</param>
    /// <returns>True when nothing that this class reads differs.</returns>
    public static bool AreSame(TimedAttributes first, TimedAttributes second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        Realms one = new Realms(first);
        Realms other = new Realms(second);
        if (one.stored.Count != other.stored.Count || one.orders.Count != other.orders.Count)
        {
            return false;
        }

        foreach ((string dateId, double order) in one.orders)
        {
            if (!other.orders.TryGetValue(dateId, out double otherOrder) || order != otherOrder)
            {
                return false;
            }
        }

        for (int i = 0; i < one.stored.Count; i++)
        {
            if (!HaveSameStates(one.stored[i], other.stored[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HaveSameStates(AttributeDefinition first, AttributeDefinition second)
    {
        if (first.States.Count != second.States.Count)
        {
            return false;
        }

        for (int i = 0; i < first.States.Count; i++)
        {
            PoliticalState a = first.States[i];
            PoliticalState b = second.States[i];
            if (a.Id != b.Id || a.Name != b.Name || a.UpperId != b.UpperId || a.LinkChanges.Count != b.LinkChanges.Count)
            {
                return false;
            }

            for (int change = 0; change < a.LinkChanges.Count; change++)
            {
                if (!a.LinkChanges[change].SameAs(b.LinkChanges[change]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Finds a state by ID.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>The state, or null when it is no longer on the map.</returns>
    public PoliticalState? Find(string stateId)
    {
        foreach (AttributeDefinition attribute in stored)
        {
            PoliticalState? state = attribute.FindState(stateId);
            if (state != null)
            {
                return state;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether two states are of different realms at a number.
    /// Example: France and England are; France and its vassal Burgundy are not.
    /// </summary>
    /// <param name="firstId">One state's ID.</param>
    /// <param name="secondId">The other state's ID.</param>
    /// <param name="at">The number.</param>
    /// <returns>True when they are foreign to each other; false when one is missing too.</returns>
    public bool AreForeign(string firstId, string secondId, double at)
    {
        foreach (AttributeDefinition attribute in StatesAt(at))
        {
            List<PoliticalState> first = attribute.UpperChain(firstId);
            List<PoliticalState> second = attribute.UpperChain(secondId);
            if (first.Count > 0 && second.Count > 0)
            {
                return first[^1].Id != second[^1].Id;  // the last of a chain is the top state
            }
        }

        return false;
    }

    private List<AttributeDefinition> StatesAt(double at)
    {
        double inForce = double.NegativeInfinity;
        foreach (double order in orders.Values)
        {
            if (order <= at && order > inForce)
            {
                inForce = order;
            }
        }

        if (!atDates.TryGetValue(inForce, out List<AttributeDefinition>? states))
        {
            states = stored.ConvertAll(attribute => attribute.WithStateLinksAt(orders, inForce));
            atDates.Add(inForce, states);
        }

        return states;
    }
}
