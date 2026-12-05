// FeatureSelection.cs
//
// WHAT: which river or city is selected (step 7b): at most one at a time.
// The River tool and the City tool both choose it; the side panel shows
// the selected one's name and settings.
//
// WHY A SMALL SHARED CLASS: selecting is not a change of the map (it is not
// a command and is not undone), so it is kept here, outside the map, and
// shared by the two tools and the panel. After any change of the map, a
// river or city that no longer exists (deleted, or undone) is unselected.

using System;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The selected river or city (see the file header).</summary>
public sealed class FeatureSelection
{
    private readonly MapEditor editor;

    /// <summary>Creates an empty selection that follows the editor's changes.</summary>
    /// <param name="editor">The map's editor.</param>
    public FeatureSelection(MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        this.editor = editor;
        editor.FeaturesChanged += OnFeaturesChanged;
    }

    /// <summary>Raised when another river or city is selected, or none.</summary>
    public event EventHandler? Changed;

    /// <summary>The selected river's or city's ID, or null.</summary>
    public string? SelectedId { get; private set; }

    /// <summary>The selected river, or null (also when a city is selected).</summary>
    public River? SelectedRiver
    {
        get { return SelectedId == null ? null : editor.Features.FindRiver(SelectedId); }
    }

    /// <summary>The selected city, or null (also when a river is selected).</summary>
    public City? SelectedCity
    {
        get { return SelectedId == null ? null : editor.Features.FindCity(SelectedId); }
    }

    /// <summary>Selects a river or a city, or nothing.</summary>
    /// <param name="featureId">Its ID, or null for none.</param>
    public void Select(string? featureId)
    {
        if (featureId == SelectedId)
        {
            return;
        }

        SelectedId = featureId;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Stops following the editor (when the map is closed).</summary>
    public void Detach()
    {
        editor.FeaturesChanged -= OnFeaturesChanged;
    }

    private void OnFeaturesChanged(object? sender, EventArgs e)
    {
        if (SelectedId != null && SelectedRiver == null && SelectedCity == null)
        {
            Select(null);
        }
    }
}
