// SelectToolCities.cs
//
// WHAT: the part of the Select tool ("partial class") that selects CITIES
// (step 10c): a click on a city's square selects the city (Shift-click
// adds it or takes it out), a rectangle or lasso also selects the cities
// inside it, Ctrl+A selects them too, and the selected cities get a square
// outline in the selection colour.
//
// WHY: the project owner asked for cities to behave like provinces for
// attributes: selected with the same tool, given values and groups in the
// same panel, painted with the Paint tool. The cities are kept in their own
// list (SelectedCities), because moving, merging, copying and deleting
// still work on provinces only: those read Selected, which never holds a
// city.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>City selection of the Select tool (see the file header).</summary>
public sealed partial class SelectTool
{
    // Selected city IDs, in the order they were clicked.
    private readonly List<string> selectedCities = new List<string>();

    /// <summary>The selected city IDs, in the order they were clicked (never mixed into <see cref="Selected"/>).</summary>
    public IReadOnlyList<string> SelectedCities
    {
        get { return selectedCities; }
    }

    /// <summary>Selects only one city (the City tool does this when a city is picked, so its values show in the attribute panel).</summary>
    /// <param name="cityId">The city's ID; nothing is selected when it does not exist.</param>
    public void SelectOnlyCity(string cityId)
    {
        ArgumentNullException.ThrowIfNull(cityId);
        if (selected.Count == 0 && selectedCities.Count == 1 && selectedCities[0] == cityId)
        {
            return;
        }

        selected.Clear();
        selectedCities.Clear();
        if (editor.Features.FindCity(cityId) != null)
        {
            selectedCities.Add(cityId);
        }

        SelectionWasChanged();
    }

    /// <summary>The city whose square is under a screen position, or null.</summary>
    /// <param name="screen">The position, in screen pixels.</param>
    /// <returns>The city's ID, or null.</returns>
    public string? CityAt(Position screen)
    {
        // The square is drawn CityHalfPixels round the city; 2 pixels more
        // make it easier to hit.
        double reach = (FeaturePainter.CityHalfPixels + 2) / view.Viewport.Scale;
        return FeaturePicker.NearestCity(editor.Features, view.Viewport.ToMap(screen), reach);
    }

    // A click on a city: it alone is selected; with Shift it is added, or
    // taken out if already selected.
    private void ClickCity(string cityId, bool extend)
    {
        if (!extend)
        {
            selected.Clear();
            selectedCities.Clear();
        }

        if (extend && selectedCities.Contains(cityId))
        {
            selectedCities.Remove(cityId);
        }
        else if (!selectedCities.Contains(cityId))
        {
            selectedCities.Add(cityId);
        }

        SelectionWasChanged();
    }

    // The cities whose position lies inside the rectangle or lasso.
    private List<string> CitiesInside()
    {
        List<string> inside = new List<string>();
        if (area.Count < 3)
        {
            return inside;
        }

        foreach (City city in editor.Features.Cities)
        {
            if (PolygonMath.Contains(new IReadOnlyList<Position>[] { area }, city.Position))
            {
                inside.Add(city.Id);
            }
        }

        return inside;
    }

    // After a change of the rivers and cities: deleted cities leave the selection.
    private void OnFeaturesChanged(object? sender, EventArgs e)
    {
        int removed = selectedCities.RemoveAll(id => editor.Features.FindCity(id) == null);
        if (removed > 0)
        {
            SelectionWasChanged();
        }
    }

    // A square round each selected city, in the selection colour.
    private void PaintCityOutlines(DrawingContext context, Viewport viewport)
    {
        Pen pen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), SelectionPixels);
        double half = FeaturePainter.CityHalfPixels + 3;
        foreach (string cityId in selectedCities)
        {
            City? city = editor.Features.FindCity(cityId);
            if (city != null)
            {
                Position centre = viewport.ToScreen(city.Position);
                context.DrawRectangle(null, pen, new Rect(centre.X - half, centre.Y - half, 2 * half, 2 * half));
            }
        }
    }
}
