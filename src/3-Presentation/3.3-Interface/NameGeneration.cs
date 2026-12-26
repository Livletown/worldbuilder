// NameGeneration.cs (subset 3.3 Interface)
//
// WHAT: the "Generate" buttons beside the name boxes (spec 5.1): of a
// character, a lineage, a state, and a province or city. Each button asks
// subset 1.10 for a name from the right list and puts it in the box; the
// reason ("'Runian names', from Culture: Runian") goes to the status line.
//
// WHY THE NAME GOES INTO THE BOX, NOT STRAIGHT INTO THE MAP: in the
// Characters, Lineages and States windows the boxes are saved together by
// "Save changes" (one undo step), so a generated name is saved like a
// typed one, and the user can press Generate again before saving. In the
// side panel a province's name is saved as soon as it is typed, so there
// the generated name is saved at once (one undo step, Ctrl+Z undoes it).
//
// WHICH LIST: the one picked in "Names from" under the name box
// (NameListChooser.cs); on "Automatic", subset 1.10 decides (NameListChoice).
//
// RANDOM NUMBERS: a button press needs no repeatability, so each press
// starts the repeatable generator (SeededRandom) at a new seed taken from
// .NET's own random numbers.

using System;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Generate buttons for name boxes (see the file header).</summary>
internal static class NameGeneration
{
    private const string Tip = "Pick a name from your name lists (World > Name lists...)";

    /// <summary>A name box with a Generate button on its right and "Names from" under it; the name goes into the box.</summary>
    /// <param name="names">The name lists of this computer.</param>
    /// <param name="box">The name box.</param>
    /// <param name="generate">Makes a name; its input is the text now in the box (to give another one).</param>
    /// <param name="report">Shows where the name came from, or why there is none.</param>
    /// <returns>The box, the button and the list chooser.</returns>
    public static Control BoxWithButton(NameListKeeper names, TextBox box, Func<string, GeneratedName> generate, Action<string> report)
    {
        Button button = MakeButton(() => box.Text ?? "", generate, name =>
        {
            box.Text = name;
            return true;
        }, report);
        DockPanel row = new DockPanel();
        DockPanel.SetDock(button, Dock.Right);
        button.Margin = new Avalonia.Thickness(4, 0, 0, 0);
        row.Children.Add(button);
        row.Children.Add(box);
        return WithChooser(names, row);
    }

    /// <summary>Puts the "Names from" drop-down list under a row that has a Generate button.</summary>
    /// <param name="names">The name lists of this computer.</param>
    /// <param name="row">The name box and its button.</param>
    /// <returns>The row with the drop-down list under it.</returns>
    public static Control WithChooser(NameListKeeper names, Control row)
    {
        StackPanel both = new StackPanel { Spacing = 4 };
        both.Children.Add(row);
        both.Children.Add(new NameListChooser(names));
        return both;
    }

    /// <summary>A Generate button.</summary>
    /// <param name="current">Reads the name now shown.</param>
    /// <param name="generate">Makes a name; its input is the name now shown.</param>
    /// <param name="use">Puts the generated name in place; returns false when it was refused (nothing is reported then).</param>
    /// <param name="report">Shows where the name came from, or why there is none.</param>
    /// <returns>The button.</returns>
    public static Button MakeButton(Func<string> current, Func<string, GeneratedName> generate, Func<string, bool> use, Action<string> report)
    {
        Button button = new Button { Content = "Generate", VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(button, Tip);
        button.Click += (sender, e) =>
        {
            GeneratedName made = generate(current());
            if (made.Name == null)
            {
                report(made.Reason);
                return;
            }

            // A refused name (a rename the map refused) is not reported as
            // given: the refusal's own message is already shown.
            if (use(made.Name))
            {
                report("Name '" + made.Name + "': " + made.Reason + ".");
            }
        };
        return button;
    }

    /// <summary>A first name for a character.</summary>
    /// <param name="session">The open map (its characters and its name lists).</param>
    /// <param name="person">The character, with the sex chosen in the window.</param>
    /// <param name="avoid">The name now in the box.</param>
    /// <returns>The name and why.</returns>
    public static GeneratedName ForCharacter(EditingSession session, Character person, string avoid)
    {
        double shown = CharactersWindow.ShownNumber(session.Editor) ?? double.NegativeInfinity;
        return NamePicker.FirstName(session.Names.Library, session.Editor.Characters, person, shown, NewRandom(), avoid, session.Names.PickedList);
    }

    /// <summary>A name for a lineage.</summary>
    /// <param name="session">The open map.</param>
    /// <param name="lineage">The lineage.</param>
    /// <param name="avoid">The name now in the box.</param>
    /// <returns>The name and why.</returns>
    public static GeneratedName ForLineage(EditingSession session, Lineage lineage, string avoid)
    {
        NameList? picked = session.Names.PickedList;
        NameListPick pick = picked != null
            ? NameListChoice.PickedByHand(picked)
            : NameListChoice.ForLineage(session.Names.Library, session.Editor.Characters, lineage);
        return NamePicker.Name(pick, NameKind.LineageName, NewRandom(), avoid);
    }

    /// <summary>A name for a state.</summary>
    /// <param name="session">The open map.</param>
    /// <param name="avoid">The name now in the box.</param>
    /// <returns>The name and why.</returns>
    public static GeneratedName ForState(EditingSession session, string avoid)
    {
        NameList? picked = session.Names.PickedList;
        NameListPick pick = picked != null ? NameListChoice.PickedByHand(picked) : NameListChoice.ForState(session.Names.Library);
        return NamePicker.Name(pick, NameKind.StateName, NewRandom(), avoid);
    }

    /// <summary>A name for a province or a city (from its values at the date shown).</summary>
    /// <param name="session">The open map.</param>
    /// <param name="ownerId">The province's or city's ID.</param>
    /// <param name="avoid">The name now shown.</param>
    /// <returns>The name and why.</returns>
    public static GeneratedName ForProvince(EditingSession session, string ownerId, string avoid)
    {
        NameList? picked = session.Names.PickedList;
        NameListPick pick = picked != null
            ? NameListChoice.PickedByHand(picked)
            : NameListChoice.ForProvince(session.Names.Library, session.Editor.Attributes, ownerId);
        return NamePicker.Name(pick, NameKind.ProvinceName, NewRandom(), avoid);
    }

    private static SeededRandom NewRandom()
    {
        return new SeededRandom(Random.Shared.NextInt64());
    }
}
