// StateFamily.cs
//
// WHAT: the parts of an attribute of kind States (format 1.12, the
// project owner's characters-and-states spec, section 2):
//   - LinkKind: a kind of link between two states that the user creates,
//     such as "substate", "vassal" or "tributary" (no kind is built in);
//   - PoliticalState: one state, such as "Burgundy", with its colour and
//     the state it lies under (its UPPER state), if any;
//   - StateLinkChange: "from this date on, the state lies under that
//     other state, as this kind of link" (or under none).
// A province's value is the ID of its own state, the smallest state it
// belongs to (like a group family's smallest group). The larger states
// follow from the links.
//
// WHY "PoliticalState" AND NOT "State": in this code, "state" already
// means "the situation at a date" (TimedAttributes.StateAt). A different
// word avoids mixing the two up.
//
// WHY STATES ARE NOT A GROUP FAMILY (the owner's choices of 6 December 2026):
//   - FREE DEPTH: a state may lie under any other state; there are no
//     named levels such as "Area" and "Region". A duchy may lie directly
//     under an empire while another lies under a kingdom under that empire;
//   - each link has a KIND, and each kind says whether the lower state is
//     drawn in its upper state's colour (yes for a substate, perhaps no for
//     a vassal, which keeps its own colour on the map);
//   - links are DATED: a state can change overlord through history.
//
// THE RULES (checked when a States attribute is built, so a broken one
// cannot exist; AttributeDefinitionStates.cs):
//   - a state lies under at most one upper state at a time, never under
//     itself, and the links never go round in a circle;
//   - a link always has a kind (an upper state without a kind, or a kind
//     without an upper state, is refused);
//   - each dated change has its own date.
//
// Favourite, last used, tags and hidden work as for groups (GroupFamily.cs),
// so the lists stay usable with thousands of states.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// A kind of link between two states, created by the user (see the file header).
/// Example: <c>new LinkKind("lk-1", "Vassal", false)</c>: a vassal keeps its own colour.
/// </summary>
public sealed class LinkKind
{
    /// <summary>Creates a kind of link.</summary>
    /// <param name="id">Its stable ID, for example from <see cref="StableIds.NewLinkKindId"/>.</param>
    /// <param name="name">The name shown to the user, such as "Substate".</param>
    /// <param name="drawnInUpperColour">True when a state linked this way is drawn in its upper state's colour.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    public LinkKind(string id, string name, bool drawnInUpperColour, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        DrawnInUpperColour = drawnInUpperColour;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The kind's stable ID.</summary>
    public string Id { get; }

    /// <summary>The name shown to the user.</summary>
    public string Name { get; }

    /// <summary>
    /// True when a state linked this way is drawn in its upper state's
    /// colour on the map modes above it (a substate); false when it keeps
    /// its own colour (perhaps a vassal).
    /// </summary>
    public bool DrawnInUpperColour { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>True when two kinds say exactly the same thing.</summary>
    /// <param name="other">The other kind.</param>
    /// <returns>True when every part is the same.</returns>
    public bool SameAs(LinkKind other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id && Name == other.Name && DrawnInUpperColour == other.DrawnInUpperColour
            && ReferenceEquals(Extras, other.Extras);
    }
}

/// <summary>
/// "From this date on, the state lies under this upper state, as this kind
/// of link" (or under none, when both are null). Example:
/// <c>new StateLinkChange("dt-1477", "st-france", "lk-substate")</c>.
/// Subset 1.3 knows dates by ID only; subset 1.4 knows their order.
/// </summary>
public sealed class StateLinkChange
{
    /// <summary>Creates a change.</summary>
    /// <param name="dateId">The ID of the date it starts at.</param>
    /// <param name="upperId">The upper state from then on, or null for none (independent).</param>
    /// <param name="kindId">The kind of link, or null when there is no upper state.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    public StateLinkChange(string dateId, string? upperId, string? kindId, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(dateId);
        DateId = dateId;
        UpperId = upperId;
        KindId = kindId;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The ID of the date the change starts at.</summary>
    public string DateId { get; }

    /// <summary>The upper state from that date on, or null for none.</summary>
    public string? UpperId { get; }

    /// <summary>The kind of link from that date on, or null when there is no upper state.</summary>
    public string? KindId { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>True when two changes say exactly the same thing.</summary>
    /// <param name="other">The other change.</param>
    /// <returns>True when every part is the same.</returns>
    public bool SameAs(StateLinkChange other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return DateId == other.DateId && UpperId == other.UpperId && KindId == other.KindId && ReferenceEquals(Extras, other.Extras);
    }
}

/// <summary>
/// One state, perhaps under an upper state (see the file header).
/// Example: <c>new PoliticalState("st-1", "Burgundy", colour, "st-france", "lk-vassal")</c>.
/// </summary>
public sealed class PoliticalState
{
    /// <summary>Creates a state.</summary>
    /// <param name="id">Its stable ID, for example from <see cref="StableIds.NewStateId"/>.</param>
    /// <param name="name">The name shown to the user.</param>
    /// <param name="colour">Its colour on the map.</param>
    /// <param name="upperId">The state it lies under at the start (before any dated change), or null for none.</param>
    /// <param name="kindId">The kind of that link, or null when there is no upper state.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    /// <param name="favourite">True when the user starred it (shown first in the lists).</param>
    /// <param name="lastUsed">When it was last used: bigger is more recent, 0 means never (as for groups).</param>
    /// <param name="tags">Its tags (cleaned by <see cref="TagList.Clean"/>); null means none.</param>
    /// <param name="hidden">True when it is left out of the lists.</param>
    /// <param name="linkChanges">Its dated link changes; null means none.</param>
    public PoliticalState(string id, string name, MapColour colour, string? upperId, string? kindId, ExtraFields? extras = null,
        bool favourite = false, int lastUsed = 0, IEnumerable<string>? tags = null, bool hidden = false,
        IEnumerable<StateLinkChange>? linkChanges = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        Colour = colour;
        UpperId = upperId;
        KindId = kindId;
        Extras = extras ?? ExtraFields.None;
        Favourite = favourite;
        LastUsed = Math.Max(0, lastUsed);
        Tags = TagList.Clean(tags);
        Hidden = hidden;
        LinkChanges = linkChanges == null ? new List<StateLinkChange>() : new List<StateLinkChange>(linkChanges);
    }

