// River.cs
//
// WHAT: a river (step 7b): a named line on the map that is not a province
// border, with its effects on the provinces around it (RiverEffects.cs).
// Like a styled border, it keeps both its final line and, when it was
// drawn with a terrain style, its recipe (the rough line drawn by the user,
// the style, roughness and seed: decision 8b).
//
// The recipe is a BorderRecipe (subset 1.2) whose "BorderId" is the river's
// own ID: the recipe of a river and of a border hold the same things, and
// the file writes them the same way.
//
// A river that changed shapes (a split, a water channel) also remembers, in
// memory only, what it needs to take that change back (ShapeRecord.cs).
//
// A river is never changed: the With... methods make a new one. That keeps
// undo simple (MapFeatures.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A river. Example: <c>new River(StableIds.NewRiverId(), "Aulne", line, null, RiverEffects.None)</c>.
/// </summary>
public sealed class River
{
    /// <summary>Creates a river (the line is copied).</summary>
    /// <param name="id">Its ID, for example from <see cref="StableIds.NewRiverId"/>.</param>
    /// <param name="name">Its name (may be empty).</param>
    /// <param name="line">Its final line, at least 2 positions, from its source to its mouth or the other way.</param>
    /// <param name="recipe">How the line was generated (its BorderId is the river's ID), or null when drawn exactly.</param>
    /// <param name="effects">Its effects on the provinces.</param>
    /// <param name="extras">Fields from a newer app version, kept unchanged (null means none).</param>
    /// <param name="shapingRecord">What it remembers about the shapes it changed (in memory only), or null.</param>
    /// <exception cref="ArgumentException">Fewer than 2 positions, a recipe of another ID, or an unusable channel width.</exception>
    public River(string id, string name, IEnumerable<Position> line, BorderRecipe? recipe, RiverEffects effects,
        ExtraFields? extras = null, ShapeRecord? shapingRecord = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(effects);
        Line = new List<Position>(line);
        if (Line.Count < 2)
        {
            throw new ArgumentException("A river needs at least 2 positions.", nameof(line));
        }

        if (recipe != null && recipe.BorderId != id)
        {
            throw new ArgumentException("A river's recipe must carry the river's own ID.", nameof(recipe));
        }

        effects.CheckWidth();
        Id = id;
        Name = name;
        Recipe = recipe;
        Effects = effects;
        Extras = extras ?? ExtraFields.None;
        ShapingRecord = shapingRecord;
    }

    /// <summary>The river's ID.</summary>
    public string Id { get; }

    /// <summary>The river's name.</summary>
    public string Name { get; }

    /// <summary>The final line, as drawn on the map.</summary>
    public IReadOnlyList<Position> Line { get; }

    /// <summary>How the line was generated, or null.</summary>
    public BorderRecipe? Recipe { get; }

    /// <summary>The river's effects on the provinces.</summary>
    public RiverEffects Effects { get; }

    /// <summary>Fields from a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>
    /// What the river remembers about the shapes it changed (its carved
    /// channel, or the borders along it before it split), to take the change
    /// back exactly (in memory only; null when it shapes nothing, or after
    /// the map was opened again).
    /// </summary>
    public ShapeRecord? ShapingRecord { get; }

    /// <summary>The same river with another name.</summary>
    /// <param name="name">The new name.</param>
    /// <returns>A new river.</returns>
    public River WithName(string name)
    {
        return new River(Id, name, Line, Recipe, Effects, Extras, ShapingRecord);
    }

    /// <summary>The same river with other effects and channel record.</summary>
    /// <param name="effects">The new effects.</param>
    /// <param name="shapingRecord">What it remembers about the shapes it changed, or null.</param>
    /// <returns>A new river.</returns>
    public River WithEffects(RiverEffects effects, ShapeRecord? shapingRecord)
    {
        return new River(Id, Name, Line, Recipe, effects, Extras, shapingRecord);
    }

    /// <summary>The same river with another line (moved, or edited with the Edit shape tool), no shape record.</summary>
    /// <param name="line">The new final line, at least 2 positions.</param>
    /// <param name="recipe">Its recipe (with this river's ID), or null when the line is exact.</param>
    /// <returns>A new river.</returns>
    public River WithLine(IEnumerable<Position> line, BorderRecipe? recipe)
    {
        return new River(Id, Name, line, recipe, Effects, Extras, null);
    }
}
