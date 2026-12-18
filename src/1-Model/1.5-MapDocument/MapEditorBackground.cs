// MapEditorBackground.cs
//
// WHAT: the second half of the MapEditor class ("partial class": one class
// written in several files): the background images and the change counter.
//
// WHY THE BACKGROUND IS AN UNDO STEP (after 0.18.0): until then the image
// was "only a tracing aid" and stayed out of the undo history. The project
// owner asked that Ctrl+Z take back adding an image (it disappears) and
// removing one (it comes back). So every change of the images (adding,
// removing, showing the next one, moving or resizing it) is now one named
// step of the history, like a command. Only NAMES and PLACES are kept in a
// step (a few bytes); the pictures' bytes are kept by the window (3.3),
// which shows again the picture whose name and place come back.
//
// WHY A CHANGE COUNTER: "are there unsaved changes?" and "has the map
// changed since the last autosave?" are both answered by remembering the
// counter's value at that moment and comparing later. Undo also counts as a
// change: after an undo the map differs from what was last saved (it could
// in rare cases be equal again; saving once more is then harmless).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// The background images at one moment: the one shown and the kept ones
/// (format 1.8). Example: <c>new BackgroundSet(image, new List&lt;BackgroundImage&gt;())</c>.
/// </summary>
public sealed class BackgroundSet
{
    /// <summary>Creates the set.</summary>
    /// <param name="shown">The image shown, or null for none.</param>
    /// <param name="others">The kept images, in order (empty when <paramref name="shown"/> is null).</param>
    public BackgroundSet(BackgroundImage? shown, IReadOnlyList<BackgroundImage> others)
    {
        ArgumentNullException.ThrowIfNull(others);
        Shown = shown;
        Others = others;
    }

    /// <summary>The image shown, or null for none.</summary>
    public BackgroundImage? Shown { get; }

    /// <summary>The kept images, in order.</summary>
    public IReadOnlyList<BackgroundImage> Others { get; }
}

/// <summary>Background images and change counter of a map open for editing.</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the background images changed (set, removed, moved, or by undo and redo).</summary>
    public event EventHandler? BackgroundChanged;

    /// <summary>
    /// Goes up by one after every change: command, undo, redo, background.
    /// Example: remember <c>editor.ChangeCount</c> when saving; a different value later means unsaved changes.
    /// </summary>
    public long ChangeCount { get; private set; }

    /// <summary>The shown background image's name and place, or null for none.</summary>
    public BackgroundImage? Background { get; private set; }

    /// <summary>The other background images (format 1.8): kept with the map, not shown. Empty for none.</summary>
    public IReadOnlyList<BackgroundImage> OtherBackgrounds { get; private set; } = new List<BackgroundImage>();

    /// <summary>
    /// Sets the shown background image, keeping the other images, as one undo step.
    /// Null removes every image, the other ones too (a map keeps other images only beside a shown one).
    /// Example: <c>editor.SetBackground(new BackgroundImage("europe.png", area), "Move image")</c>.
    /// </summary>
    /// <param name="background">The new shown background, or null to remove all.</param>
    /// <param name="stepName">The undo step's name, for example "Move image".</param>
    public void SetBackground(BackgroundImage? background, string stepName = "Change background image")
    {
        if (StopsInViewMode())
        {
            return;
        }

        if (Equals(Background, background) && (background != null || OtherBackgrounds.Count == 0))
        {
            return;
        }

        SetBackgrounds(background, background == null ? new List<BackgroundImage>() : OtherBackgrounds, stepName);
    }

    /// <summary>
    /// Sets the shown background image and the other ones at once (adding,
    /// switching or removing an image), as one undo step named <paramref name="stepName"/>.
    /// </summary>
    /// <param name="background">The shown image, or null for none.</param>
    /// <param name="otherBackgrounds">The other images, in order; must be empty when <paramref name="background"/> is null.</param>
    /// <param name="stepName">The undo step's name, for example "Add image".</param>
    /// <exception cref="ArgumentException">Other images without a shown one.</exception>
    public void SetBackgrounds(BackgroundImage? background, IEnumerable<BackgroundImage> otherBackgrounds,
        string stepName = "Change background images")
    {
        ArgumentNullException.ThrowIfNull(otherBackgrounds);
        ArgumentNullException.ThrowIfNull(stepName);
        if (StopsInViewMode())
        {
            return;
        }

        List<BackgroundImage> list = new List<BackgroundImage>(otherBackgrounds);
        if (background == null && list.Count > 0)
        {
            throw new ArgumentException("Other background images need a shown one.", nameof(otherBackgrounds));
        }

        BackgroundSet before = new BackgroundSet(Background, OtherBackgrounds);
        BackgroundSet after = new BackgroundSet(background, list);
        // A step with no shape, value or feature change: only the images.
        ElementStates noElements = EmptyStates();
        History.AddNew(new HistoryEntry(stepName, noElements, noElements, new List<BorderRecipe>(), null, Timed, Timed, Features, Features)
        {
            BackgroundsBefore = before,
            BackgroundsAfter = after,
        });
        PutBackgrounds(after);
    }

    // Shows a set of images (a new step, or undo and redo), counts the
    // change and tells the listeners.
    private void PutBackgrounds(BackgroundSet images)
    {
        Background = images.Shown;
        OtherBackgrounds = images.Others;
        ChangeCount++;
        BackgroundChanged?.Invoke(this, EventArgs.Empty);
    }
}
