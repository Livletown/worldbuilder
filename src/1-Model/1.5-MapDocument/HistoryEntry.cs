// HistoryEntry.cs
//
// WHAT: one step of the undo history: the command's name, the touched
// elements before and after, the border recipes the command set aside,
// and the recipes it made (step 5: styled lines), (step 7) the
// attribute book before and after (since step 9: the attributes with their
// history, TimedAttributes), and (step 7b) the rivers and cities before and after.
//
// WHY: undo puts "Before" back, redo puts "After" back (ProvinceMap.RestoreStates).
// Only touched elements are kept, so a step is small whatever the map's size.
// The attribute books are never changed (AttributeBook.cs) and share most of
// their memory, so keeping two per step is cheap; for a step that did not
// touch attributes, both are the same object.
//
// BACKGROUND IMAGES (after 0.18.0, the project owner's request: Ctrl+Z must
// take back adding or removing an image): a step may also hold the
// background images before and after it (BackgroundsBefore/After). For the
// other steps both are null: the images did not change.
//
// CHARACTERS (format 1.13): a step may also hold the book of characters
// before and after it (CharactersBefore/After); null for steps that did
// not change them.
//
// HISTORY TEXTS (format 1.25): likewise NotesBefore/NotesAfter, null for
// steps that did not change the texts written for the dates; and
// TimelineBefore/TimelineAfter (format 1.26) for the timeline.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>One undoable step (see the file header).</summary>
public sealed class HistoryEntry
{
    /// <summary>Creates a step.</summary>
    /// <param name="name">The command's name, for example "Draw line".</param>
    /// <param name="before">The touched elements before the command.</param>
    /// <param name="after">The same elements after it.</param>
    /// <param name="removedRecipes">Recipes of borders the command changed or removed (set aside, put back on undo).</param>
    /// <param name="addedRecipes">Recipes the command made (taken out on undo, back on redo); null means none.</param>
    /// <param name="attributesBefore">The attribute book before the command (required: undo puts it back).</param>
    /// <param name="attributesAfter">The attribute book after it (the same object when the command did not touch attributes).</param>
    /// <param name="featuresBefore">The rivers and cities before the command (required: undo puts them back).</param>
    /// <param name="featuresAfter">The rivers and cities after it (the same object when the command did not touch them).</param>
    public HistoryEntry(string name, ElementStates before, ElementStates after, IReadOnlyList<BorderRecipe> removedRecipes,
        IReadOnlyList<BorderRecipe>? addedRecipes, TimedAttributes attributesBefore, TimedAttributes attributesAfter,
        MapFeatures featuresBefore, MapFeatures featuresAfter)
    {
        ArgumentNullException.ThrowIfNull(attributesBefore);
        ArgumentNullException.ThrowIfNull(attributesAfter);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(removedRecipes);
        Name = name;
        Before = before;
        After = after;
        RemovedRecipes = new List<BorderRecipe>(removedRecipes);
        AddedRecipes = addedRecipes == null ? new List<BorderRecipe>() : new List<BorderRecipe>(addedRecipes);
        AttributesBefore = attributesBefore;
        AttributesAfter = attributesAfter;
        ArgumentNullException.ThrowIfNull(featuresBefore);
        ArgumentNullException.ThrowIfNull(featuresAfter);
        FeaturesBefore = featuresBefore;
        FeaturesAfter = featuresAfter;
    }

    /// <summary>The command's name.</summary>
    public string Name { get; }

    /// <summary>The touched elements before the command.</summary>
    public ElementStates Before { get; }

    /// <summary>The same elements after the command.</summary>
    public ElementStates After { get; }

    /// <summary>Recipes set aside because their border changed or disappeared.</summary>
    public IReadOnlyList<BorderRecipe> RemovedRecipes { get; }

    /// <summary>Recipes the command made for the borders it generated.</summary>
    public IReadOnlyList<BorderRecipe> AddedRecipes { get; }

    /// <summary>The attributes, values, dates and dated values before the command (put back by undo).</summary>
    public TimedAttributes AttributesBefore { get; }

    /// <summary>The attributes, values, dates and dated values after the command (put back by redo).</summary>
    public TimedAttributes AttributesAfter { get; }

    /// <summary>The rivers and cities before the command (put back by undo).</summary>
    public MapFeatures FeaturesBefore { get; }

    /// <summary>The rivers and cities after the command (put back by redo).</summary>
    public MapFeatures FeaturesAfter { get; }

    /// <summary>The background images before the step (put back by undo), or null when the step did not change them.</summary>
    public BackgroundSet? BackgroundsBefore { get; init; }

    /// <summary>The background images after the step (put back by redo), or null when the step did not change them.</summary>
    public BackgroundSet? BackgroundsAfter { get; init; }

    /// <summary>The characters and marriages before the step (put back by undo), or null when the step did not change them.</summary>
    public CharacterBook? CharactersBefore { get; init; }

    /// <summary>The characters and marriages after the step (put back by redo), or null when the step did not change them.</summary>
    public CharacterBook? CharactersAfter { get; init; }

    /// <summary>The history texts before the step (put back by undo), or null when the step did not change them.</summary>
    public HistoryNotes? NotesBefore { get; init; }

    /// <summary>The history texts after the step (put back by redo), or null when the step did not change them.</summary>
    public HistoryNotes? NotesAfter { get; init; }

    /// <summary>The folders of the lists before the step (put back by undo), or null when the step did not change them (format 1.30).</summary>
    public FolderBook? FoldersBefore { get; internal set; }

    /// <summary>The folders of the lists after the step (put back by redo), or null when the step did not change them.</summary>
    public FolderBook? FoldersAfter { get; internal set; }

    /// <summary>The Cartography layer before the step (undo puts back its drawings), or null when the step did not change it.</summary>
    public CartographyBook? CartographyBefore { get; init; }

    /// <summary>The Cartography layer after the step (redo puts back its drawings), or null when the step did not change it.</summary>
    public CartographyBook? CartographyAfter { get; init; }

    /// <summary>The timeline before the step (put back by undo), or null when the step did not change it.</summary>
    public TimelineBook? TimelineBefore { get; init; }

    /// <summary>The timeline after the step (put back by redo), or null when the step did not change it.</summary>
    public TimelineBook? TimelineAfter { get; init; }

    /// <summary>The countries of the election simulator before the step (put back by undo), or null when the step did not change them (format 1.37).</summary>
    public SocietyBook? SocietiesBefore { get; init; }

    /// <summary>The countries of the election simulator after the step (put back by redo), or null when the step did not change them.</summary>
    public SocietyBook? SocietiesAfter { get; init; }
}
