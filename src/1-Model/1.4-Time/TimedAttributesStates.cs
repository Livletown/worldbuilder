// TimedAttributesStates.cs
//
// WHAT: the part of TimedAttributes ("partial class") for STATES through
// time (format 1.12, StateFamily.cs in subset 1.3): checks on their dated
// links, and the deepest level a States attribute reaches at any date.
//
// WHY HERE: subset 1.3 knows dates only by ID. Only this subset knows the
// dates' order, so only it can say "at some date, these links go round in
// a circle" or "in 1477, Dijon lies three levels down".
//
// WHY EVERY DATE IS LOOKED AT: a circle can appear at one date only (A
// goes under B in 1200 while B was put under A from 1100 to 1250), so the
// links are checked at the start and at each date of the timeline. A map
// has at most a few hundred dates and a few thousand states, which takes
// well under a second (inferred from the sizes; measured in the tests).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Time;

public sealed partial class TimedAttributes
{
    /// <summary>
    /// Looks for a date at which the links of a States attribute go round in
    /// a circle (A under B and B under A). The attribute need not be stored
    /// yet: commands ask this BEFORE storing a changed attribute.
    /// </summary>
    /// <param name="states">A States attribute whose dated links name dates of this timeline.</param>
    /// <returns>Null when there is no circle; otherwise the date's name ("the start" before every date).</returns>
    public string? DateWithStateCircle(AttributeDefinition states)
    {
        ArgumentNullException.ThrowIfNull(states);
        Dictionary<string, double> orders = OrdersById();
        if (AttributeDefinition.StateInCircle(states.UppersAt(orders, null)) != null)
        {
            return "the start";
        }

        if (!states.HasStateLinkChanges)
        {
            return null;
        }

        foreach (HistoryDate date in Timeline.Dates)
        {
            if (AttributeDefinition.StateInCircle(states.UppersAt(orders, date.Order)) != null)
            {
                return date.Label;
            }
        }

        return null;
    }

    /// <summary>
    /// The deepest level a States attribute reaches at the start or at any
    /// date (0 = only top states). The map mode list offers one mode per
    /// level up to this one, so the list does not change with the date shown.
    /// </summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The deepest level, or 0 when the attribute is not a States attribute.</returns>
    public int DeepestStateLevelEver(string attributeId)
    {
        AttributeDefinition? states = Starting.Find(attributeId);
        if (states == null || states.Kind != AttributeKind.States)
        {
            return 0;
        }

        int deepest = states.DeepestStateLevel();
        if (!states.HasStateLinkChanges)
        {
            return deepest;
        }

        Dictionary<string, double> orders = OrdersById();
        foreach (HistoryDate date in Timeline.Dates)
        {
            deepest = Math.Max(deepest, states.WithStateLinksAt(orders, date.Order).DeepestStateLevel());
        }

        return deepest;
    }

    // Every dated link of a state names a date that exists, and no date
    // makes a circle (format 1.12). Run when a map is opened.
    private void CheckStateLinksFit(Dictionary<string, double> orders)
    {
        foreach (AttributeDefinition attribute in Starting.Attributes)
        {
            foreach (PoliticalState state in attribute.States)
            {
                foreach (StateLinkChange change in state.LinkChanges)
                {
                    if (!orders.ContainsKey(change.DateId))
                    {
                        throw new ArgumentException("The state '" + state.Name + "' changes its link at date '" + change.DateId + "', which does not exist.");
                    }
                }
            }

            if (attribute.HasStateLinkChanges)
            {
                string? date = DateWithStateCircle(attribute);
                if (date != null)
                {
                    throw new ArgumentException("In '" + attribute.Name + "', the links between states go round in a circle at " + date + ".");
                }
            }
        }
    }
}
