// StateBalance.cs
//
// WHAT: what one state gained and lost between two dates, counted in
// provinces and in vassals, for the list of the Conquests window.

using System.Collections.Generic;

namespace Worldbuilder.Model.Conquests;

/// <summary>The gains and losses of one state (see the file header).</summary>
/// <param name="StateId">The state.</param>
/// <param name="Gains">The changes it gained by.</param>
/// <param name="Losses">The changes it lost by.</param>
public sealed record StateBalance(string StateId, IReadOnlyList<LandChange> Gains, IReadOnlyList<LandChange> Losses)
{
    /// <summary>How many provinces it gained for itself.</summary>
    public int ProvincesGained
    {
        get { return CountLand(Gains, true); }
    }

    /// <summary>How many provinces it lost.</summary>
    public int ProvincesLost
    {
        get { return CountLand(Losses, true); }
    }

    /// <summary>How many provinces of vassals came under it (or, for a freed state, threw off its overlord).</summary>
    public int VassalProvincesGained
    {
        get { return CountLand(Gains, false); }
    }

    /// <summary>How many provinces of vassals left it.</summary>
    public int VassalProvincesLost
    {
        get { return CountLand(Losses, false); }
    }

    private static int CountLand(IReadOnlyList<LandChange> changes, bool changesHolder)
    {
        int count = 0;
        foreach (LandChange change in changes)
        {
            if (change.ChangesHolder == changesHolder)
            {
                count++;
            }
        }

        return count;
    }
}
