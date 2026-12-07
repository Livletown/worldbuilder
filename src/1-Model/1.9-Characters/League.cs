// League.cs
//
// WHAT: a LEAGUE (format 1.19, spec 2.5 "a named relation joining many
// states; members join and leave at dates"), such as "the Hanseatic
// League" or "the Coalition of the West":
//   - Id ("lg-..."), Name, and the kind of relation it is (RelationKind.cs:
//     a league of kind "Alliance" colours its members as allies);
//   - Members: one LeagueMember per stay in the league: a state, the
//     number it joined at (included) and the number it left at (excluded),
//     either missing when not known. A state that leaves and joins again
//     has two entries; its stays must not overlap (RelationRules.cs).
// At a number, the members are the states whose stay covers it; each of
// them is a partner of every other.
//
// WHY A KIND (inferred, the spec only says "a named relation"): the
// relations map mode colours partners "by relation kind", so a league
// needs one to be drawn; it also lets a "coalition" be a kind of its own.
//
// It is a "record": two leagues with the same content count as equal
// (the members are compared one by one, see Equals at the end).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// One stay of a state in a league (see the file header).
/// Example: <c>new LeagueMember("st-runios") { Span = new DatedSpan(1200, null) }</c> (joined in 1200, still a member).
/// </summary>
public sealed record LeagueMember
{
    private readonly DatedSpan span = DatedSpan.Always;

    /// <summary>Creates a stay with no numbers ("always"); set Span with an initializer.</summary>
    /// <param name="stateId">The member state's ID.</param>
    /// <exception cref="ArgumentException">When the ID is empty.</exception>
    public LeagueMember(string stateId)
    {
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        StateId = stateId;
    }

    /// <summary>The member state's ID.</summary>
    public string StateId { get; }

    /// <summary>When it is a member: from joining (included) to leaving (excluded).</summary>
    /// <exception cref="ArgumentException">When set to a number that is not finite.</exception>
    public DatedSpan Span
    {
        get { return span; }
        init
        {
            if (!value.HasFiniteNumbers)
            {
                throw new ArgumentException("A member's numbers must be finite numbers.", nameof(value));
            }

            span = value;
        }
    }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;
}

/// <summary>
/// A named relation joining many states, who join and leave at numbers (see the file header).
/// Example: <c>new League("lg-1", "Hanseatic League", "rk-alliance", new[] { new LeagueMember("st-a"), new LeagueMember("st-b") })</c>.
/// </summary>
public sealed record League
{
    private readonly List<LeagueMember> members;

    /// <summary>Creates a league (the members are copied).</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewLeagueId ("lg-...").</param>
    /// <param name="name">Its name (may be empty; lists then show "(no name)").</param>
    /// <param name="kindId">The kind of relation it is ("rk-...").</param>
    /// <param name="members">Its members' stays, in the order to keep.</param>
    /// <exception cref="ArgumentException">When an ID is empty.</exception>
    public League(string id, string name, string kindId, IEnumerable<LeagueMember> members)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentException.ThrowIfNullOrEmpty(kindId);
        ArgumentNullException.ThrowIfNull(members);
        Id = id;
        Name = name;
        KindId = kindId;
        this.members = new List<LeagueMember>(members);
    }

    /// <summary>The league's unique ID ("lg-...").</summary>
    public string Id { get; }

    /// <summary>Its name, such as "Hanseatic League".</summary>
    public string Name { get; init; }

    /// <summary>The kind of relation it is ("rk-...").</summary>
    public string KindId { get; init; }

    /// <summary>Its members' stays, in the order they were added.</summary>
    public IReadOnlyList<LeagueMember> Members
    {
        get { return members; }
    }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The name for lists: the name, or "(no name)" when it is empty.</summary>
    public string ShownName
    {
        get { return Name.Length > 0 ? Name : "(no name)"; }
    }

    /// <summary>True when a state is a member at a number (one of its stays covers it).</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>True when it is a member then.</returns>
    public bool HasMemberAt(string stateId, double at)
    {
        foreach (LeagueMember member in members)
        {
            if (member.StateId == stateId && member.Span.Covers(at))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The member states at a number, each once, in the order of the list.</summary>
    /// <param name="at">The number looked at.</param>
    /// <returns>A new list of state IDs.</returns>
    public List<string> MembersAt(double at)
    {
        List<string> found = new List<string>();
        foreach (LeagueMember member in members)
        {
            if (member.Span.Covers(at) && !found.Contains(member.StateId))
            {
                found.Add(member.StateId);
            }
        }

        return found;
    }

    /// <summary>A copy with one more stay at the end of the list.</summary>
    /// <param name="member">The new stay.</param>
    /// <returns>The new league (the rules are checked when it goes into a book).</returns>
    public League WithMember(LeagueMember member)
    {
        ArgumentNullException.ThrowIfNull(member);
        List<LeagueMember> list = new List<LeagueMember>(members) { member };
        return new League(Id, Name, KindId, list) { Extras = Extras };
    }

    /// <summary>A copy where the stay at a place in the list is replaced (to set when a state left) or removed (null).</summary>
    /// <param name="index">The stay's place in Members, from 0.</param>
    /// <param name="member">The stay as it should be, or null to remove it.</param>
    /// <returns>The new league.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When there is no stay at this place.</exception>
    public League WithMemberAt(int index, LeagueMember? member)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, members.Count);
        List<LeagueMember> list = new List<LeagueMember>(members);
        if (member == null)
        {
            list.RemoveAt(index);
        }
        else
        {
            list[index] = member;
        }

        return new League(Id, Name, KindId, list) { Extras = Extras };
    }

    /// <summary>True when both leagues have the same content, members compared one by one.</summary>
    /// <param name="other">The other league.</param>
    /// <returns>True when equal.</returns>
    public bool Equals(League? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (Id != other.Id || Name != other.Name || KindId != other.KindId || !Extras.Equals(other.Extras) || members.Count != other.members.Count)
        {
            return false;
        }

        for (int i = 0; i < members.Count; i++)
        {
            if (!members[i].Equals(other.members[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A hash code that agrees with Equals (two equal leagues give the same number).</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Name, KindId, members.Count);
    }
}
