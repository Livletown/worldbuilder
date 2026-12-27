// CharacterBookFunctions.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// functions of states and who holds them (format 1.15, spec section 3).
//   - questions: FindFunction, FunctionsOf (a state's functions),
//     HeadOf (a state's head-of-state function), HoldingsOf (a function's
//     holdings), HoldingsInOrder (the same by time), HoldingsOfCharacter, HoldersAt (who holds a function at a
//     number);
//   - changes, each giving a NEW book: WithFunction (add),
//     WithFunctionChanged, WithoutFunction (its holdings go too),
//     WithHolding, WithHoldingChanged, WithoutHolding,
//     WithoutFunctionsOfStates (when states are removed).
//
// "HOLDS AT A NUMBER" (Holding.cs): the holding's numbers cover the number
// AND the holder is alive then (LifeSpan.cs). A holding whose character
// or function is missing (kept from a file an older app changed) never
// counts.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The functions part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    private readonly List<StateFunction> functions;
    private readonly List<Holding> holdings;
    private readonly Dictionary<string, StateFunction> functionsById = new Dictionary<string, StateFunction>(StringComparer.Ordinal);

    // Built the first time they are needed, like the family indexes (CharacterBook.cs).
    private Dictionary<string, List<StateFunction>>? functionsByState;
    private Dictionary<string, List<Holding>>? holdingsByFunction;

    /// <summary>Every function of every state, in the order they were made in.</summary>
    public IReadOnlyList<StateFunction> Functions
    {
        get { return functions; }
    }

    /// <summary>Every holding (a character holding a function), in the order they were made in.</summary>
    public IReadOnlyList<Holding> Holdings
    {
        get { return holdings; }
    }

    /// <summary>Finds a function by ID.</summary>
    /// <param name="id">The function's ID (null gives null).</param>
    /// <returns>The function, or null when there is none with this ID.</returns>
    public StateFunction? FindFunction(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return functionsById.TryGetValue(id, out StateFunction? found) ? found : null;
    }

    /// <summary>Finds a holding by ID.</summary>
    /// <param name="id">The holding's ID.</param>
    /// <returns>The holding, or null when there is none with this ID.</returns>
    public Holding? FindHolding(string id)
    {
        // A plain walk: holdings are counted in hundreds or a few thousands, and this is asked once per click.
        return holdings.Find(holding => holding.Id == id);
    }

    /// <summary>The functions of one state, in the order they were made in.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>A new list (empty when the state has none).</returns>
    public List<StateFunction> FunctionsOf(string stateId)
    {
        if (functionsByState == null)
        {
            Dictionary<string, List<StateFunction>> index = new Dictionary<string, List<StateFunction>>(StringComparer.Ordinal);
            foreach (StateFunction function in functions)
            {
                if (!index.TryGetValue(function.StateId, out List<StateFunction>? list))
                {
                    list = new List<StateFunction>();
                    index.Add(function.StateId, list);
                }

                list.Add(function);
            }

            functionsByState = index;
        }

        return functionsByState.TryGetValue(stateId, out List<StateFunction>? found) ? new List<StateFunction>(found) : new List<StateFunction>();
    }

    /// <summary>The head-of-state function of a state.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>The function, or null when the state has none marked.</returns>
    public StateFunction? HeadOf(string stateId)
    {
        return FunctionsOf(stateId).Find(function => function.IsHeadOfState);
    }

    /// <summary>The holdings of one function, in the order they were made in (characters that no longer exist included).</summary>
    /// <param name="functionId">The function's ID.</param>
    /// <returns>A new list (empty when none).</returns>
    public List<Holding> HoldingsOf(string functionId)
    {
        if (holdingsByFunction == null)
        {
            Dictionary<string, List<Holding>> index = new Dictionary<string, List<Holding>>(StringComparer.Ordinal);
            foreach (Holding holding in holdings)
            {
                if (!index.TryGetValue(holding.FunctionId, out List<Holding>? list))
                {
                    list = new List<Holding>();
                    index.Add(holding.FunctionId, list);
                }

                list.Add(holding);
            }

            holdingsByFunction = index;
        }

        return holdingsByFunction.TryGetValue(functionId, out List<Holding>? found) ? new List<Holding>(found) : new List<Holding>();
    }

    /// <summary>
    /// A function's holdings in time order: earliest start first (no start
    /// = first of all), then in the order they were made.
    /// </summary>
    /// <param name="functionId">The function's ID.</param>
    /// <returns>A new list (empty when none).</returns>
    public List<Holding> HoldingsInOrder(string functionId)
    {
        List<Holding> made = HoldingsOf(functionId);

        // Where each holding stands in the order of making, to break ties.
        Dictionary<string, int> placeOf = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int place = 0; place < made.Count; place++)
        {
            placeOf[made[place].Id] = place;
        }

        // A holding with no start holds the function "from the beginning"
        // (Holding.cs), so it comes first. List.Sort is not "stable" (equal
        // items may swap), so equal starts are ordered by the order of making.
        List<Holding> sorted = new List<Holding>(made);
        sorted.Sort((a, b) =>
        {
            double first = a.Start ?? double.NegativeInfinity;
            double second = b.Start ?? double.NegativeInfinity;
            if (first != second)
            {
                return first.CompareTo(second);
            }

            return placeOf[a.Id].CompareTo(placeOf[b.Id]);
        });
        return sorted;
    }

    /// <summary>The holdings of one character, in the order they were made in.</summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>A new list (empty when none).</returns>
    public List<Holding> HoldingsOfCharacter(string characterId)
    {
        return holdings.FindAll(holding => holding.CharacterId == characterId);
    }

    /// <summary>
    /// Whether a holding counts at a number: its numbers cover it, and its
    /// holder exists and is alive then (see the file header).
    /// </summary>
    /// <param name="holding">The holding.</param>
    /// <param name="at">The number, on the history's scale.</param>
    /// <returns>True when it counts.</returns>
    public bool HoldsAt(Holding holding, double at)
    {
        ArgumentNullException.ThrowIfNull(holding);
        Character? holder = Find(holding.CharacterId);
        return holder != null && FindFunction(holding.FunctionId) != null && holding.CoversNumber(at) && LifeSpan.IsAliveAt(holder, at);
    }

    /// <summary>The people who hold a function at a number, in the order of their holdings.</summary>
    /// <param name="functionId">The function's ID.</param>
    /// <param name="at">The number, on the history's scale.</param>
    /// <returns>A new list (empty when nobody holds it then).</returns>
    public List<Character> HoldersAt(string functionId, double at)
    {
        List<Character> holders = new List<Character>();
        foreach (Holding holding in HoldingsOf(functionId))
        {
            if (HoldsAt(holding, at))
            {
                Character holder = Find(holding.CharacterId)!;
                if (!holders.Contains(holder))
                {
                    holders.Add(holder);
                }
            }
        }

        return holders;
    }

    /// <summary>A copy with one more function.</summary>
    /// <param name="function">The new function (its ID must be new).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule (FunctionRules).</exception>
    public CharacterBook WithFunction(StateFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        List<StateFunction> list = new List<StateFunction>(functions) { function };
        return Copy(characters, marriages, lineages, list, holdings);
    }

    /// <summary>A copy with several functions added at the end, all at once.</summary>
    /// <param name="added">The functions; their IDs must be new.</param>
    /// <returns>The new book (this book for an empty list).</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithFunctionsAdded(IReadOnlyCollection<StateFunction> added)
    {
        ArgumentNullException.ThrowIfNull(added);
        List<StateFunction> all = new List<StateFunction>(functions);
        all.AddRange(added);
        return added.Count == 0 ? this : Copy(characters, marriages, lineages, all, holdings);
    }

    /// <summary>A copy where one function is replaced by a changed version (same ID).</summary>
    /// <param name="function">The changed function.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no function has this ID, or the result would break a rule.</exception>
    public CharacterBook WithFunctionChanged(StateFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        int index = functions.FindIndex(known => known.Id == function.Id);
        if (index < 0)
        {
            throw new ArgumentException("No office has the ID '" + function.Id + "'.", nameof(function));
        }

        List<StateFunction> list = new List<StateFunction>(functions);
        list[index] = function;
        return Copy(characters, marriages, lineages, list, holdings);
    }

    /// <summary>A copy without one function and its holdings.</summary>
    /// <param name="functionId">The function's ID.</param>
    /// <returns>The new book (this book when there is no such function).</returns>
    public CharacterBook WithoutFunction(string functionId)
    {
        if (FindFunction(functionId) == null)
        {
            return this;
        }

        return Copy(characters, marriages, lineages, functions.FindAll(function => function.Id != functionId),
            holdings.FindAll(holding => holding.FunctionId != functionId)).WithoutClaimsWhere(claim => claim.FunctionId == functionId);
    }

    /// <summary>
    /// A copy without the functions of some states, and their holdings
    /// (the states were removed: MapEditor does it in the same undo step).
    /// </summary>
    /// <param name="stateIds">The IDs of the removed states.</param>
    /// <returns>The new book (this book when none of these states has a function).</returns>
    public CharacterBook WithoutFunctionsOfStates(ICollection<string> stateIds)
    {
        ArgumentNullException.ThrowIfNull(stateIds);
        List<StateFunction> kept = functions.FindAll(function => !stateIds.Contains(function.StateId));
        if (kept.Count == functions.Count)
        {
            return this;
        }

        HashSet<string> keptIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (StateFunction function in kept)
        {
            keptIds.Add(function.Id);
        }

        // Holdings of the removed functions go; loose holdings (kept from a file) stay as they were.
        List<Holding> keptHoldings = holdings.FindAll(holding => keptIds.Contains(holding.FunctionId) || FindFunction(holding.FunctionId) == null);
        HashSet<string> removedIds = new HashSet<string>(functionsById.Keys, StringComparer.Ordinal);
        removedIds.ExceptWith(keptIds);
        return Copy(characters, marriages, lineages, kept, keptHoldings).WithoutClaimsWhere(claim => removedIds.Contains(claim.FunctionId));
    }

    /// <summary>A copy with one more holding.</summary>
    /// <param name="holding">The new holding (its ID must be new).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule (FunctionRules).</exception>
    public CharacterBook WithHolding(Holding holding)
    {
        ArgumentNullException.ThrowIfNull(holding);
        List<Holding> list = new List<Holding>(holdings) { holding };
        return Copy(characters, marriages, lineages, functions, list);
    }

    /// <summary>A copy where one holding is replaced by a changed version (same ID).</summary>
    /// <param name="holding">The changed holding.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no holding has this ID, or the result would break a rule.</exception>
    public CharacterBook WithHoldingChanged(Holding holding)
    {
        ArgumentNullException.ThrowIfNull(holding);
        int index = holdings.FindIndex(known => known.Id == holding.Id);
        if (index < 0)
        {
            throw new ArgumentException("No holding has the ID '" + holding.Id + "'.", nameof(holding));
        }

        List<Holding> list = new List<Holding>(holdings);
        list[index] = holding;
        return Copy(characters, marriages, lineages, functions, list);
    }

    /// <summary>A copy without one holding.</summary>
    /// <param name="holdingId">The holding's ID.</param>
    /// <returns>The new book (this book when there is no such holding).</returns>
    public CharacterBook WithoutHolding(string holdingId)
    {
        if (FindHolding(holdingId) == null)
        {
            return this;
        }

        return Copy(characters, marriages, lineages, functions, holdings.FindAll(holding => holding.Id != holdingId));
    }
}
