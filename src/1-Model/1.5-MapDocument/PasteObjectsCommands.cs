// PasteObjectsCommands.cs
//
// WHAT: "Paste" in the lists of states and of attributes (0.58.0), each ONE
// undo step:
//   - PasteStatesCommand: copies of states, with their colour, tags, links,
//     functions (without the people who held them) and attribute values;
//   - PasteAttributesCommand: copies of attributes (AttributeCopies.cs).
// Characters and lineages are pasted with AddFamilyCommand, from copies
// made by CharacterCopies (subset 1.9).
//
// WHAT A COPIED STATE DOES NOT GET: provinces (each belongs to one state
// only), relations, leagues and flags (their pictures are files beside the
// map). A link to a state that is neither copied nor in the target map is
// dropped, and so are links at dates the target map does not have. The kind of
// link is looked for by its ID, then by its name.
//
// WHY A COMMAND ON THE HISTORY: states and attributes are stored with their
// dated changes; a command on the date shown would lose those.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds copies of states to a States attribute (see the file header). Example: <c>new PasteStatesCommand(copiedStates, copiedBook, "at-1", ids)</c>.</summary>
public sealed class PasteStatesCommand : IStatesAndCharactersCommand
{
    private readonly AttributeDefinition source;
    private readonly CharacterBook sourceBook;
    private readonly string targetId;
    private readonly Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Creates the command.</summary>
    /// <param name="source">The States attribute the states were copied from, as stored then.</param>
    /// <param name="sourceBook">The characters of that map then (it holds the functions and values of states).</param>
    /// <param name="targetId">The States attribute they are pasted in.</param>
    /// <param name="stateIds">The copied states' IDs.</param>
    public PasteStatesCommand(AttributeDefinition source, CharacterBook sourceBook, string targetId, IEnumerable<string> stateIds)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sourceBook);
        ArgumentNullException.ThrowIfNull(targetId);
        ArgumentNullException.ThrowIfNull(stateIds);
        this.source = source;
        this.sourceBook = sourceBook;
        this.targetId = targetId;
        foreach (string id in stateIds)
        {
            if (source.FindState(id) != null)
            {
                newIds.TryAdd(id, StableIds.NewStateId());
            }
        }
    }

    /// <inheritdoc />
    public string Name => "Paste states";

    /// <summary>Each copied state's ID, and the ID of its copy.</summary>
    public IReadOnlyDictionary<string, string> NewIds
    {
        get { return newIds; }
    }

    /// <inheritdoc />
    public StatesAndCharactersEdit Apply(TimedAttributes history, CharacterBook characters)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(characters);
        AttributeDefinition? target = history.Starting.Find(targetId);
        if (target == null || target.Kind != AttributeKind.States)
        {
            return StatesAndCharactersEdit.Refused("This States attribute no longer exists.");
        }

        if (newIds.Count == 0)
        {
            return StatesAndCharactersEdit.Refused("There is no copied state.");
        }

        HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> takenLong = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PoliticalState state in target.States)
        {
            taken.Add(state.Name);
            takenLong.Add(state.WrittenLongName);
        }

        List<PoliticalState> states = new List<PoliticalState>(target.States);
        foreach (KeyValuePair<string, string> pair in newIds)
        {
            PoliticalState original = source.FindState(pair.Key)!;
            // A long name written by hand gets its own " (copy)"; one made from the title follows the short name.
            PoliticalState renamed = original.WithNames(CharacterCopies.CopyName(original.Name, taken), original.Title,
                CharacterCopies.CopyName(original.WrittenLongName, takenLong));
            states.Add(CopyOf(renamed, pair.Value, target, history.Timeline));
        }

        try
        {
            TimedAttributes after = history.WithStoredAttribute(target.WithStates(target.LinkKinds, states));
            return StatesAndCharactersEdit.Done(after, WithFunctionsAndValues(characters));
        }
        catch (ArgumentException broken)
        {
            return StatesAndCharactersEdit.Refused(broken.Message);
        }
    }

    private PoliticalState CopyOf(PoliticalState state, string newId, AttributeDefinition target, Timeline timeline)
    {
        List<StateLinkChange> changes = new List<StateLinkChange>();
        foreach (StateLinkChange change in state.LinkChanges)
        {
            if (timeline.Find(change.DateId) != null)
            {
                string? thenKind = KindFor(change.KindId, target);
                string? thenUpper = thenKind == null ? null : UpperFor(change.UpperId, target);
                changes.Add(new StateLinkChange(change.DateId, thenUpper, thenUpper == null ? null : thenKind, change.Extras));
            }
        }

        // A state above needs a kind of link, and the reverse: without one, neither is kept.
        string? kind = KindFor(state.KindId, target);
        string? upper = kind == null ? null : UpperFor(state.UpperId, target);
        return new PoliticalState(newId, state.Name, state.Colour, upper, upper == null ? null : kind, state.Extras, state.Favourite, 0,
            state.Tags, state.Hidden, changes, state.Title, state.WrittenLongName);
    }

    // The state a copy lies under: the copy of the original's, the original's own, or none.
    private string? UpperFor(string? upperId, AttributeDefinition target)
    {
        if (upperId == null)
        {
            return null;
        }

        if (newIds.TryGetValue(upperId, out string? copy))
        {
            return copy;
        }

        return target.FindState(upperId) != null ? upperId : null;
    }

    // The kind of link in the target: the same one, one of the same name, or none.
    private string? KindFor(string? kindId, AttributeDefinition target)
    {
        if (kindId == null)
        {
            return null;
        }

        if (target.FindLinkKind(kindId) != null)
        {
            return kindId;
        }

        string? name = source.FindLinkKind(kindId)?.Name;
        foreach (LinkKind kind in target.LinkKinds)
        {
            if (kind.Name == name)
            {
                return kind.Id;
            }
        }

        return null;
    }

    private CharacterBook WithFunctionsAndValues(CharacterBook book)
    {
        List<StateFunction> functions = new List<StateFunction>();
        foreach (StateFunction function in sourceBook.Functions)
        {
            if (newIds.TryGetValue(function.StateId, out string? stateId))
            {
                functions.Add(new StateFunction(StableIds.NewFunctionId(), stateId, function.Name)
                {
                    Seats = function.Seats,
                    IsHeadOfState = function.IsHeadOfState,
                    Parliament = function.Parliament,
                    Law = function.Law,
                    NumbersNamesChoice = function.NumbersNamesChoice,
                    Extras = function.Extras,
                });
            }
        }

        List<StateValue> values = new List<StateValue>();
        foreach (StateValue value in sourceBook.StateValues)
        {
            AttributeDefinition? attribute = book.FindStateAttribute(value.AttributeId);
            if (newIds.TryGetValue(value.StateId, out string? stateId) && attribute != null && value.Value.Fits(attribute))
            {
                values.Add(new StateValue(stateId, value.AttributeId, value.From, value.Value) { Extras = value.Extras });
            }
        }

        return book.WithFunctionsAdded(functions).WithStateValuesAdded(values);
    }
}

