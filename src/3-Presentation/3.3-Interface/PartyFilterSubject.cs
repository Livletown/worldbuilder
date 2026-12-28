// PartyFilterSubject.cs (subset 3.3 Interface)
//
// WHAT: what the common filter (ObjectFilterPanel.cs) can ask of parties: a tag,
// and the parties that exist in a year.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the filter can ask of parties (see the file header).</summary>
internal sealed class PartyFilterSubject : IFilterSubject
{
    private readonly EditingSession session;

    /// <summary>Creates the subject.</summary>
    /// <param name="session">The open map's editing session.</param>
    public PartyFilterSubject(EditingSession session)
    {
        this.session = session;
    }

    /// <inheritdoc />
    public bool ArePeople => false;

    /// <inheritdoc />
    public string DateLabel => "Existing in";

    /// <inheritdoc />
    public string DateTip => "Keeps the parties already founded and not yet dissolved in this year.";

    /// <inheritdoc />
    public IReadOnlyList<AttributeDefinition>? Attributes => null;

    /// <inheritdoc />
    public string CountNote => "";

    /// <inheritdoc />
    public IEnumerable<string> Tags
    {
        get
        {
            foreach (Society society in session.Editor.Societies.Societies)
            {
                foreach (Party party in society.Parties)
                {
                    foreach (string tag in party.Tags)
                    {
                        yield return tag;
                    }
                }
            }
        }
    }

    /// <inheritdoc />
    public HashSet<string> Kept(FilterChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (Society society in session.Editor.Societies.Societies)
        {
            foreach (Party party in society.Parties)
            {
                if (choices.Date == null || party.ExistsAt(choices.Date.Value))
                {
                    kept.Add(party.Id);
                }
            }
        }

        return kept;
    }
}
