// FunctionsWindowList.cs (subset 3.3 Interface)
//
// WHAT: another part of the FunctionsWindow class ("partial class"): how the
// list on the left (FunctionList.cs) and the right side follow each other
// and the map.
//
// WHY THE FUNCTION SHOWN STAYS when a search hides its line: its boxes may
// hold typing; it is replaced only when another function is selected, or
// when it is gone from the map.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The list on the left of the Functions window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    // Refills the list and the right side from the map as it is now.
    private void Refresh()
    {
        browser.Reload(toSelect);
        toSelect = null;
        if (session.Editor.Characters.FindFunction(shownFunctionId) == null)
        {
            // The function shown is gone (or none was): the first one listed.
            shownFunctionId = browser.ShownRows.Count > 0 ? browser.ShownRows[0].Id : null;
            ResetTableChoices();
        }

        if (browser.SelectedIds.Count == 0 && shownFunctionId != null && IsListed(shownFunctionId))
        {
            browser.Reload(shownFunctionId);
        }

        ShowFunction();
    }

    // True when a function has a line on the list now (else selecting it would clear the search).
    private bool IsListed(string functionId)
    {
        foreach (ObjectRow row in browser.ShownRows)
        {
            if (row.Id == functionId)
            {
                return true;
            }
        }

        return false;
    }

    // The right side while several functions are selected (SeveralSelected.cs).
    private void ShowSeveral(IReadOnlyList<string> ids)
    {
        List<string> names = new List<string>();
        int holders = 0;
        foreach (string id in ids)
        {
            names.Add(session.Editor.Characters.FindFunction(id)?.ShownName ?? "");
            holders += session.Editor.Characters.HoldingsOf(id).Count;
        }

        StackPanel summary = new StackPanel { Spacing = 8 };
        string[] effects = holders == 0 ? Array.Empty<string>() : new[] { "their " + holders + " holder(s) no longer hold them (the people stay)" };
        SeveralSelected.Show(summary, "functions", names, effects, () => Run(new RemoveFunctionsCommand(ids)));
        right.Children.Add(summary);
    }
}
