// CartographyPanelSelected.cs
//
// WHAT: the part of the Cartography panel for the selected drawings: larger,
// smaller, flip, another drawing of the same kind, copy, erase.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The buttons for the selected drawings.</summary>
public sealed partial class CartographyPanel
{
    private readonly StackPanel selectedPart = new StackPanel { Spacing = 6 };
    private readonly TextBlock selectedCount = new TextBlock();
    private Button flipButton = null!;
    private Button otherButton = null!;

    private Control MakeSelectedPart()
    {
        WrapPanel buttons = new WrapPanel();
        AddButton(buttons, "Smaller", () => Tool?.ChangeSelected("Resize drawings", drawing => Resized(drawing, 1 / 1.15)));
        AddButton(buttons, "Larger", () => Tool?.ChangeSelected("Resize drawings", drawing => Resized(drawing, 1.15)));
        flipButton = AddButton(buttons, "Flip", () => Tool?.ChangeSelected("Flip drawings",
            drawing => drawing is DrawnSymbol symbol ? symbol with { Mirrored = !symbol.Mirrored } : drawing));
        otherButton = AddButton(buttons, "Vary", () => Tool?.ChangeSelected("Vary drawings",
            drawing => drawing is DrawnSymbol symbol ? symbol with { Variant = symbol.Variant + 1 } : drawing));
        ToolTip.SetTip(otherButton, "Another drawing of the same thing");
        AddButton(buttons, "Copy", () => Tool?.CopySelected());
        AddButton(buttons, "Erase", () => Tool?.DeleteSelected());
        selectedPart.Children.Add(selectedCount);
        selectedPart.Children.Add(buttons);
        return selectedPart;
    }

    private void ShowSelectedPart(CartographyAction action, IReadOnlyList<Drawing> selected)
    {
        selectedPart.IsVisible = action == CartographyAction.Select && selected.Count > 0;
        selectedCount.Text = selected.Count == 1 ? NameOf(selected[0]) : selected.Count + " drawings";
        bool anySymbol = false;
        bool anyVaried = false;  // the user's own picture has only one drawing
        foreach (Drawing drawing in selected)
        {
            anySymbol |= drawing is DrawnSymbol;
            anyVaried |= drawing is DrawnSymbol { PictureFile: null };
        }

        flipButton.IsVisible = anySymbol;
        otherButton.IsVisible = anyVaried;
    }

    private static string NameOf(Drawing drawing)
    {
        return drawing switch
        {
            DrawnSymbol { PictureFile: not null } => "Own picture",
            DrawnSymbol symbol => SymbolKind.Find(symbol.Kind)?.Name ?? symbol.Kind,
            DrawnLine line => LineKind.Find(line.Kind)?.Name ?? line.Kind,
            _ => "Text",
        };
    }

    private static Drawing Resized(Drawing drawing, double factor)
    {
        return drawing switch
        {
            DrawnSymbol symbol => symbol with { Size = symbol.Size * factor },
            DrawnLine line => line with { Size = line.Size * factor },
            DrawnText text => text with { Size = text.Size * factor },
            _ => drawing,
        };
    }

    private static Button AddButton(WrapPanel buttons, string name, Action act)
    {
        Button button = new Button { Content = name, Margin = new Avalonia.Thickness(0, 0, 4, 4) };
        button.Click += (sender, e) => act();
        buttons.Children.Add(button);
        return button;
    }
}
