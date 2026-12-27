// SetSuccessionLawCommand.cs
//
// WHAT: gives one or several offices a law of succession (format 1.36), or
// takes it away, in ONE undo step.
//
// WHY A COMMAND OF ITS OWN and not ChangeFunctionCommand: a window may have been
// open for a while. This command changes the law alone, on the offices as they
// are now, so it cannot bring back an old name or number of seats.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Sets the law of succession of offices. Example: <c>new SetSuccessionLawCommand(new[] { "fn-king" }, new SuccessionLaw())</c>.</summary>
public sealed class SetSuccessionLawCommand : ICharacterCommand
{
    private readonly List<string> officeIds;
    private readonly SuccessionLaw? law;

    /// <summary>Creates the command.</summary>
    /// <param name="officeIds">The offices' IDs (copied). Those already gone are passed over.</param>
    /// <param name="law">The law, or null for none.</param>
    public SetSuccessionLawCommand(IEnumerable<string> officeIds, SuccessionLaw? law)
    {
        ArgumentNullException.ThrowIfNull(officeIds);
        this.officeIds = new List<string>(officeIds);
        this.law = law;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return officeIds.Count == 1 ? "Set succession law" : "Set succession law of " + officeIds.Count + " offices"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        CharacterBook result = book;
        bool found = false;
        foreach (string id in officeIds)
        {
            StateFunction? office = result.FindFunction(id);
            found = found || office != null;
            if (office != null && (office.Law != law || office.HasNewerLaw))
            {
                result = result.WithFunctionChanged(office.WithLaw(law));
            }
        }

        return found ? CharacterEdit.Done(result) : CharacterEdit.Refused("This office no longer exists.");
    }
}
