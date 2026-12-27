// FunctionsWindowList.cs (subset 3.3 Interface)
//
// WHAT: another part of the FunctionsWindow class ("partial class"): how the
// list on the left (FunctionList.cs) and the right side follow each other
// and the map.
//
// WHY THE FUNCTION SHOWN STAYS when a search hides its line: its boxes may
// hold typing; it is replaced only when another function is selected, or
// when it is gone from the map. For the same reason a change of folders or of
// the date shown reads only the list again.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The list on the left of the Functions window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    private bool severalShown;  // true while the right side sums up several functions

    // Other lines were selected. The right side is made again only when it
    // has something else to show, so that typing not saved yet stays.
    private void OnFunctionsSelected()
    {
        IReadOnlyList<string> ids = browser.SelectedIds;
        bool another = ids.Count == 1 && ids[0] != shownFunctionId;
        if (another)
        {
            shownFunctionId = ids[0];
            ResetTableChoices();  // FunctionsWindowHolders.cs: a new function starts with no search
        }

        if (another || ids.Count > 1 || severalShown)
        {
            ShowFunction();
        }
    }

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

        if (!browser.HasSelection && shownFunctionId != null && browser.IsShown(shownFunctionId))
        {
            browser.Reload(shownFunctionId);
        }

        ShowFunction();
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
        string[] effects = holders == 0 ? Array.Empty<string>() : new[] { "their " + CountWords.Of(holders, "holder") + " no longer hold them (the people stay)" };
        SeveralSelected.Show(summary, "offices", names, effects, () => Run(new RemoveFunctionsCommand(ids)));
        Button law = new Button { Content = "Succession law..." };
        ToolTip.SetTip(law, "Gives all the offices selected the same law of succession.");
        law.Click += async (sender, e) => await SetLawAsync(ids);
        summary.Children.Add(law);
        right.Children.Add(summary);
    }
}
