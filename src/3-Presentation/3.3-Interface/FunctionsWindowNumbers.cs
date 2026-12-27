// FunctionsWindowNumbers.cs (subset 3.3 Interface)
//
// WHAT: the part of the Functions window ("partial class") for the numbers of
// rulers who share a name, Harold I and Harold II (format 1.39,
// RegnalNumbers.cs in subset 1.9 counts them):
//   - the tick "Number same names" of an office, saved with its other fields;
//   - in the table, a list on each line: "Automatic" (the app counts), "No
//     number", or I, II, III... chosen by hand. It is saved at once.
//
// WHY A LIST AND NOT A BOX: nothing to learn about what may be typed, and
// "No number" can be seen.
//
// SOMEONE TWICE IN OFFICE has two lines and one number: a choice on one line
// is written on all of them, in one undo step.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The numbers of rulers in the Functions window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    // The numbers offered by the list; France had 18 kings named Louis.
    private const int LargestOffered = 30;

    // The first two lines of the list; then line 2 is I, line 3 is II...
    private const int AutomaticLine = 0;
    private const int NoNumberLine = 1;

    private static CheckBox MakeNumbersBox(StateFunction function)
    {
        CheckBox box = new CheckBox { Content = "Number same names", IsChecked = function.NumbersNames };
        ToolTip.SetTip(box, "Holders who share a name are numbered in the order of time: Harold I, Harold II. Usual for rulers.");
        return box;
    }

    // The office as typed, with the tick. An untouched tick stays "as usual", so that it
    // follows "Head of state"; so does a tick put back to what is usual.
    private static StateFunction WithNumbersChoice(StateFunction typed, StateFunction shown, bool ticked)
    {
        if (ticked == shown.NumbersNames)
        {
            return typed;
        }

        return typed with { NumbersNamesChoice = ticked == typed.NumbersNamesUsually ? null : ticked };
    }

    // The list of one holder's line, or a few words when the number is typed in the name.
    private Control MakeNumberCell(StateFunction function, Character holder)
    {
        CharacterBook book = session.Editor.Characters;
        NumberedName name = NumberedName.Of(holder.Name, book.FindLineage(holder.LineageId)?.Name ?? "");
        if (name.TypedNumber != null)
        {
            TextBlock words = new TextBlock { Text = "in the name", Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center };
            ToolTip.SetTip(words, "The number is part of this person's name. Take it out of the name in the Characters window, and the app counts.");
            return words;
        }

        int? set = RegnalNumbers.SetByHand(book, holder.Id, function.Id);
        List<string> lines = new List<string> { "Automatic", "No number" };
        for (int number = 1; number <= Math.Max(LargestOffered, set ?? 0); number++)
        {
            lines.Add(RomanNumbers.Write(number));
        }

        ComboBox list = new ComboBox
        {
            ItemsSource = lines,
            SelectedIndex = set == null ? AutomaticLine : NoNumberLine + set.Value,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        ToolTip.SetTip(list, "Automatic: the app counts the holders of the same name, and a name held once has no number. "
            + "Choose a number to correct it: the next ones count on from there. No number: not counted at all.");
        list.SelectionChanged += (sender, e) =>
        {
            if (list.SelectedIndex >= 0)
            {
                SetNumber(function, holder.Id, list.SelectedIndex == AutomaticLine ? null : list.SelectedIndex - NoNumberLine);
            }
        };
        return list;
    }

    // Writes a number on every time in office of one person (see the file header).
    private void SetNumber(StateFunction function, string characterId, int? number)
    {
        List<Holding> theirs = session.Editor.Characters.HoldingsOf(function.Id).FindAll(holding => holding.CharacterId == characterId);
        Run(new ChangeHoldingsCommand(theirs.ConvertAll(holding => holding with { RegnalNumber = number }), "Set the number of a holder"));
    }
}
