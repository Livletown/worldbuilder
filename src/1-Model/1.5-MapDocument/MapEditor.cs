// MapEditor.cs
//
// WHAT: one map open for editing: its provinces and borders (a ProvinceMap
// from 1.1), its border recipes, and the undo history. Every change goes
// through Execute(command); Undo and Redo walk the history; Changed tells
// the screen what to redraw.
//
// WHY: the rules say the map changes ONLY through commands (CLAUDE.md,
// rule 6). This class is the one door: it records what each command
// touched (ProvinceMap.StartRecording), keeps it as one undo step, and
// reports the change. A MapDocument (MapDocument.cs) stays the read-only
// picture used for saving; ToDocument makes one at any moment.
//
// Border recipes (how a border was made from a rough line, step 5): when a
// command changes or removes a border, its recipe no longer describes it
// and is set aside in the undo step, to come back on undo.
//
// The background image and the change counter (for "unsaved changes" and
// autosave) are in another part of this class, MapEditorBackground.cs; the
// attributes (step 7) in MapEditorAttributes.cs.
//
// Speed: an undo step only holds the elements the command touched, so
// undo and redo cost about as much as the edit, not the whole map.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Model.MapDocument;

/// <summary>
/// A map open for editing (see the file header). Example:
/// <c>MapEditor editor = new MapEditor(); editor.Execute(new DrawLineCommand(square, 1)); editor.Undo();</c>
/// </summary>
public sealed partial class MapEditor
{
    private readonly Dictionary<string, BorderRecipe> recipes = new Dictionary<string, BorderRecipe>(StringComparer.Ordinal);
    private readonly ExtraFields extras;

    /// <summary>Creates an editor with an empty map.</summary>
    public MapEditor()
    {
        Map = new ProvinceMap();
        extras = ExtraFields.None;
    }

    /// <summary>Opens a map for editing.</summary>
    /// <param name="document">The map, for example read from a file.</param>
    /// <exception cref="ArgumentException">When the map has shape problems (see ProvinceMap.FindProblems).</exception>
    public MapEditor(MapDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Map = new ProvinceMap(document.Points, document.Borders, document.Provinces);
        foreach (BorderRecipe recipe in document.Recipes)
        {
            recipes.Add(recipe.BorderId, recipe);
        }

        extras = document.Extras;
        Background = document.Background;
        Attributes = document.Attributes;
    }

    /// <summary>Creates an editor around a map built elsewhere (for example the demo map).</summary>
    /// <param name="map">The map; from now on, change it only through this editor.</param>
    public MapEditor(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        Map = map;
        extras = ExtraFields.None;
    }

    /// <summary>Raised after every change (command, undo, redo) with what changed, for the screen.</summary>
    public event EventHandler<ProvinceChanges>? Changed;

    /// <summary>
    /// The map, to READ (draw it, find provinces). Never call its AddLine or
    /// MergeProvinces directly: such a change could not be undone.
    /// </summary>
    public ProvinceMap Map { get; }

    /// <summary>The undo and redo lists.</summary>
    public CommandHistory History { get; } = new CommandHistory();

    /// <summary>
    /// Runs a command, records it as one undo step and raises Changed.
    /// A refused command changes nothing and adds no step.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(IMapCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        Map.StartRecording();
        string? refusal;
        try
        {
            refusal = command.Apply(Map);
        }
        catch (Exception)
        {
            // A command that fails half-way must not leave half a change:
            // put back everything it touched, then let the error go on.
            PutBackAfterFailure();
            throw;
        }

        ElementStates before = Map.StopRecording();
        ElementStates after = Map.CurrentStatesOf(before);
        if (refusal != null)
        {
            // A refused command should have changed nothing; if it did
            // anyway, it is put back, so "refused" always means "unchanged".
            if (!ElementStates.AreSame(before, after))
            {
                Map.RestoreStates(before);
            }

            return CommandResult.Refused(command.Name, refusal);
        }

        if (ElementStates.AreSame(before, after))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // Values for new pieces of cut provinces, worked out before anything
        // else is stored: if this fails, the shapes are put back as for a
        // failed command, and no half-recorded step is left.
        AttributeBook attributesBefore = Attributes;
        AttributeBook attributesAfter;
        try
        {
            attributesAfter = AttributeInheritance.CopyToNewPieces(Attributes, before, after, Map);
        }
        catch (Exception)
        {
            Map.RestoreStates(before);
            throw;
        }

