// GeneratorMemory.cs (subset 3.3 Interface)
//
// WHAT: what the window "Generate people" remembers while a map is open: the way
// that was used last, the numbers, and the plans not kept yet (the events typed for
// a throne, a tree of houses). It is not saved in the map file.
//
// WHY THE PLANS OF THRONES ARE KEPT BY OFFICE: closing the window by mistake
// must not lose ten events; and the plan of one throne is no use for another.
// Once its rulers are on the map, a plan is done and is forgotten.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.Relatives;
using Worldbuilder.Model.ThroneHistories;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the generation starts from.</summary>
public enum GeneratorStart
{
    /// <summary>A throne: its rulers.</summary>
    Throne,

    /// <summary>Houses: their people.</summary>
    Houses,

    /// <summary>People: their relatives.</summary>
    People,

    /// <summary>Two people: the ways to link them.</summary>
    TwoPeople,
}

/// <summary>What the window remembers (see the file header).</summary>
internal sealed class GeneratorMemory
{
    /// <summary>What the window started from last.</summary>
    public GeneratorStart Start { get; set; }

    /// <summary>Houses: true for families married at random, false for the houses the user defines.</summary>
    public bool HousesAtRandom { get; set; }

    /// <summary>People: true for their descendants, false for the family around them.</summary>
    public bool Descendants { get; set; } = true;

    /// <summary>The two people linked last (their IDs), or fewer.</summary>
    public IReadOnlyList<string> Linked { get; set; } = new List<string>();

    /// <summary>How people live, or null before the first time.</summary>
    public LineageSettings? Numbers { get; set; }

    /// <summary>The word in front of the names of new dynasties.</summary>
    public string HouseLabel { get; set; } = "House";

    /// <summary>The office chosen last, or null.</summary>
    public string? OfficeId { get; set; }

    /// <summary>The plans of thrones not kept yet, by office.</summary>
    public Dictionary<string, ThronePlan> Thrones { get; } = new Dictionary<string, ThronePlan>(StringComparer.Ordinal);

    /// <summary>The laws chosen for thrones without being saved with the office, by office.</summary>
    public Dictionary<string, SuccessionLaw> Laws { get; } = new Dictionary<string, SuccessionLaw>(StringComparer.Ordinal);

    /// <summary>First rulers whose new children the user accepted, although they contradict a succession of the map (their IDs): the question is not asked again.</summary>
    public HashSet<string> ChildrenAccepted { get; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Where husbands and wives come from.</summary>
    public SpouseChoices Spouses { get; set; } = SpouseChoices.Usual;

    /// <summary>Who is made around each ruler.</summary>
    public PeopleAround Around { get; set; } = PeopleAround.Spouses;

    /// <summary>The tree of houses not kept yet, or null.</summary>
    public HouseTreePlan? Houses { get; set; }

    /// <summary>The relatives ticked last.</summary>
    public KinKinds Kinds { get; set; } = KinKinds.Spouse | KinKinds.Children | KinKinds.Siblings;

    /// <summary>The side of the relatives.</summary>
    public KinSide Side { get; set; }
}
