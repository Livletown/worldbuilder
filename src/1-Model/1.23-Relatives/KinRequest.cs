// KinRequest.cs
//
// WHAT: which relatives to make around which people, and the result.
//
// HOW MANY: a couple gets as many children as the numbers say (children per couple),
// those already on the map included. The number is drawn again at each run, so a
// second run can add some more to a small family.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.Relatives;

/// <summary>The kinds of relatives that can be made; several at once.</summary>
[Flags]
public enum KinKinds
{
    /// <summary>Nobody.</summary>
    None = 0,

    /// <summary>A husband or wife.</summary>
    Spouse = 1,

    /// <summary>Children (and a husband or wife, if there is none).</summary>
    Children = 2,

    /// <summary>Brothers and sisters.</summary>
    Siblings = 4,

    /// <summary>The parents' brothers and sisters.</summary>
    UnclesAndAunts = 8,

    /// <summary>The children of the uncles and aunts (who are then made too).</summary>
    Cousins = 16,
}

/// <summary>On which side uncles, aunts and cousins are made.</summary>
public enum KinSide
{
    /// <summary>Both sides.</summary>
    Both,

    /// <summary>The father's side.</summary>
    Father,

    /// <summary>The mother's side.</summary>
    Mother,
}

/// <summary>What is asked for.</summary>
/// <param name="Book">The map's characters.</param>
/// <param name="PersonIds">The people around whom relatives are made.</param>
/// <param name="Kinds">Which relatives.</param>
/// <param name="Side">On which side.</param>
/// <param name="Settings">The people and their names (the law is not used).</param>
/// <param name="Seed">The seed.</param>
public sealed record KinRequest(CharacterBook Book, IReadOnlyList<string> PersonIds, KinKinds Kinds, KinSide Side, LineSettings Settings, long Seed);

/// <summary>The relatives made; nothing is added to the map yet.</summary>
/// <param name="Seed">The seed used.</param>
/// <param name="Additions">Everything to add to the map.</param>
/// <param name="Preview">The map's characters with all of it added.</param>
/// <param name="Notes">Remarks for the user, such as who has no year of birth.</param>
public sealed record KinResult(long Seed, BookAdditions Additions, CharacterBook Preview, IReadOnlyList<string> Notes);
