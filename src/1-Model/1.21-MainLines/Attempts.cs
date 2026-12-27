// Attempts.cs
//
// WHAT: tries something several times with other random numbers, until one result
// has no fault, and keeps the best one (LineWorld.cs says why).

using System;
using System.Threading;

namespace Worldbuilder.Model.MainLines;

/// <summary>Tries again until it is good (see the file header).</summary>
internal static class Attempts
{
    /// <summary>How many times something is tried at most.</summary>
    public const int Most = 40;

    /// <summary>The best of some attempts.</summary>
    /// <typeparam name="T">What is made.</typeparam>
    /// <param name="seed">The seed of the run.</param>
    /// <param name="step">The number of this step in the run: each step gets other random numbers.</param>
    /// <param name="make">Makes one attempt from its own seed.</param>
    /// <param name="faultsOf">Counts the faults of an attempt (LineWorld.Faults).</param>
    /// <param name="stop">Stops the work.</param>
    /// <returns>The first attempt without faults, else the one with the fewest.</returns>
    public static T Best<T>(long seed, int step, Func<long, T> make, Func<T, int> faultsOf, CancellationToken stop)
        where T : class
    {
        T? best = null;
        for (int attempt = 0; attempt < Most && (best == null || faultsOf(best) > 0); attempt++)
        {
            stop.ThrowIfCancellationRequested();

            // Any formula does, as long as each attempt gets its own seed. "unchecked": large numbers may wrap around.
            T made = make(unchecked((((seed * 1000003) + step) * 1009) + attempt));
            if (best == null || faultsOf(made) < faultsOf(best))
            {
                best = made;
            }
        }

        return best!;
    }
}
