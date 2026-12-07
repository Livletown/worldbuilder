// LineagesWindowFamily.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineagesWindow class ("partial class"): the
// family of the selected lineage (spec 1.4):
//   - Older lineages: the first and the second one it comes from, each
//     with "Choose..." and "None" (none = a founding lineage, one = a
//     branch, two = a house born of two lineages);
//   - Younger lineages: the branches and houses that come from it, each a
//     click away;
//   - Members: the characters who belong to it (a click opens them in the
//     Characters window), "Leave" for each, and "Add member...".
// Every button is one command, so one undo step.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The family part of the Lineages window (see the file header).</summary>
public sealed partial class LineagesWindow
{
    // The most members listed by name (a dynasty may have hundreds; the
    // Characters window's search finds the others).
    private const int MembersShown = 60;

    private Control MakeFamilyArea(Lineage lineage)
    {
        StackPanel area = new StackPanel { Spacing = 4, Margin = new Thickness(0, 8, 0, 0) };
        area.Children.Add(Heading("Older lineages it comes from"));
        area.Children.Add(MakeParentLine(lineage, "First", lineage.FirstParentId, (now, chosen) => WithFirst(now, chosen)));
        if (lineage.FirstParentId != null)
        {
            area.Children.Add(MakeParentLine(lineage, "Second", lineage.SecondParentId, (now, chosen) => now with { SecondParentId = chosen }));
        }

        CharacterBook book = session.Editor.Characters;
        List<Lineage> branches = book.BranchesOf(lineage.Id);
        area.Children.Add(Heading("Younger lineages from it"));
        if (branches.Count == 0)
        {
            area.Children.Add(new TextBlock { Text = "none", Opacity = 0.6 });
        }

        foreach (Lineage branch in branches)
        {
            area.Children.Add(LineageLink(branch.Id));
        }

        area.Children.Add(MakeMembersArea(lineage));
        return area;
    }

    // Removing the first older lineage moves the second one up (the rules want the first one set).
    private static Lineage WithFirst(Lineage now, string? chosen)
    {
        if (chosen == null)
        {
            return now with { FirstParentId = now.SecondParentId, SecondParentId = null };
        }

        return now with { FirstParentId = chosen };
    }

    // "First: Capet [Choose...] [None]".
    private Control MakeParentLine(Lineage lineage, string role, string? parentId, Func<Lineage, string?, Lineage> withParent)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = role, Width = 80, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(parentId == null ? new TextBlock { Text = "none", Opacity = 0.6, VerticalAlignment = VerticalAlignment.Center } : LineageLink(parentId));
        Button choose = new Button { Content = "Choose..." };
        choose.Click += async (sender, e) =>
        {
            List<CharacterRow> rows = LineageListing.RowsWithout(session.Editor.Characters, NotChoosableAsOlder(lineage).ToArray());
            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Choose the older lineage " + lineage.FullName + " comes from", rows, "lineage");
            if (chosen != null)
            {
                RunOnCurrent(lineage.Id, now => new ChangeLineageCommand(withParent(now, chosen), "Set older lineage"));
            }
        };
        line.Children.Add(choose);
        if (parentId != null)
        {
            Button none = new Button { Content = "None" };
            none.Click += (sender, e) => RunOnCurrent(lineage.Id, now => new ChangeLineageCommand(withParent(now, null), "Remove older lineage"));
            line.Children.Add(none);
        }

        return line;
    }

    // The lineages that cannot become an older lineage of this one: itself,
    // every lineage that comes from it at any depth (that would make a
    // circle), and the older lineages it already has (named twice otherwise).
    private List<string?> NotChoosableAsOlder(Lineage lineage)
    {
        CharacterBook book = session.Editor.Characters;
        List<string?> leftOut = new List<string?> { lineage.Id, lineage.FirstParentId, lineage.SecondParentId };
        Queue<string> waiting = new Queue<string>();
        waiting.Enqueue(lineage.Id);
        while (waiting.Count > 0)
        {
            foreach (Lineage branch in book.BranchesOf(waiting.Dequeue()))
            {
                if (!leftOut.Contains(branch.Id))
                {
                    leftOut.Add(branch.Id);
                    waiting.Enqueue(branch.Id);
                }
            }
        }

        return leftOut;
    }

    // The members, each a link with "Leave", and "Add member...".
    private Control MakeMembersArea(Lineage lineage)
    {
        StackPanel area = new StackPanel { Spacing = 3 };
        List<Character> members = session.Editor.Characters.MembersOf(lineage.Id);
        area.Children.Add(Heading("Members (" + members.Count + ")"));
        for (int i = 0; i < members.Count && i < MembersShown; i++)
        {
            string memberId = members[i].Id;
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            line.Children.Add(PersonLink(members[i]));
            Button leave = new Button { Content = "Leave" };
            ToolTip.SetTip(leave, "This person then belongs to no lineage.");
            leave.Click += (sender, e) => RunOnCharacter(memberId, now => now with { LineageId = null }, "Leave lineage");
            line.Children.Add(leave);
            area.Children.Add(line);
        }

        if (members.Count > MembersShown)
        {
            area.Children.Add(new TextBlock { Text = "and " + (members.Count - MembersShown) + " more (search them in Map > Characters...)", Opacity = 0.7 });
        }

        Button add = new Button { Content = "Add member..." };
        ToolTip.SetTip(add, "A person joins this lineage (and leaves their lineage before, if any).");
        add.Click += async (sender, e) =>
        {
            List<CharacterRow> rows = CharacterListing.RowsOf(session.Editor.Characters, CharactersWindow.ShownNumber(session.Editor));
            rows.RemoveAll(row => members.Exists(member => member.Id == row.Id));
            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Who joins " + lineage.FullName + "?", rows);
            if (chosen != null)
            {
                RunOnCharacter(chosen, now => now with { LineageId = lineage.Id }, "Join lineage");
            }
        };
        area.Children.Add(add);
        return area;
    }

    // A change of one character, from the character as it is in the book now.
    private void RunOnCharacter(string characterId, Func<Character, Character> change, string stepName)
    {
        SaveTypedFields();
        Character? now = session.Editor.Characters.Find(characterId);
        if (now != null)
        {
            Run(new ChangeCharacterCommand(change(now), stepName));
        }
    }

    // A lineage's full name as a flat button: a click selects it.
    private Control LineageLink(string lineageId)
    {
        Lineage? lineage = session.Editor.Characters.FindLineage(lineageId);
        Button link = FlatLink(lineage?.FullName ?? lineageId);
        link.Click += (sender, e) => Dispatcher.UIThread.Post(() => Select(lineageId));
        return link;
    }

    // A person's name and years as a flat button: a click opens them in the Characters window.
    private Control PersonLink(Character person)
    {
        Button link = FlatLink(person.ShownName + (person.YearsText.Length > 0 ? " (" + person.YearsText + ")" : ""));
        link.Click += (sender, e) =>
        {
            // Not awaited: the Characters window stays open beside this one,
            // which follows any change by itself (ToolWindows.FollowChanges).
            SaveTypedFields();
            _ = CharactersWindow.ShowAsync(this, session, person.Id, status);
        };
        return link;
    }

    private static Button FlatLink(string text)
    {
        return new Button
        {
            Content = text,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Brushes.SteelBlue,
            Padding = new Thickness(2, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private static TextBlock Heading(string text)
    {
        return new TextBlock { Text = text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) };
    }
}
