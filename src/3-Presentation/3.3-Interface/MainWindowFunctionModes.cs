// MainWindowFunctionModes.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the map
// modes that come from functions of states (format 1.15: "Rulers",
// "Rulers' lineages", "Holders of ..."; format 1.18 the state attributes'
// modes; format 1.19 the relations mode, drawn with ShownModeKey, which
// adds the chosen state, MainWindowRelations.cs): their colouring, their legend
// and the status-line text for the hovered province. What to show is
// decided in the model (FunctionMapModes.cs, subset 1.9); this file only
// connects it to the window, so MainWindowMapModes.cs stays shorter.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The function map modes in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The colouring of the shown function mode; it asks for the current books and date each time.
    private FunctionColouring FunctionColouringOf(EditingSession shown)
    {
        return new FunctionColouring(() => shown.Editor.Attributes, () => shown.Editor.Characters,
            () => CharactersWindow.ShownNumber(shown.Editor), ShownAttributeId!, ShownModeKey!);
    }

    // The legend of the shown function mode, counting these provinces and cities.
    private MapLegend FunctionLegendOf(EditingSession shown, List<string> ids)
    {
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(shown.Editor));
        return FunctionMapModes.LegendOf(shown.Editor.Attributes, ShownAttributeId!, shown.Editor.Characters, ShownModeKey!, at, ids);
    }

    // "States: rulers: Robert and Hugh" (or "States: Political system:
    // Republic (Runios)", format 1.18) for the hovered province.
    private string DescribeHolders(EditingSession shown, AttributeDefinition states, AttributeValue? value)
    {
        CharacterBook people = shown.Editor.Characters;
        string? own = value == null || !value.Fits(states) ? null : value.ChoiceId;
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(shown.Editor));
        return FunctionMapModes.TitleOf(states, ShownModeKey!, people) + ": " + FunctionMapModes.ShownInWords(states, own, people, ShownModeKey!, at);
    }
}
