// CharacterBook.cs
//
// WHAT: every character, marriage and lineage of a map, and the family
// questions the rest of the app asks: who are this person's children,
// spouses, siblings? Like the attribute book (subset 1.3), it is never
// changed: WithAdded, WithChanged, WithRemoved... each return a NEW book.
//
// WHY NEVER CHANGED: undo keeps the book before a command and puts it back
// (MapEditorCharacters.cs in subset 1.5); nothing can change a book that
// an undo step still holds.
//
// WHY THE INDEXES ARE BUILT LATE: a new book is made at every edit; most
// edits never ask for children or marriages, so the indexes (parent ->
// children, character -> marriages) are built only the first time they are
// needed, then kept (the book never changes, so they stay right).
//
// The family questions (children, siblings, marriages) and the marriage
// changes are in another part of this class, CharacterBookFamily.cs; the lineages (dynasties and
// houses, format 1.14) in CharacterBookLineages.cs; the functions of
// states and who holds them (format 1.15) in CharacterBookFunctions.cs;
// the character attributes (format 1.16) in CharacterBookAttributes.cs;
// the state attributes and the states' values (format 1.18) in
// CharacterBookStates.cs; the relations between states and the leagues
// (format 1.19) in CharacterBookRelations.cs.
//
// MEMORY (a known trade-off): each undo step keeps a whole book, but the
// characters themselves are shared between books (they never change), so
// a book costs a list and a dictionary of references, about 100 KB for
// 5,000 characters, plus its indexes once built. Over the undo history's
// 1,000 steps this can reach a few hundred MB on a very large map; keeping
// only the changed character in each step would be lighter, if ever needed.
//
// The rules a book must follow (parents exist, nobody is their own
// ancestor...) are in CharacterRules.cs; the constructor refuses a book
// that breaks them, so a book in memory is always sound.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// The characters and marriages of a map (see the file header).
/// Example: <c>CharacterBook.Empty.WithAdded(new Character("ch-1", "Robert"))</c>.
/// </summary>
public sealed partial class CharacterBook
{
    /// <summary>A book with no character and no marriage.</summary>
    public static readonly CharacterBook Empty = new CharacterBook(new List<Character>(), new List<Marriage>(), new List<Lineage>());

    // The functions and holdings (format 1.15) are in CharacterBookFunctions.cs.

    private readonly List<Character> characters;
    private readonly List<Marriage> marriages;
    private readonly List<Lineage> lineages;
    private readonly Dictionary<string, Character> charactersById = new Dictionary<string, Character>(StringComparer.Ordinal);
    private readonly Dictionary<string, Marriage> marriagesById = new Dictionary<string, Marriage>(StringComparer.Ordinal);
    private readonly Dictionary<string, Lineage> lineagesById = new Dictionary<string, Lineage>(StringComparer.Ordinal);

    // Built the first time they are needed (see the file header).
    private Dictionary<string, List<Character>>? childrenByParent;
    private Dictionary<string, List<Marriage>>? marriagesByCharacter;

    /// <summary>Creates a book without lineages (the lists are copied).</summary>
    /// <param name="characters">The characters, in the order to keep (the order they were made in).</param>
    /// <param name="marriages">The marriages, in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule of CharacterRules (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages)
        : this(characters, marriages, new List<Lineage>())
    {
    }

    /// <summary>Creates a book (the lists are copied).</summary>
    /// <param name="characters">The characters, in the order to keep (the order they were made in).</param>
    /// <param name="marriages">The marriages, in the order to keep.</param>
    /// <param name="lineages">The lineages (dynasties and houses), in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule of CharacterRules or LineageRules (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages, IEnumerable<Lineage> lineages)
        : this(characters, marriages, lineages, new List<StateFunction>(), new List<Holding>())
    {
    }