/// <summary>Adds copies of attributes to the map (see the file header). Example: <c>new PasteAttributesCommand(copiedDefinitions)</c>.</summary>
public sealed class PasteAttributesCommand : IStatesAndCharactersCommand
{
    private readonly List<AttributeDefinition> sources;
    private readonly Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Creates the command.</summary>
    /// <param name="sources">The attributes, as stored when they were copied.</param>
    public PasteAttributesCommand(IEnumerable<AttributeDefinition> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        this.sources = new List<AttributeDefinition>(sources);
    }

    /// <inheritdoc />
    public string Name => "Paste attributes";

    /// <summary>Each copied attribute's ID, and the ID of its copy (filled when the command has run).</summary>
    public IReadOnlyDictionary<string, string> NewIds
    {
        get { return newIds; }
    }

    /// <inheritdoc />
    public StatesAndCharactersEdit Apply(TimedAttributes history, CharacterBook characters)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(characters);
        newIds.Clear();
        HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (AttributeDefinition attribute in history.Starting.Attributes)
        {
            taken.Add(attribute.Name);
        }

        try
        {
            AttributeBook book = history.Starting;
            foreach (AttributeDefinition source in sources)
            {
                AttributeDefinition copy = AttributeCopies.Make(source, CharacterCopies.CopyName(source.Name, taken), id => history.Timeline.Find(id) != null);
                newIds[source.Id] = copy.Id;
                book = book.WithNewAttribute(copy);
            }

            return StatesAndCharactersEdit.Done(new TimedAttributes(book, history.Timeline, history.Log), characters);
        }
        catch (ArgumentException broken)
        {
            return StatesAndCharactersEdit.Refused(broken.Message);
        }
    }
}
