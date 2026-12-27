// FunctionsWindowDates.cs (subset 3.3 Interface)
//
// WHAT: the part of the Functions window ("partial class") under the
// holders table, and the date generator (HoldingDates.cs, subset 1.10):
//   - "Add holders...": choose people, among those alive at the start
//     unless the filter there is changed (CharacterChooserWindow.cs); for a one-seat function the
//     holding starts where the last holder's ended, else at the date
//     shown on the map (HoldingDates.StartForNewHolder);
//   - "Generate rulers...": a whole line of holders (GeneratePeopleWindow.cs, 0.91.0);
//   - "Next holder...": finds or makes up who follows the last holder, by a
//     law of succession (NextHolderWindow.cs, 0.82.0);
//   - "See succession": the family tree of all the holders
//     (FamilyTreeWindowSuccession.cs, 0.82.0);
//   - "Generate all dates": dates every holder of the function (all of
//     them, whatever the table shows), as a chain of reigns for a
//     one-seat function, in one undo step (ChangeHoldingsCommand);
//   - "until death": ticked, each generated end is the holder's death
//     instead of a random year; it also applies to the "⚄" button of each
//     line, and stays ticked while the window is open;
//   - "⚄" on a line: generates that holder's end only.
// Holders who cannot be dated (no death year) are named in the problem
// line; the others are dated all the same.
//
// The random numbers start from a new seed at each click (SeededRandom):
// a second click gives other years, and Ctrl+Z takes back the first.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The buttons under the holders table and the date generator (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    private bool untilDeath;

    // "Add holders...", "Generate all dates" and "until death".
    private Control MakeTableButtons(StateFunction function)
    {
        Button add = new Button { Content = "Add holders..." };
        ToolTip.SetTip(add, "Choose one or several people. For a one-seat office each one starts where the one before ended, by age; else at the date shown on the map.");
        add.Click += async (sender, e) => await AddHolderAsync(function);

        Button next = new Button { Content = "Next holder..." };
        ToolTip.SetTip(next, "Find who follows the last holder: the eldest child, an election... or a new person when nobody is left.");
        next.Click += (sender, e) => NextHolderWindow.Open(this, session, function.Id, status);

        Button succession = new Button { Content = "See succession" };
        ToolTip.SetTip(succession, "The family tree of all the holders, numbered, with the relatives between them.");
        succession.Click += (sender, e) => FamilyTreeWindow.OpenSuccession(this, session, function.Id);

        Button generateAll = new Button { Content = "Generate all dates" };
        ToolTip.SetTip(generateAll, "Gives every holder (all of them, not only those shown), in time order, an end year between the previous holder's "
            + "end and their own death; for a one-seat office each starts where the one before ended. One Ctrl+Z takes it all back.");
        generateAll.Click += (sender, e) => GenerateAll(function);

        Button rulers = new Button { Content = "Generate rulers..." };
        ToolTip.SetTip(rulers, "A whole line of holders with their families, between two dates, by the law and the events you choose.");
        rulers.Click += (sender, e) => _ = GeneratePeopleWindow.ShowThroneAsync(this, session, function.Id, status);  // follows the map by itself

        CheckBox death = new CheckBox { Content = "until death", IsChecked = untilDeath };
        ToolTip.SetTip(death, "Ticked: the generated end is the holder's death (they hold it until they die), not a random year.");
        death.IsCheckedChanged += (sender, e) => untilDeath = death.IsChecked == true;

        // A WrapPanel: on a narrow window the last ones go to a second line.
        WrapPanel buttons = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        foreach (Control control in new Control[] { add, next, rulers, succession, generateAll, death })
        {
            control.Margin = new Thickness(0, 0, 8, 4);
            buttons.Children.Add(control);
        }

        return buttons;
    }

    // "Add holders...": choose a person (see the file header).
    private async System.Threading.Tasks.Task AddHolderAsync(StateFunction function)
    {
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        if (session.Editor.Characters.Characters.Count == 0)
        {
            ShowProblem("This map has no characters yet: add some with World > Characters...");
            return;
        }

        double? start = HoldingDates.StartForNewHolder(session.Editor.Characters, function.Id, shown);
        IReadOnlyList<string> chosen = await CharacterChooserWindow.ChooseHoldersAsync(this, session, function.ShownName, start);
        if (chosen.Count > 0)
        {
            AddHolders(function, chosen);
        }
    }

    /// <summary>Gives the office to the people chosen, in one step.</summary>
    /// <param name="function">The office.</param>
    /// <param name="characterIds">The people, at least one.</param>
    internal void AddHolders(StateFunction function, IReadOnlyList<string> characterIds)
    {
        List<Holding> holdings = new List<Holding>();
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        foreach ((string id, double? start) in HoldingDates.StartsForNewHolders(session.Editor.Characters, function.Id, shown, characterIds))
        {
            holdings.Add(new Holding(StableIds.NewHoldingId(), id, function.Id) { Start = start });
        }

        Run(new AppointHoldersCommand(new List<Character>(), holdings, holdings.Count == 1 ? "Add holder" : "Add holders"));
    }

    // "⚄" on one line: the start typed in its box (if readable) is used.
    private void GenerateOne(Holding holding, string typedStart)
    {
        if (!CharacterDate.TryReadNumber(typedStart, out double? start))
        {
            ShowProblem("Type the \"from\" year as a number, for example 1032, or leave it empty.");
            return;
        }

        GeneratedHolding made = HoldingDates.Generate(session.Editor.Characters, holding with { Start = start }, untilDeath, NewRandom());
        if (made.Holding == null)
        {
            ShowProblem(made.Problem ?? "");
            return;
        }

        Run(new ChangeHoldingCommand(made.Holding));
    }

    // "Generate all dates": one step for the whole chain.
    private void GenerateAll(StateFunction function)
    {
        (List<Holding> changed, List<string> problems) = HoldingDates.GenerateAll(session.Editor.Characters, function.Id, untilDeath, NewRandom());
        if (problems.Count == 0)
        {
            if (changed.Count > 0)
            {
                Run(new ChangeHoldingsCommand(changed));
            }

            return;
        }

        string notDated = (problems.Count == 1 ? "Not dated: " : problems.Count + " holders not dated: ") + string.Join(" ", problems);
        if (changed.Count > 0 && !Run(new ChangeHoldingsCommand(changed)))
        {
            ShowProblem(problemText.Text + " " + notDated);  // the refusal first, then who could not be dated
            return;
        }

        // Shown after the refresh that the change causes, which clears the problem line.
        Avalonia.Threading.Dispatcher.UIThread.Post(() => ShowProblem(notDated));
    }

    // A new seed at each click: only the seed comes from .NET's Random (it may be any number).
    private static SeededRandom NewRandom()
    {
        return new SeededRandom(Random.Shared.NextInt64(1, 1_000_000_000));
    }
}
