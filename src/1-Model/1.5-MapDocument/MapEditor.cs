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
// attributes (step 7) in MapEditorAttributes.cs; the rivers and cities
// (step 7b) in MapEditorFeatures.cs; the characters (format 1.13) in
// MapEditorCharacters.cs; the history texts (format 1.25) in
// MapEditorNotes.cs; the timeline (format 1.26) in MapEditorTimeline.cs. Map commands and feature commands are
// both run by Run (below), so they are recorded in exactly the same way.
//
// Speed: an undo step only holds the elements the command touched, so
// undo and redo cost about as much as the edit, not the whole map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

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
        OtherBackgrounds = document.OtherBackgrounds;
        Look = document.Look;
        Timed = document.Time;
        Features = document.Features;
        Characters = document.Characters;
        Notes = document.Notes;
        TimelineBook = document.TimelineBook;
        Folders = document.Folders;  // MapEditorFolders.cs
        Cartography = document.Cartography;  // MapEditorCartography.cs
        Societies = document.Societies;  // MapEditorElections.cs
        ViewMode = document.ViewMode;  // MapEditorViewMode.cs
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
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        return Run(command.Name, command, null);
    }

    // Runs a map command or a feature command (exactly one of the two is
    // given), records it as one undo step and raises the change events.
    private CommandResult Run(string name, IMapCommand? mapCommand, IFeatureCommand? featureCommand)
    {
        Map.StartRecording();
        string? refusal;
        MapFeatures featuresAfter = Features;
        try
        {
            if (mapCommand != null)
            {
                refusal = mapCommand.Apply(Map);
            }
            else
            {
                FeatureEdit edit = featureCommand!.Apply(Features, Map);
                refusal = edit.RefusalReason;
                featuresAfter = edit.Features ?? Features;
            }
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

            return CommandResult.Refused(name, refusal);
        }

        bool featuresChanged = !ReferenceEquals(featuresAfter, Features);
        // "Freeze routes" only gives borders new recipes: it changes no shape
        // but is still a step (only that command: others that change nothing
        // stay refused, even when they made recipes).
        bool routesFrozen = mapCommand is FreezeRoutesCommand freeze && freeze.FrozenCount > 0;
        if (ElementStates.AreSame(before, after) && !featuresChanged && !routesFrozen)
        {
            return CommandResult.Refused(name, "Nothing changed.");
        }

        // Values for new pieces of cut provinces, worked out before anything
        // else is stored: if this fails, the shapes are put back as for a
        // failed command, and no half-recorded step is left.
        // "theCommand" is whichever of the two was run (one is always null).
        // Both kinds may promise IMakesRecipes or ICopiesValues, so the helpers
        // below take it as a plain object and check those promises.
        object? theCommand = mapCommand != null ? mapCommand : featureCommand;
        TimedAttributes attributesBefore = Timed;
        TimedAttributes attributesAfter;
        try
        {
            attributesAfter = AttributeInheritance.CopyToNewPieces(Timed, before, after, Map);
            attributesAfter = AttributeInheritance.CopyAsked(attributesAfter, theCommand, Map);
        }
        catch (Exception)
        {
            Map.RestoreStates(before);
            throw;
        }

        List<BorderRecipe> setAside = SetAsideRecipes(before, after);
        List<BorderRecipe> made = KeepMadeRecipes(theCommand, setAside);
        made.AddRange(KeepPieceRecipes(before, after, setAside));
        MapFeatures featuresBefore = Features;
        Timed = attributesAfter;
        Features = featuresAfter;
        History.AddNew(new HistoryEntry(name, before, after, setAside, made, attributesBefore, Timed, featuresBefore, Features));
        ProvinceChanges changes = ElementStates.Compare(before, after);
        ChangeCount++;
        Changed?.Invoke(this, changes);
        if (!ReferenceEquals(attributesBefore, Timed))
        {
            AttributesChanged?.Invoke(this, EventArgs.Empty);
        }

        if (featuresChanged)
        {
            FeaturesChanged?.Invoke(this, EventArgs.Empty);
        }

        return CommandResult.Done(name, changes);
    }

    /// <summary>Undoes the most recent step, if any, and raises Changed.</summary>
    /// <returns>The name of the step undone, or null when there was nothing to undo.</returns>
    public string? Undo()
    {
        if (StopsInViewMode())
        {
            return null;  // view mode: nothing is undone or redone (MapEditorViewMode.cs)
        }

        StartUndoOrRedo();  // MapEditorNotes.cs: typing still in the history panel goes in first
        try
        {
            return UndoStep();
        }
        finally
        {
            EndUndoOrRedo();
        }
    }

    // The undo itself (see Undo).
    private string? UndoStep()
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

        // The characters are put back BEFORE anyone is told, so no listener
        // sees the new shapes with the old characters; they are told after.
        if (entry.CharactersBefore != null)
        {
            Characters = entry.CharactersBefore;
        }

        Folders = entry.FoldersBefore ?? Folders;  // for the same reason

        PutBackAndTell(entry.AttributesBefore, entry.FeaturesBefore, changes);
        if (entry.BackgroundsBefore != null)
        {
            PutBackgrounds(entry.BackgroundsBefore);  // a step that changed the background images
        }

        if (entry.CharactersBefore != null)
        {
            CharactersChanged?.Invoke(this, EventArgs.Empty);  // a step that changed the characters
        }

        PutBackCartography(entry.CartographyBefore);  // only for a step that changed the drawings
        PutBackNotes(entry.NotesBefore);  // only for a step that changed the history texts
        PutBackTimeline(entry.TimelineBefore);  // only for a step that changed the timeline
        PutBackSocieties(entry.SocietiesBefore);  // only for a step that changed the election simulator
        TellFoldersIfChanged(entry.FoldersBefore);  // only for a step that changed the folders of the lists
        return entry.Name;
    }

    /// <summary>Redoes the most recently undone step, if any, and raises Changed.</summary>
    /// <returns>The name of the step redone, or null when there was nothing to redo.</returns>
    public string? Redo()
    {
        if (StopsInViewMode())
        {
            return null;  // view mode: nothing is undone or redone (MapEditorViewMode.cs)
        }

        StartUndoOrRedo();  // MapEditorNotes.cs: typing still in the history panel goes in first
        try
        {
            return RedoStep();
        }
        finally
        {
            EndUndoOrRedo();
        }
    }

    // The redo itself (see Redo).
    private string? RedoStep()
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

        // The characters are put back BEFORE anyone is told, so no listener
        // sees the new shapes with the old characters; they are told after.
        if (entry.CharactersAfter != null)
        {
            Characters = entry.CharactersAfter;
        }

        Folders = entry.FoldersAfter ?? Folders;  // for the same reason

        PutBackAndTell(entry.AttributesAfter, entry.FeaturesAfter, changes);
        if (entry.BackgroundsAfter != null)
        {
            PutBackgrounds(entry.BackgroundsAfter);
        }

        if (entry.CharactersAfter != null)
        {
            CharactersChanged?.Invoke(this, EventArgs.Empty);  // a step that changed the characters
        }

        PutBackCartography(entry.CartographyAfter);  // only for a step that changed the drawings
        PutBackNotes(entry.NotesAfter);  // only for a step that changed the history texts
        PutBackTimeline(entry.TimelineAfter);  // only for a step that changed the timeline
        PutBackSocieties(entry.SocietiesAfter);  // only for a step that changed the election simulator
        TellFoldersIfChanged(entry.FoldersAfter);  // only for a step that changed the folders of the lists
        return entry.Name;
    }

    /// <summary>A read-only picture of the map as it is now (for saving).</summary>
    /// <returns>A new MapDocument.</returns>
    public MapDocument ToDocument()
    {
        List<BorderRecipe> recipeList = new List<BorderRecipe>(recipes.Values);
        recipeList.Sort((first, second) => string.CompareOrdinal(first.BorderId, second.BorderId));
        // Values of provinces or cities that no longer exist (merged away
        // or deleted, for example) stay in the book, so that undo can bring
        // them back; they are left out of the saved picture. Since step 10c
        // cities have values too.
        MapFeatures features = Features;
        TimedAttributes attributes = Timed.OnlyProvinces(id => Map.HasProvince(id) || features.FindCity(id) != null);
        // Channel records are kept in memory only (ShapeRecord.cs).
        return new MapDocument(Map.Points, Map.Borders, recipeList, Map.Provinces, extras, Background, attributes.Starting,
            Features.WithoutRecords(), attributes.Timeline, attributes.Log, OtherBackgrounds, Look, Characters, Notes,
            TimelineBook, ViewMode, Folders, Cartography, Societies);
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
}
