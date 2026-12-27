// FunctionsWindowNumbers.cs (subset 3.3 Interface)
//
// WHAT: the part of the Functions window ("partial class") for the numbers of
// rulers who share a name, Harold I and Harold II (format 1.38,
// RegnalNumbers.cs in subset 1.9 counts them):
//   - the tick "Number same names" of an office, saved with its other fields;
//   - in the table, a button on each line that opens a menu: "Automatic" (the
//     app counts), "No number", or I, II, III... The choice is saved at once.
//
// WHY A MENU AND NOT A BOX: nothing to learn about what may be typed. Nor a
// drop-down list: the mouse wheel changes a closed one, so that scrolling the
// table would renumber a king. The menu is made only when it is opened, which
// also keeps a table of hundreds of kings quick.
//
// THE TICK FOLLOWS "Head of state" AND THE SEATS until the user touches it, so
// that what is seen is what "Save" keeps.
//
// SOMEONE TWICE IN OFFICE has two lines and one number: a choice on one line
// is written on all of them, in one undo step.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The numbers of rulers in the Functions window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    private const string Automatic = "Automatic";
    private const string NoNumber = "No number";

    // The numbers offered by the menu; France had 18 kings named Louis.
    private const int LargestOffered = 30;

    // The tick, which follows the two other fields until the user touches it (see the file header).
    private static CheckBox MakeNumbersBox(StateFunction function, CheckBox head, TextBox seats)
    {
        CheckBox box = new CheckBox { Content = "Number same names", IsChecked = function.NumbersNames };
        ToolTip.SetTip(box, "Holders who share a name are numbered in the order of time: Harold I, Harold II. Usual for rulers.");
        bool follows = function.NumbersNamesChoice == null;
        box.Click += (sender, e) => follows = false;
        void Follow()
        {
            if (follows && int.TryParse((seats.Text ?? "").Trim(), out int count) && count >= 1)
            {
                box.IsChecked = (function with { IsHeadOfState = head.IsChecked == true, Seats = count }).NumbersNamesUsually;
            }
        }

        head.IsCheckedChanged += (sender, e) => Follow();
        seats.TextChanged += (sender, e) => Follow();
        return box;
    }

    // The office as typed, with the tick. A tick that is as usual is not kept as a choice.
    private static StateFunction WithNumbersChoice(StateFunction typed, bool ticked)
    {
        return typed with { NumbersNamesChoice = ticked == typed.NumbersNamesUsually ? null : ticked };
    }

    // The button of one holder's line, or a few words when the number is typed in the name.
    // "setByHand" holds the numbers of the whole office, worked out once for the table.
    private Control MakeNumberCell(StateFunction function, Character holder, Dictionary<string, int> setByHand)
    {
        string dynasty = session.Editor.Characters.FindLineage(holder.LineageId)?.Name ?? "";
        if (NumberedName.Of(holder.Name, dynasty).TypedNumber != null)
        {
            TextBlock words = new TextBlock { Text = "in the name", Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center };
            ToolTip.SetTip(words, "The number is part of this person's name. Take it out of the name in the Characters window, and the app counts.");
            return words;
        }

        int? set = setByHand.TryGetValue(holder.Id, out int number) ? number : null;
        Button button = new Button
        {
            Content = UiIcon.WordsWithArrow(NumberInWords(set), "Down"),
            Padding = new Thickness(6, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Flyout = MakeNumberMenu(function, holder.Id, set),
        };
        ToolTip.SetTip(button, "Automatic: the app counts the holders of the same name, and a name held once has no number. "
            + "Choose a number to correct it: the next ones count on from there. No number: not counted at all.");
        return button;
    }

    private static string NumberInWords(int? number)
    {
        return number == null ? Automatic : number == 0 ? NoNumber : RomanNumbers.Write(number.Value);
    }

    // The menu of one line, filled each time it opens (see the file header).
    private MenuFlyout MakeNumberMenu(StateFunction function, string characterId, int? now)
    {
        MenuFlyout menu = new MenuFlyout();
        menu.Opening += (sender, e) =>
        {
            menu.Items.Clear();
            menu.Items.Add(MakeNumberItem(function, characterId, null, now));
            for (int number = 0; number <= Math.Max(LargestOffered, now ?? 0); number++)
            {
                menu.Items.Add(MakeNumberItem(function, characterId, number, now));
            }
        };
        return menu;
    }

    // One choice of the menu; the one in use is in bold.
    private MenuItem MakeNumberItem(StateFunction function, string characterId, int? choice, int? now)
    {
        MenuItem item = new MenuItem { Header = NumberInWords(choice), FontWeight = choice == now ? FontWeight.Bold : FontWeight.Normal };
        item.Click += (sender, e) => SetNumber(function, characterId, choice);
        return item;
    }

    // Writes a number on every time in office of one person (see the file header).
    private void SetNumber(StateFunction function, string characterId, int? number)
    {
        List<Holding> theirs = session.Editor.Characters.HoldingsOf(function.Id).FindAll(holding => holding.CharacterId == characterId);
        Run(new ChangeHoldingsCommand(theirs.ConvertAll(holding => holding with { RegnalNumber = number }), "Set the number of a holder"));
    }
}
