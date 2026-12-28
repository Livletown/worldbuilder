// HouseTimelineActions.cs (subset 3.3 Interface)
//
// WHAT: what the picture of the houses along the years (HouseTimeline.cs) tells the
// window: a click, or a change drawn with the mouse.
//
// WHY A CHANGE IS A FUNCTION (HouseEdit.Change) and not a finished tree: the picture is a
// moment late when the user types; the change is made on the rows as they are now.

using System;
using Worldbuilder.Model.HouseTrees;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A change drawn with the mouse.</summary>
/// <param name="Change">Gives the changed tree (HouseTreeEdits, subset 1.23).</param>
/// <param name="HouseKey">The house to show in the form afterwards, or null.</param>
/// <param name="IsWedding">True when it is about a wedding.</param>
internal sealed record HouseEdit(Func<HouseTreePlan, HouseTreePlan> Change, string? HouseKey, bool IsWedding);

/// <summary>What the picture calls (see the file header).</summary>
/// <param name="HousePressed">A house was clicked: its key.</param>
/// <param name="WeddingPressed">A wedding was clicked.</param>
/// <param name="Drawn">Something was drawn.</param>
/// <param name="NewKey">Gives a key for a new house.</param>
internal sealed record HouseTimelineActions(Action<string> HousePressed, Action<WeddingPlan> WeddingPressed, Action<HouseEdit> Drawn, Func<string> NewKey);
