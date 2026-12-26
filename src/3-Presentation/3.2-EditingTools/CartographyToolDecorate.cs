// CartographyToolDecorate.cs
//
// WHAT: the part of the Cartography tool that decorates the whole map with
// one click: the land, or the sea. Each click is one undo step, so an
// unlucky picture is undone and tried again.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The part of the tool that decorates the whole map.</summary>
public sealed partial class CartographyTool
{
    /// <summary>Draws mountains, hills and woods all over the land, around what is already there.</summary>
    public void DecorateLand()
    {
        if (LandBox() is not BoundingBox land)
        {
            StatusMessage?.Invoke(this, "Draw provinces first.");
            return;
        }

        IReadOnlyList<DrawnSymbol> added = MapDecorator.Land(land, IsLand, Unit, AllDrawings(), random.Next(), Options.Symbols);
        PutDecoration("Decorate the land", added);
    }

    /// <summary>Draws a compass rose, ships and monsters in the open sea.</summary>
    public void DecorateSea()
    {
        if (view.CartographySheet().Inner is not BoundingBox sheet)
        {
            StatusMessage?.Invoke(this, "Draw provinces first.");
            return;
        }

        IReadOnlyList<DrawnSymbol> added = MapDecorator.Sea(sheet, IsLand, Unit, AllDrawings(), random.Next(), Options.Symbols);
        PutDecoration("Decorate the sea", added);
    }

    private void PutDecoration(string name, IReadOnlyList<DrawnSymbol> added)
    {
        if (added.Count == 0)
        {
            StatusMessage?.Invoke(this, "No room left.");
            return;
        }

        Change(name, added, null, added.Count + " symbols drawn.");
    }

    // The drawings of the layer and the map's cities shown as little towns: nothing new is put on them.
    private IReadOnlyList<Drawing> AllDrawings()
    {
        List<Drawing> all = new List<Drawing>(editor.Cartography.Drawings);
        foreach (Model.MapDocument.City city in view.CartographySheet().Towns)
        {
            all.Add(FeatureDrawings.TownOf(city, Unit, view.CartographySheet().TownsAreMedieval));
        }

        return all;
    }

    private BoundingBox? LandBox()
    {
        return view.CartographySheet().Coastlines.Count == 0
            ? null
            : SheetDrawings.InnerBox(view.CartographySheet().Coastlines, Array.Empty<Drawing>(), 0);
    }
}