    /// <summary>Creates a book with functions of states and their holders, without character attributes (the lists are copied).</summary>
    /// <param name="characters">The characters, in the order to keep (the order they were made in).</param>
    /// <param name="marriages">The marriages, in the order to keep.</param>
    /// <param name="lineages">The lineages (dynasties and houses), in the order to keep.</param>
    /// <param name="functions">The functions of states (format 1.15), in the order to keep.</param>
    /// <param name="holdings">Who holds which function, and when (format 1.15), in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule of CharacterRules, LineageRules or FunctionRules (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages, IEnumerable<Lineage> lineages,
        IEnumerable<StateFunction> functions, IEnumerable<Holding> holdings)
        : this(characters, marriages, lineages, functions, holdings, new List<AttributeDefinition>())
    {
    }

    /// <summary>Creates a book without state attributes (the lists are copied).</summary>
    /// <param name="characters">The characters, in the order to keep (the order they were made in).</param>
    /// <param name="marriages">The marriages, in the order to keep.</param>
    /// <param name="lineages">The lineages (dynasties and houses), in the order to keep.</param>
    /// <param name="functions">The functions of states (format 1.15), in the order to keep.</param>
    /// <param name="holdings">Who holds which function, and when (format 1.15), in the order to keep.</param>
    /// <param name="characterAttributes">The character attributes (format 1.16), in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule of CharacterRules, LineageRules, FunctionRules or CharacterAttributeRules (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages, IEnumerable<Lineage> lineages,
        IEnumerable<StateFunction> functions, IEnumerable<Holding> holdings, IEnumerable<AttributeDefinition> characterAttributes)
        : this(characters, marriages, lineages, functions, holdings, characterAttributes, new List<AttributeDefinition>(), new List<StateValue>())
    {
    }

    /// <summary>Creates a book without relations between states (the lists are copied).</summary>
    /// <param name="characters">The characters, in the order to keep (the order they were made in).</param>
    /// <param name="marriages">The marriages, in the order to keep.</param>
    /// <param name="lineages">The lineages (dynasties and houses), in the order to keep.</param>
    /// <param name="functions">The functions of states (format 1.15), in the order to keep.</param>
    /// <param name="holdings">Who holds which function, and when (format 1.15), in the order to keep.</param>
    /// <param name="characterAttributes">The character attributes (format 1.16), in the order to keep.</param>
    /// <param name="stateAttributes">The state attributes (format 1.18), in the order to keep.</param>
    /// <param name="stateValues">The states' dated values of them (format 1.18), in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule of CharacterRules, LineageRules, FunctionRules, CharacterAttributeRules or StateAttributeRules (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages, IEnumerable<Lineage> lineages,
        IEnumerable<StateFunction> functions, IEnumerable<Holding> holdings, IEnumerable<AttributeDefinition> characterAttributes,
        IEnumerable<AttributeDefinition> stateAttributes, IEnumerable<StateValue> stateValues)
        : this(characters, marriages, lineages, functions, holdings, characterAttributes, stateAttributes, stateValues,
            new List<RelationKind>(), new List<StateRelation>(), new List<League>())
    {
    }

    /// <summary>Creates a whole book (the lists are copied).</summary>
    /// <param name="characters">The characters, in the order to keep (the order they were made in).</param>
    /// <param name="marriages">The marriages, in the order to keep.</param>
    /// <param name="lineages">The lineages (dynasties and houses), in the order to keep.</param>
    /// <param name="functions">The functions of states (format 1.15), in the order to keep.</param>
    /// <param name="holdings">Who holds which function, and when (format 1.15), in the order to keep.</param>
    /// <param name="characterAttributes">The character attributes (format 1.16), in the order to keep.</param>
    /// <param name="stateAttributes">The state attributes (format 1.18), in the order to keep.</param>
    /// <param name="stateValues">The states' dated values of them (format 1.18), in the order to keep.</param>
    /// <param name="relationKinds">The kinds of relation between states (format 1.19), in the order to keep.</param>
    /// <param name="relations">The relations between two states (format 1.19), in the order to keep.</param>
    /// <param name="leagues">The leagues of states (format 1.19), in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule of CharacterRules, LineageRules, FunctionRules, CharacterAttributeRules, StateAttributeRules or RelationRules (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages, IEnumerable<Lineage> lineages,
        IEnumerable<StateFunction> functions, IEnumerable<Holding> holdings, IEnumerable<AttributeDefinition> characterAttributes,
        IEnumerable<AttributeDefinition> stateAttributes, IEnumerable<StateValue> stateValues,
        IEnumerable<RelationKind> relationKinds, IEnumerable<StateRelation> relations, IEnumerable<League> leagues)
    {
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(marriages);
        ArgumentNullException.ThrowIfNull(lineages);
        ArgumentNullException.ThrowIfNull(functions);
        ArgumentNullException.ThrowIfNull(holdings);
        ArgumentNullException.ThrowIfNull(characterAttributes);
        ArgumentNullException.ThrowIfNull(stateAttributes);
        ArgumentNullException.ThrowIfNull(stateValues);
        ArgumentNullException.ThrowIfNull(relationKinds);
        ArgumentNullException.ThrowIfNull(relations);
        ArgumentNullException.ThrowIfNull(leagues);
        this.characters = new List<Character>(characters);
        this.marriages = new List<Marriage>(marriages);
        this.lineages = new List<Lineage>(lineages);
        this.functions = new List<StateFunction>(functions);
        this.holdings = new List<Holding>(holdings);
        this.characterAttributes = new List<AttributeDefinition>(characterAttributes);
        this.stateAttributes = new List<AttributeDefinition>(stateAttributes);
        this.stateValues = new List<StateValue>(stateValues);
        this.relationKinds = new List<RelationKind>(relationKinds);
        this.relations = new List<StateRelation>(relations);
        this.leagues = new List<League>(leagues);
        List<string> problems = CharacterRules.FindProblems(this.characters, this.marriages, this.lineages);
        FunctionRules.AddProblems(this.functions, this.holdings, problems);
        CharacterAttributeRules.AddProblems(this.characterAttributes, this.characters, problems);
        StateAttributeRules.AddProblems(this.stateAttributes, this.stateValues, problems);
        RelationRules.AddProblems(this.relationKinds, this.relations, this.leagues, problems);
        if (problems.Count > 0)
        {
            throw new ArgumentException(problems[0]);
        }

        foreach (Character character in this.characters)
        {
            charactersById.Add(character.Id, character);
        }

        foreach (Marriage marriage in this.marriages)
        {
            marriagesById.Add(marriage.Id, marriage);
        }

        foreach (Lineage lineage in this.lineages)
        {
            lineagesById.Add(lineage.Id, lineage);
        }

        foreach (StateFunction function in this.functions)
        {
            functionsById.Add(function.Id, function);
        }

        foreach (AttributeDefinition attribute in this.characterAttributes)
        {
            characterAttributesById.Add(attribute.Id, attribute);
        }

        foreach (AttributeDefinition attribute in this.stateAttributes)
        {
            stateAttributesById.Add(attribute.Id, attribute);
        }

        foreach (RelationKind kind in this.relationKinds)
        {
            relationKindsById.Add(kind.Id, kind);
        }

        foreach (League league in this.leagues)
        {
            leaguesById.Add(league.Id, league);
        }
    }

    /// <summary>Every character, in the order they were made in.</summary>
    public IReadOnlyList<Character> Characters
    {
        get { return characters; }
    }

    /// <summary>Every marriage, in the order they were made in.</summary>
    public IReadOnlyList<Marriage> Marriages
    {
        get { return marriages; }
    }

    /// <summary>Every lineage, in the order they were made in.</summary>
    public IReadOnlyList<Lineage> Lineages
    {
        get { return lineages; }
    }

    /// <summary>True when the book has no character, no marriage, no lineage, no function, no holding, no character attribute, no state attribute or value, and no relation between states.</summary>
    public bool IsEmpty
    {
        get
        {
            return characters.Count == 0 && marriages.Count == 0 && lineages.Count == 0 && functions.Count == 0 && holdings.Count == 0
                && characterAttributes.Count == 0 && stateAttributes.Count == 0 && stateValues.Count == 0
                && relationKinds.Count == 0 && relations.Count == 0 && leagues.Count == 0;
        }
    }

    /// <summary>Finds a character by ID.</summary>
    /// <param name="id">The character's ID.</param>
    /// <returns>The character, or null when there is none with this ID.</returns>
    public Character? Find(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return charactersById.TryGetValue(id, out Character? found) ? found : null;
    }

    /// <summary>Finds a marriage by ID.</summary>
    /// <param name="id">The marriage's ID.</param>
    /// <returns>The marriage, or null when there is none with this ID.</returns>
    public Marriage? FindMarriage(string id)
    {
        return marriagesById.TryGetValue(id, out Marriage? found) ? found : null;
    }

    /// <summary>A copy with one more character.</summary>
    /// <param name="character">The new character (its ID must be new).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithAdded(Character character)
    {
        ArgumentNullException.ThrowIfNull(character);
        List<Character> list = new List<Character>(characters) { character };
        return Copy(list, marriages, lineages, functions, holdings);
    }

    /// <summary>A copy where one character is replaced by a changed version (same ID).</summary>
    /// <param name="character">The changed character.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no character has this ID, or the result would break a rule.</exception>
    public CharacterBook WithChanged(Character character)
    {
        ArgumentNullException.ThrowIfNull(character);
        int index = characters.FindIndex(known => known.Id == character.Id);
        if (index < 0)
        {
            throw new ArgumentException("No character has the ID '" + character.Id + "'.", nameof(character));
        }

        List<Character> list = new List<Character>(characters);
        list[index] = character;
        return Copy(list, marriages, lineages, functions, holdings);
    }

    /// <summary>
    /// A copy without one character. Every link to them goes too: they are
    /// no longer anyone's father, mother or adoptive parent, and their
    /// marriages and holdings (the functions they held) are removed. Undo
    /// brings everything back.
    /// </summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>The new book (this book when there is no such character).</returns>
    public CharacterBook WithRemoved(string characterId)
    {
        if (Find(characterId) == null)
        {
            return this;
        }

        List<Character> list = new List<Character>();
        foreach (Character character in characters)
        {
            if (character.Id != characterId)
            {
                list.Add(WithoutParent(character, characterId));
            }
        }

        List<Marriage> keptMarriages = marriages.FindAll(marriage => !marriage.Joins(characterId));
        List<Holding> keptHoldings = holdings.FindAll(holding => holding.CharacterId != characterId);
        return Copy(list, keptMarriages, lineages, functions, keptHoldings);
    }

    // The same character without the given parent (as father, mother or adoptive parent).
    private static Character WithoutParent(Character character, string parentId)
    {
        bool linked = character.AllParentIds().Contains(parentId);
        if (!linked)
        {
            return character;
        }

        List<string> adoptive = new List<string>(character.AdoptiveParentIds);
        adoptive.Remove(parentId);
        return character with
        {
            FatherId = character.FatherId == parentId ? null : character.FatherId,
            MotherId = character.MotherId == parentId ? null : character.MotherId,
            AdoptiveParentIds = adoptive,
        };
    }
}
