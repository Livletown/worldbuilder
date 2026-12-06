// CharactersWindowFunctions.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// functions the selected character holds or held (format 1.15), one line
// each, read only: "King of Runios (Runios): 1000 to 1050". Holders are
// added and changed in the States window, next to the state's functions
// (the functions belong to the states, spec 3); this list only shows
// them, so the two places can never disagree.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The functions part of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    // "Functions  King of Runios (Runios): 1000 to 1050" lines; nothing when they hold none.
    private Control MakeFunctionsLines(Character person)
    {
        StackPanel area = new StackPanel { Spacing = 0 };
        CharacterBook book = session.Editor.Characters;
        List<Holding> held = book.HoldingsOfCharacter(person.Id);
        foreach (Holding holding in held)
        {
            StateFunction? function = book.FindFunction(holding.FunctionId);
            if (function == null)
            {
                continue;  // a loose holding kept from a file (FunctionRules.cs)
            }

            string state = StateNameOf(function.StateId);
            string text = function.ShownName + (state.Length > 0 ? " (" + state + ")" : "") + ": " + holding.NumbersInWords;
            DockPanel line = new DockPanel();
            TextBlock label = new TextBlock { Text = area.Children.Count == 0 ? "Functions" : "", Width = 70, FontWeight = FontWeight.SemiBold };
            DockPanel.SetDock(label, Dock.Left);
            line.Children.Add(label);
            line.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            area.Children.Add(line);
        }

        if (area.Children.Count > 0)
        {
            area.Children.Add(new TextBlock
            {
                Text = "Change them in the States window (side panel, States...).",
                Opacity = 0.6,
                FontSize = 11,
                Margin = new Thickness(70, 0, 0, 0),
            });
        }

        return area;
    }

    // The name of a state from any States attribute, or "" when it no longer exists.
    private string StateNameOf(string stateId)
    {
        foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
        {
            PoliticalState? state = attribute.Kind == AttributeKind.States ? attribute.FindState(stateId) : null;
            if (state != null)
            {
                return state.Name;
            }
        }

        return "";
    }
}
