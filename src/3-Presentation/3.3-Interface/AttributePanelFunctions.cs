// AttributePanelFunctions.cs (subset 3.3 Interface)
//
// WHAT: the part of the attribute panel ("partial class") that shows, for
// the state of the selected provinces, who holds the functions (format
// 1.15) at the date shown: the province's own state first, then each
// state above it. Example, for a province of Dijon:
//     Duke of Burgundy: Philip
//     King of France: Robert and Constance
// Each name is a button: a click opens the family tree on that person
// (spec 4, inferred). Functions nobody holds at that date are left out;
// at most MaxLines lines, so a deep chain never fills the panel.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Holders of functions in the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    // Enough for a few levels of states with a ruler and a minister or two.
    private const int MaxLines = 8;

    // The lines "Function: holders" for a state and the states above it.
    private Control MakeHolderLines(AttributeDefinition attribute, string stateId)
    {
        StackPanel lines = new StackPanel { Spacing = 0 };
        CharacterBook book = session!.Editor.Characters;
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        foreach (PoliticalState state in attribute.UpperChain(stateId))
        {
            foreach (StateFunction function in book.FunctionsOf(state.Id))
            {
                List<Character> holders = book.HoldersAt(function.Id, at);
                if (holders.Count > 0 && lines.Children.Count < MaxLines)
                {
                    lines.Children.Add(MakeHolderLine(book, function, holders));
                }
            }
        }

        return lines;
    }

    private Control MakeHolderLine(CharacterBook book, StateFunction function, List<Character> holders)
    {
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new TextBlock { Text = function.ShownName + ": ", VerticalAlignment = VerticalAlignment.Center });
        for (int i = 0; i < holders.Count; i++)
        {
            string holderId = holders[i].Id;
            Button name = new Button
            {
                Content = book.WholeNameOf(holders[i], function.Id) + (i < holders.Count - 1 ? "," : ""),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0, 0, 4, 0),
                [!Button.ForegroundProperty] = UiColours.Live(UiColours.LinkBrush),
            };
            ToolTip.SetTip(name, "Open the family tree on this person");
            name.Click += async (sender, e) =>
            {
                if (session != null && TopLevel.GetTopLevel(this) is Window owner)
                {
                    await FamilyTreeWindow.ShowAsync(owner, session, holderId);
                }
            };
            line.Children.Add(name);
        }

        return line;
    }
}
