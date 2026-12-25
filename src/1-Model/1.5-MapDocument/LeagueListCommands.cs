// LeagueListCommands.cs
//
// WHAT: what the list of leagues does with several of them at once (0.59.0),
// each ONE undo step:
//   - RemoveLeaguesCommand: removes them for every member;
//   - PasteLeaguesCommand: adds copies, in this map or in another one.
// The commands for one league are in LeagueCommands.cs.
//
// WHAT A COPIED LEAGUE KEEPS: its name, its kind of relation and its
// members with their dates. In another map, the members that are not states
// of that map are left out, and a kind of relation is looked for by its ID,
// then by its name; when the map has none, it is added too.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Removes several leagues. Example: <c>new RemoveLeaguesCommand(ids)</c>.</summary>
public sealed class RemoveLeaguesCommand : ICharacterCommand
{
    private readonly HashSet<string> leagueIds;

    /// <summary>Creates the command.</summary>
    /// <param name="leagueIds">The leagues' IDs (copied). Those already gone are passed over.</param>
    public RemoveLeaguesCommand(IEnumerable<string> leagueIds)
    {
        ArgumentNullException.ThrowIfNull(leagueIds);
        this.leagueIds = new HashSet<string>(leagueIds, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public string Name => leagueIds.Count == 1 ? "Remove league" : "Remove " + leagueIds.Count + " leagues";

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        CharacterBook result = book;
        foreach (string id in leagueIds)
        {
            result = result.FindLeague(id) == null ? result : result.WithoutLeague(id);
        }

        return ReferenceEquals(result, book) ? CharacterEdit.Refused("These leagues no longer exist.") : CharacterEdit.Done(result);
    }
}

/// <summary>Adds copies of leagues (see the file header). Example: <c>new PasteLeaguesCommand(ids, copiedBook, stateIdsOfThisMap)</c>.</summary>
public sealed class PasteLeaguesCommand : ICharacterCommand
{
    private readonly CharacterBook source;
    private readonly HashSet<string> knownStates;
    private readonly Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Creates the command.</summary>
    /// <param name="leagueIds">The copied leagues' IDs.</param>
    /// <param name="source">The book they were in when they were copied.</param>
    /// <param name="knownStates">The IDs of the states of the map they are pasted in.</param>
    public PasteLeaguesCommand(IEnumerable<string> leagueIds, CharacterBook source, IEnumerable<string> knownStates)
    {
        ArgumentNullException.ThrowIfNull(leagueIds);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(knownStates);
        this.source = source;
        this.knownStates = new HashSet<string>(knownStates, StringComparer.Ordinal);
        foreach (string id in leagueIds)
        {
            if (source.FindLeague(id) != null)
            {
                newIds.TryAdd(id, StableIds.NewLeagueId());
            }
        }
    }

    /// <inheritdoc />
    public string Name => "Paste leagues";

    /// <summary>Each copied league's ID, and the ID of its copy.</summary>
    public IReadOnlyDictionary<string, string> NewIds
    {
        get { return newIds; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (newIds.Count == 0)
        {
            return CharacterEdit.Refused("There is no copied league.");
        }

        return CharacterEdit.Try(() => WithCopies(book));
    }

    private CharacterBook WithCopies(CharacterBook book)
    {
        HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (League league in book.Leagues)
        {
            taken.Add(league.Name);
        }

        CharacterBook result = book;
        foreach (KeyValuePair<string, string> pair in newIds)
        {
            League original = source.FindLeague(pair.Key)!;
            string kindId = original.KindId;
            RelationKind? kind = source.FindRelationKind(kindId);
            if (result.FindRelationKind(kindId) == null && kind != null)
            {
                RelationKind? sameName = null;
                foreach (RelationKind known in result.RelationKinds)
                {
                    sameName ??= string.Equals(known.Name, kind.Name, StringComparison.OrdinalIgnoreCase) ? known : null;
                }

                result = sameName == null ? result.WithRelationKind(kind) : result;
                kindId = sameName?.Id ?? kindId;
            }

            List<LeagueMember> members = new List<LeagueMember>(original.Members).FindAll(member => knownStates.Contains(member.StateId));
            result = result.WithLeague(new League(pair.Value, CharacterCopies.CopyName(original.Name, taken), kindId, members) { Extras = original.Extras });
        }

        return result;
    }
}