        List<BorderRecipe> setAside = SetAsideRecipes(before, after);
        List<BorderRecipe> made = KeepMadeRecipes(command);
        Attributes = attributesAfter;
        History.AddNew(new HistoryEntry(command.Name, before, after, setAside, made, attributesBefore, Attributes));
        ProvinceChanges changes = ElementStates.Compare(before, after);
        ChangeCount++;
        Changed?.Invoke(this, changes);
        if (!ReferenceEquals(attributesBefore, Attributes))
        {
            AttributesChanged?.Invoke(this, EventArgs.Empty);
        }

        return CommandResult.Done(command.Name, changes);
    }

    /// <summary>Undoes the most recent step, if any, and raises Changed.</summary>
    /// <returns>The name of the step undone, or null when there was nothing to undo.</returns>
    public string? Undo()
    {
        HistoryEntry? entry = History.TakeForUndo();
        if (entry == null)
        {
            return null;
        }

        ProvinceChanges changes = Map.RestoreStates(entry.Before);
        foreach (BorderRecipe recipe in entry.AddedRecipes)
        {
            recipes.Remove(recipe.BorderId);
        }

        foreach (BorderRecipe recipe in entry.RemovedRecipes)
        {
            recipes[recipe.BorderId] = recipe;
        }

        PutBackAttributesAndTell(entry.AttributesBefore, changes);
        return entry.Name;
    }

    /// <summary>Redoes the most recently undone step, if any, and raises Changed.</summary>
    /// <returns>The name of the step redone, or null when there was nothing to redo.</returns>
    public string? Redo()
    {
        HistoryEntry? entry = History.TakeForRedo();
        if (entry == null)
        {
            return null;
        }

        ProvinceChanges changes = Map.RestoreStates(entry.After);
        foreach (BorderRecipe recipe in entry.RemovedRecipes)
        {
            recipes.Remove(recipe.BorderId);
        }

        foreach (BorderRecipe recipe in entry.AddedRecipes)
        {
            recipes[recipe.BorderId] = recipe;
        }

        PutBackAttributesAndTell(entry.AttributesAfter, changes);
        return entry.Name;
    }

    /// <summary>Finds the recipe of a border (how its line was generated).</summary>
    /// <param name="borderId">The border's ID.</param>
    /// <returns>The recipe, or null when the border has none (drawn exactly, or cut by a later line).</returns>
    public BorderRecipe? FindRecipe(string borderId)
    {
        ArgumentNullException.ThrowIfNull(borderId);
        return recipes.TryGetValue(borderId, out BorderRecipe? recipe) ? recipe : null;
    }

    /// <summary>A read-only picture of the map as it is now (for saving).</summary>
    /// <returns>A new MapDocument.</returns>
    public MapDocument ToDocument()
    {
        List<BorderRecipe> recipeList = new List<BorderRecipe>(recipes.Values);
        recipeList.Sort((first, second) => string.CompareOrdinal(first.BorderId, second.BorderId));
        // Values of provinces that no longer exist (merged away, for
        // example) stay in the book, so that undo can bring them back; they
        // are left out of the saved picture.
        AttributeBook attributes = Attributes.OnlyProvinces(Map.HasProvince);
        return new MapDocument(Map.Points, Map.Borders, recipeList, Map.Provinces, extras, Background, attributes);
    }

    // Puts back what a failed command touched. If even that fails, the
    // first error matters more (it says what went wrong), so the second
    // is not allowed to replace it.
    private void PutBackAfterFailure()
    {
        ElementStates before = Map.StopRecording();
        try
        {
            Map.RestoreStates(before);
        }
        catch (Exception)
        {
            // Deliberately ignored: the caller rethrows the first error.
        }
    }

    // Stores the recipes a command made, for borders that exist now.
    private List<BorderRecipe> KeepMadeRecipes(IMapCommand command)
    {
        List<BorderRecipe> kept = new List<BorderRecipe>();
        if (command is IMakesRecipes maker)
        {
            foreach (BorderRecipe recipe in maker.MadeRecipes)
            {
                if (Map.HasBorder(recipe.BorderId))
                {
                    recipes[recipe.BorderId] = recipe;
                    kept.Add(recipe);
                }
            }
        }

        return kept;
    }

    // Takes out the recipes of borders that the command changed or removed.
    private List<BorderRecipe> SetAsideRecipes(ElementStates before, ElementStates after)
    {
        List<BorderRecipe> setAside = new List<BorderRecipe>();
        foreach (KeyValuePair<string, Border?> entry in before.Borders)
        {
            Border? now = after.Borders[entry.Key];
            bool same = entry.Value != null && now != null && ElementStates.SameBorder(entry.Value, now);
            if (!same && recipes.TryGetValue(entry.Key, out BorderRecipe? recipe))
            {
                setAside.Add(recipe);
                recipes.Remove(entry.Key);
            }
        }

        return setAside;
    }
}
