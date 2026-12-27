// CharacterBookConstructors.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// SHORTER constructors, for a book without the lists added by later file
// versions (lineages 1.14, functions 1.15, character attributes 1.16,
// state attributes 1.18, relations 1.19, flags 1.20, claims 1.38). Each one gives
// empty lists for what it leaves out and calls the next longer one, down
// to the whole constructor in CharacterBook.cs.
//
// WHY KEPT: tests and older code build small books with only the parts
// they need; a constructor per file version keeps those calls short.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The shorter constructors of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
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

    /// <summary>Creates a book without flags of states (the lists are copied).</summary>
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
    /// <exception cref="ArgumentException">When the book breaks a rule (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages, IEnumerable<Lineage> lineages,
        IEnumerable<StateFunction> functions, IEnumerable<Holding> holdings, IEnumerable<AttributeDefinition> characterAttributes,
        IEnumerable<AttributeDefinition> stateAttributes, IEnumerable<StateValue> stateValues,
        IEnumerable<RelationKind> relationKinds, IEnumerable<StateRelation> relations, IEnumerable<League> leagues)
        : this(characters, marriages, lineages, functions, holdings, characterAttributes, stateAttributes, stateValues,
            relationKinds, relations, leagues, new List<StateFlag>())
    {
    }

    /// <summary>Creates a book without claims (the lists are copied).</summary>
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
    /// <param name="flags">The flags of states (format 1.20), in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages, IEnumerable<Lineage> lineages,
        IEnumerable<StateFunction> functions, IEnumerable<Holding> holdings, IEnumerable<AttributeDefinition> characterAttributes,
        IEnumerable<AttributeDefinition> stateAttributes, IEnumerable<StateValue> stateValues,
        IEnumerable<RelationKind> relationKinds, IEnumerable<StateRelation> relations, IEnumerable<League> leagues,
        IEnumerable<StateFlag> flags)
        : this(characters, marriages, lineages, functions, holdings, characterAttributes, stateAttributes, stateValues,
            relationKinds, relations, leagues, flags, new List<Claim>())
    {
    }
}
