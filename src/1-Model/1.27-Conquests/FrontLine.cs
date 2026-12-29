// FrontLine.cs
//
// WHAT: the front between two states at war, at the dates that matter (its
// "steps"), and the arrows that show how it moved.
//
// WHAT A FRONT IS HERE: the borders where a province of one enemy touches a
// province of the other. It is worked out from the map, never drawn by hand or
// saved: nothing on the map changes. Two enemies separated by the sea or by
// another state have no front, but arrows still show who landed where.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Conquests;

/// <summary>A piece of a front without a gap (see the file header).</summary>
/// <param name="Line">Its positions, in map units.</param>
/// <param name="LeftStateId">The enemy on its left when walking along it, as ProvinceMap.ProvinceOnLeftOf means it.</param>
/// <param name="RightStateId">The enemy on its right.</param>
/// <param name="AdvancedId">The enemy that came forward to this line since the step before, or null when it did not move here.</param>
public sealed record FrontPiece(IReadOnlyList<Position> Line, string LeftStateId, string RightStateId, string? AdvancedId);

/// <summary>A front at one date.</summary>
/// <param name="DateId">The date, or null for the start.</param>
/// <param name="Pieces">Its pieces. In a step before the last, only what is no longer part of the front at the last one.</param>
public sealed record FrontStep(string? DateId, IReadOnlyList<FrontPiece> Pieces);

/// <summary>
/// An arrow from the old front into the land taken: a curve from Start to
/// Tip that bends towards Bend (a quadratic Bezier curve).
/// </summary>
/// <param name="StateId">The state that came forward.</param>
/// <param name="Start">Where it starts, in map units, a little behind the old front.</param>
/// <param name="Bend">The point that bends it (the middle for a straight arrow).</param>
/// <param name="Tip">Where it points.</param>
public sealed record FrontArrow(string StateId, Position Start, Position Bend, Position Tip);

/// <summary>The front between two enemies, from before the war to after it (see the file header).</summary>
/// <param name="FirstStateId">One enemy.</param>
/// <param name="SecondStateId">The other one.</param>
/// <param name="Steps">The front at each date where it moved; the last one is the front reached.</param>
/// <param name="Arrows">How it moved, both ways.</param>
public sealed record FrontLine(string FirstStateId, string SecondStateId, IReadOnlyList<FrontStep> Steps, IReadOnlyList<FrontArrow> Arrows);
