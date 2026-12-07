// StateFlagRules.cs
//
// WHAT: the one rule of the flags of states (format 1.20, spec 2.6): a
// state has at most one flag per start number (two flags "from 1205" could
// not say which one flies). Each entry's own checks (a plain file name, a
// finite number) are made when it is created (StateFlag.cs). The state a
// flag names is NOT checked, as for state values: a file changed by an
// older app may keep flags of a state that app removed; they are kept
// unchanged and ignored.
//
// WHY ONE PLACE: the book's constructor (every change) and the file reader
// (subset 2.1, a file edited by hand) use the very same rule, so a book the
// app accepts is always one it can save and open again.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The rule of the flags of states (see the file header).</summary>
public static class StateFlagRules
{
    /// <summary>Adds one plain sentence per state that has two flags with the same start.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddProblems(IReadOnlyList<StateFlag> flags, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(flags);
        ArgumentNullException.ThrowIfNull(problems);
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (StateFlag flag in flags)
        {
            // "R" writes the number so that reading it back gives the same number.
            string start = flag.From == null ? "start" : flag.From.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            if (!seen.Add(flag.StateId + "\n" + start))
            {
                problems.Add("The state '" + flag.StateId + "' has two flags " + flag.FromInWords + ".");
            }
        }
    }
}
