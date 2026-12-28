// ThroneState.cs
//
// WHAT: how far the history of a throne has come: the people so far, who rules
// now, who will come back later, and what was written down. One copy is made
// for each attempt (LineWorld.cs says why), so a failed attempt leaves no trace.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Someone of a lawful line who will take the throne back.</summary>
/// <param name="Year">When.</param>
/// <param name="PersonId">Who.</param>
/// <param name="LeftOut">The people who never inherit in this line.</param>
internal sealed record ComingBack(double Year, string PersonId, IReadOnlyList<string> LeftOut);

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
        return copy;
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
