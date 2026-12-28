// ThroneState.cs
//
// WHAT: how far the history of a throne has come: the people so far, who rules
// now, who will come back later, and what was written down. One copy is made
// for each attempt (LineWorld.cs says why), so a failed attempt leaves no trace.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Someone of a line that claims the throne, who will take it.</summary>
/// <param name="Year">When.</param>
/// <param name="PersonId">Who.</param>
/// <param name="LeftOut">The people who never inherit in this line.</param>
/// <param name="After">The event in which the line lost the throne.</param>
internal sealed record ComingBack(double Year, string PersonId, IReadOnlyList<string> LeftOut, ThroneEvent After);

/// <summary>The history so far (see the file header).</summary>
internal sealed class ThroneState
{
    /// <summary>Starts a history.</summary>
    /// <param name="world">The people.</param>
    public ThroneState(LineWorld world)
    {
        World = world;
    }

    /// <summary>The people.</summary>
    public LineWorld World { get; }

    /// <summary>Who rules from HeadFrom on; "" before the first ruler is made.</summary>
    public string HeadId { get; set; } = "";

    /// <summary>True while there is no throne (an occupation, a republic): nobody rules, and HeadId is the last ruler.</summary>
    public bool ThroneIsGone { get; set; }

    /// <summary>When they began.</summary>
    public double HeadFrom { get; set; }

    /// <summary>The people who never inherit from them.</summary>
    public IReadOnlyList<string> LeftOut { get; set; } = new List<string>();

    /// <summary>The reigns and claims so far.</summary>
    public List<ThroneSpan> Spans { get; } = new List<ThroneSpan>();

    /// <summary>The claims to save.</summary>
    public List<Claim> Claims { get; } = new List<Claim>();

    /// <summary>What became of the events so far.</summary>
    public List<EventOutcome> Outcomes { get; } = new List<EventOutcome>();

    /// <summary>Who will come back.</summary>
    public List<ComingBack> Returns { get; } = new List<ComingBack>();

    /// <summary>The lines that a later event brings to the throne, by the Id of the event in which each one lost it.</summary>
    public Dictionary<string, ComingBack> Lines { get; } = new Dictionary<string, ComingBack>();

    /// <summary>The first head of every line that claims or claimed the throne, in the order the lines began.</summary>
    public List<string> FirstClaimants { get; } = new List<string>();

    /// <summary>A copy for another attempt.</summary>
    /// <param name="seed">The seed of the attempt.</param>
    /// <returns>The copy.</returns>
    public ThroneState CopyFor(long seed)
    {
        ThroneState copy = new ThroneState(World.CopyFor(seed)) { HeadId = HeadId, HeadFrom = HeadFrom, LeftOut = LeftOut, ThroneIsGone = ThroneIsGone };
        copy.Spans.AddRange(Spans);
        copy.Claims.AddRange(Claims);
        copy.Outcomes.AddRange(Outcomes);
        copy.Returns.AddRange(Returns);
        copy.FirstClaimants.AddRange(FirstClaimants);
        foreach ((string lineId, ComingBack line) in Lines)
        {
            copy.Lines[lineId] = line;
        }

        return copy;
    }

    /// <summary>
    /// The people who never inherit in someone's line, nor their descendants: its rivals, and the first head of every
    /// other line. Not those from whom the person descends: their own children would be left out too.
    /// </summary>
    /// <param name="personId">Who begins the line, or takes the throne.</param>
    /// <param name="rivals">Their rivals in the event.</param>
    /// <returns>A new list.</returns>
    public List<string> RivalsOf(string personId, IEnumerable<string> rivals)
    {
        List<string> found = new List<string>();
        foreach (string rival in rivals.Concat(FirstClaimants).Distinct())
        {
            if (!LineHeirs.WithDescendants(World.Book, new[] { rival }).Contains(personId))
            {
                found.Add(rival);
            }
        }

        return found;
    }

    /// <summary>
    /// True when a line claims the throne in a year with the law on its side, or takes it back in that very year.
    /// The law is on the side of one line only: a family that took the throne from it has no better right.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <returns>True or false.</returns>
    public bool IsClaimedByLaw(double year)
    {
        return Spans.Exists(span => !span.Rules && span.IsLawful && span.From < year && span.Until >= year);
    }

    /// <summary>Changes who rules.</summary>
    /// <param name="personId">The new ruler.</param>
    /// <param name="from">When they begin.</param>
    /// <param name="leftOut">Who never inherits from them.</param>
    public void Crown(string personId, double from, IReadOnlyList<string> leftOut)
    {
        World.BecomesHead(personId);
        HeadId = personId;
        HeadFrom = from;
        LeftOut = leftOut;
        ThroneIsGone = false;
    }
}
