// LeagueCommands.cs
//
// WHAT: the commands for LEAGUES of states (format 1.19, spec 2.5: "a
// named relation joining many states; members join and leave at dates"),
// each ONE undo step:
//   - AddLeagueCommand: a new league (a name, a kind, maybe first members);
//   - ChangeLeagueCommand: the league as it should be: a new name or kind,
//     a state joining, a state leaving (its stay gets an end), a stay
//     removed; the window builds the changed league (League.WithMember,
//     League.WithMemberAt) and names the step ("Join league", "Leave
//     league"...), so Edit > Undo says what it undoes;
//   - RemoveLeagueCommand.
// The kinds and the relations between two states are in RelationCommands.cs.
//
// WHY ONE "CHANGE" COMMAND FOR JOINING AND LEAVING: a league is one small
// object; giving the whole changed league keeps a single, simple door
// that the book's rules check (RelationRules.cs: a state is never a member
// twice at once, nobody leaves before joining).

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one league. Example: <c>new AddLeagueCommand(new League(StableIds.NewLeagueId(), "Northern League", "rk-1", members))</c>.</summary>
public sealed class AddLeagueCommand : ICharacterCommand
{
    private readonly League league;

    /// <summary>Creates the command.</summary>
    /// <param name="league">The new league (a new ID, a kind that exists).</param>
    public AddLeagueCommand(League league)
    {
        ArgumentNullException.ThrowIfNull(league);
        this.league = league;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add league"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindLeague(league.Id) != null)
        {
            return CharacterEdit.Refused("A league with this ID already exists.");
        }

        if (book.FindRelationKind(league.KindId) == null)
        {
            return CharacterEdit.Refused("This kind of relation no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithLeague(league));
    }
}

/// <summary>
/// Changes a league: its name, kind or members (same ID).
/// Example: <c>new ChangeLeagueCommand(league.WithMember(new LeagueMember("st-a") { Span = new DatedSpan(1210, null) }), "Join league")</c>.
/// </summary>
public sealed class ChangeLeagueCommand : ICharacterCommand
{
    private readonly League league;
    private readonly string name;

    /// <summary>Creates the command.</summary>
    /// <param name="league">The league as it should be (the ID of an existing league).</param>
    /// <param name="name">The step's name for Edit > Undo, such as "Join league" (default "Change league").</param>
    public ChangeLeagueCommand(League league, string name = "Change league")
    {
        ArgumentNullException.ThrowIfNull(league);
        ArgumentException.ThrowIfNullOrEmpty(name);
        this.league = league;
        this.name = name;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return name; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        League? old = book.FindLeague(league.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This league no longer exists.");
        }

        if (old.Equals(league))
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        if (book.FindRelationKind(league.KindId) == null)
        {
            return CharacterEdit.Refused("This kind of relation no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithLeagueChanged(league));
    }
}

/// <summary>Removes one league. Example: <c>new RemoveLeagueCommand("lg-1")</c>.</summary>
public sealed class RemoveLeagueCommand : ICharacterCommand
{
    private readonly string leagueId;

    /// <summary>Creates the command.</summary>
    /// <param name="leagueId">The league's ID.</param>
    public RemoveLeagueCommand(string leagueId)
    {
        ArgumentException.ThrowIfNullOrEmpty(leagueId);
        this.leagueId = leagueId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove league"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindLeague(leagueId) == null)
        {
            return CharacterEdit.Refused("This league no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithoutLeague(leagueId));
    }
}
