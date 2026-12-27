// ThroneOffices.cs (subset 3.3 Interface)
//
// WHAT: the offices offered by "Generate people > A throne": every office of the
// map, and a line for each state that has no head of state yet
// ("Runios: no ruler yet"), whose office is then made together with its rulers.
//
// WHY: the project owner's first wish was to begin a state from nothing; he should not
// have to create the office in another window first.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One office offered.</summary>
/// <param name="Office">The office.</param>
/// <param name="StateName">The name of its state.</param>
/// <param name="IsNew">True when it is not on the map yet.</param>
internal sealed record ThroneOffice(StateFunction Office, string StateName, bool IsNew)
{
    /// <inheritdoc />
    public override string ToString()
    {
        return StateName + ": " + (IsNew ? "no ruler yet" : Office.ShownName);
    }
}

/// <summary>Lists the offices (see the file header).</summary>
internal static class ThroneOffices
{
    /// <summary>The offices offered, by state.</summary>
    /// <param name="attributes">The map's attributes, with its states.</param>
    /// <param name="book">The characters, with the offices.</param>
    /// <returns>The offices; empty on a map without states.</returns>
    public static List<ThroneOffice> Of(AttributeBook attributes, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(book);
        List<ThroneOffice> offices = new List<ThroneOffice>();
        foreach (AttributeDefinition attribute in attributes.Attributes)
        {
            foreach (PoliticalState state in attribute.States)
            {
                foreach (StateFunction office in book.FunctionsOf(state.Id))
                {
                    offices.Add(new ThroneOffice(office, state.Name, false));
                }

                if (book.HeadOf(state.Id) == null)
                {
                    // The same ID each time for one state, so that its plan is found again (GeneratorMemory.cs).
                    StateFunction made = new StateFunction("fn-ruler-" + state.Id, state.Id, "King") { IsHeadOfState = true };
                    offices.Add(new ThroneOffice(made, state.Name, true));
                }
            }
        }

        offices.Sort(Compare);
        return offices;
    }

    /// <summary>The office to add to the map, with an ID of its own.</summary>
    /// <param name="offered">An office offered as new.</param>
    /// <param name="title">The title of the ruler, for example "King".</param>
    /// <returns>The office.</returns>
    public static StateFunction Made(ThroneOffice offered, string title)
    {
        ArgumentNullException.ThrowIfNull(offered);
        string name = title.Trim();
        return new StateFunction(StableIds.NewFunctionId(), offered.Office.StateId, name.Length == 0 ? "Ruler" : name) { IsHeadOfState = true };
    }

    private static int Compare(ThroneOffice first, ThroneOffice second)
    {
        int byState = string.Compare(first.StateName, second.StateName, StringComparison.CurrentCultureIgnoreCase);
        return byState != 0 ? byState : string.Compare(first.Office.ShownName, second.Office.ShownName, StringComparison.CurrentCultureIgnoreCase);
    }
}
