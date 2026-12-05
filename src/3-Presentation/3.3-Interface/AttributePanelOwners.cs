// AttributePanelOwners.cs (subset 3.3 Interface)
//
// WHAT: the part of the attribute panel ("partial class") that knows what
// is selected: the provinces AND (step 10c) the cities, which own values
// alike. It lists them, names them, renames them and says how many there
// are ("3 provinces and 1 city").
//
// WHY: the project owner asked for cities to behave like provinces for
// attributes. Every row of the panel works on this one list, so a value,
// a group or a value over dates is set on provinces and cities at once.

using System.Collections.Generic;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The selected provinces and cities of the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    // The selected provinces, then the selected cities, that still exist.
    private List<string> SelectedOwners()
    {
        List<string> owners = new List<string>();
        if (session == null)
        {
            return owners;
        }

        foreach (string provinceId in session.Selection.Selected)
        {
            if (session.Editor.Map.HasProvince(provinceId))
            {
                owners.Add(provinceId);
            }
        }

        foreach (string cityId in session.Selection.SelectedCities)
        {
            if (session.Editor.Features.FindCity(cityId) != null)
            {
                owners.Add(cityId);
            }
        }

        return owners;
    }

    // The current name of a province or a city (null when it is gone).
    private string? NameOf(string id)
    {
        if (session == null)
        {
            return null;
        }

        if (session.Editor.Map.HasProvince(id))
        {
            return session.Editor.Map.GetProvince(id).Name;
        }

        return session.Editor.Features.FindCity(id)?.Name;
    }

    // True for a province or a city that still exists.
    private bool Exists(string id)
    {
        return session != null && (session.Editor.Map.HasProvince(id) || session.Editor.Features.FindCity(id) != null);
    }

    // "3 provinces and 1 city", "2 provinces" or "1 city".
    private string DescribeCount(List<string> owners)
    {
        int cities = owners.FindAll(id => session?.Editor.Features.FindCity(id) != null).Count;
        int provinces = owners.Count - cities;
        string provinceText = provinces + (provinces == 1 ? " province" : " provinces");
        string cityText = cities + (cities == 1 ? " city" : " cities");
        if (cities == 0)
        {
            return provinceText;
        }

        return provinces == 0 ? cityText : provinceText + " and " + cityText;
    }

    private CommandResult? Rename(string provinceId, string name)
    {
        if (session == null)
        {
            return null;
        }

        applying = true;
        try
        {
            CommandResult result = session.Editor.Map.HasProvince(provinceId)
                ? session.Editor.Execute(new RenameProvinceCommand(provinceId, name))
                : session.Editor.Execute(new RenameFeatureCommand(provinceId, name));
            StatusMessage?.Invoke(this, result.WasDone
                ? result.CommandName + ": done (Ctrl+Z to undo)."
                : result.CommandName + ": " + result.RefusalReason);
            return result;
        }
        finally
        {
            applying = false;
        }
    }
}