    /// <summary>The state's stable ID.</summary>
    public string Id { get; }

    /// <summary>The name shown to the user.</summary>
    public string Name { get; }

    /// <summary>Its colour on the map.</summary>
    public MapColour Colour { get; }

    /// <summary>
    /// The state it lies under, or null. In the stored attribute, this is
    /// the link at the start (before the first dated change); in an
    /// attribute worked out at a date (subset 1.4), the link of that date.
    /// </summary>
    public string? UpperId { get; }

    /// <summary>The kind of the link to <see cref="UpperId"/>, or null when there is none.</summary>
    public string? KindId { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>True when the user starred it: the lists show it first.</summary>
    public bool Favourite { get; }

    /// <summary>When provinces were last put in it: bigger is more recent, 0 means never.</summary>
    public int LastUsed { get; }

    /// <summary>Its tags, for example "draft".</summary>
    public IReadOnlyList<string> Tags { get; }

    /// <summary>True when it is left out of the lists; it is still drawn on the map.</summary>
    public bool Hidden { get; }

    /// <summary>Its dated link changes: from each change's date on, that change's link holds instead.</summary>
    public IReadOnlyList<StateLinkChange> LinkChanges { get; }

    /// <summary>A copy with another name.</summary>
    /// <param name="name">The new name.</param>
    /// <returns>The copy.</returns>
    public PoliticalState WithName(string name)
    {
        return new PoliticalState(Id, name, Colour, UpperId, KindId, Extras, Favourite, LastUsed, Tags, Hidden, LinkChanges);
    }

    /// <summary>A copy with another colour.</summary>
    /// <param name="colour">The new colour.</param>
    /// <returns>The copy.</returns>
    public PoliticalState WithColour(MapColour colour)
    {
        return new PoliticalState(Id, Name, colour, UpperId, KindId, Extras, Favourite, LastUsed, Tags, Hidden, LinkChanges);
    }

    /// <summary>A copy with another link at the start (or in an attribute worked out at a date, at that date).</summary>
    /// <param name="upperId">The upper state, or null for none.</param>
    /// <param name="kindId">The kind of link, or null when there is no upper state.</param>
    /// <returns>The copy; its dated changes stay.</returns>
    public PoliticalState WithLink(string? upperId, string? kindId)
    {
        return new PoliticalState(Id, Name, Colour, upperId, kindId, Extras, Favourite, LastUsed, Tags, Hidden, LinkChanges);
    }

    /// <summary>A copy with other dated link changes.</summary>
    /// <param name="changes">The new changes.</param>
    /// <returns>The copy.</returns>
    public PoliticalState WithLinkChanges(IEnumerable<StateLinkChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        return new PoliticalState(Id, Name, Colour, UpperId, KindId, Extras, Favourite, LastUsed, Tags, Hidden, changes);
    }

    /// <summary>A copy starred, or not.</summary>
    /// <param name="favourite">True for a favourite.</param>
    /// <returns>The copy.</returns>
    public PoliticalState WithFavourite(bool favourite)
    {
        return new PoliticalState(Id, Name, Colour, UpperId, KindId, Extras, favourite, LastUsed, Tags, Hidden, LinkChanges);
    }

    /// <summary>A copy with another "last used" counter.</summary>
    /// <param name="lastUsed">The new counter (bigger is more recent).</param>
    /// <returns>The copy.</returns>
    public PoliticalState WithLastUsed(int lastUsed)
    {
        return new PoliticalState(Id, Name, Colour, UpperId, KindId, Extras, Favourite, lastUsed, Tags, Hidden, LinkChanges);
    }

    /// <summary>A copy with other tags, and hidden or not.</summary>
    /// <param name="tags">The new tags.</param>
    /// <param name="hidden">True to leave it out of the lists.</param>
    /// <returns>The copy.</returns>
    public PoliticalState WithLabels(IEnumerable<string> tags, bool hidden)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return new PoliticalState(Id, Name, Colour, UpperId, KindId, Extras, Favourite, LastUsed, tags, hidden, LinkChanges);
    }

    /// <summary>True when two states say exactly the same thing.</summary>
    /// <param name="other">The other state.</param>
    /// <returns>True when every part is the same.</returns>
    public bool SameAs(PoliticalState other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Id != other.Id || Name != other.Name || Colour != other.Colour || UpperId != other.UpperId || KindId != other.KindId
            || !ReferenceEquals(Extras, other.Extras) || Favourite != other.Favourite || LastUsed != other.LastUsed
            || !TagList.Same(Tags, other.Tags) || Hidden != other.Hidden || LinkChanges.Count != other.LinkChanges.Count)
        {
            return false;
        }

        for (int i = 0; i < LinkChanges.Count; i++)
        {
            if (!LinkChanges[i].SameAs(other.LinkChanges[i]))
            {
                return false;
            }
        }

        return true;
    }
}
