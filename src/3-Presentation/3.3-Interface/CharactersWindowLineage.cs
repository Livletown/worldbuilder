// CharactersWindowLineage.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// selected character's lineage (format 1.14): the dynasty or house they
// belong to, "Choose...", "None", and "From parents" (the lineage the father's
// and mother's lineages and their rules give, LineageInheritance in
// subset 1.9). Each button is one undo step. The descendants of someone who
// joins a dynasty follow, unless the list beside the buttons says otherwise
// (DescendantsBox.cs).

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The lineage part of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    // Do the descendants follow? Kept while this window is open.
    private DescendantsChoice descendantsChoice = DescendantsChoice.Follow;

    // "Dynasty: House Valois [Choose...] [None] [From parents] [Descendants follow]".
    private Control MakeLineageLine(Character person)
    {
        WrapPanel line = new WrapPanel();
        line.Children.Add(new TextBlock { Text = "Dynasty", Width = 70, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        Lineage? lineage = session.Editor.Characters.FindLineage(person.LineageId);
        line.Children.Add(new TextBlock { Text = lineage?.FullName ?? "none", Opacity = lineage == null ? 0.6 : 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        Button choose = new Button { Content = "Choose...", Margin = new Thickness(0, 0, 6, 0) };
        choose.Click += async (sender, e) =>
        {
            if (LineageListing.RowsWithout(session.Editor.Characters, person.LineageId).Count == 0)
            {
                problemText.Text = session.Editor.Characters.Lineages.Count == 0
                    ? "There are no dynasties yet: add some with World > Dynasties..."
                    : session.Editor.Characters.ShortNameOf(person) + " is already in the only dynasty there is.";
                return;
            }

            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Choose the dynasty of " + session.Editor.Characters.ShortNameOf(person), LineageList.MakeChooser(session, person.LineageId));
            if (chosen != null)
            {
                JoinDynasty(person.Id, chosen, "Set dynasty");
            }
        };
        line.Children.Add(choose);
        if (lineage != null)
        {
            Button none = new Button { Content = "None", Margin = new Thickness(0, 0, 6, 0) };
            none.Click += (sender, e) => RunOnCurrent(person.Id, now => new ChangeCharacterCommand(now with { LineageId = null }, "Leave dynasty"));
            line.Children.Add(none);
        }

        Button byRule = new Button { Content = "From parents" };
        ToolTip.SetTip(byRule, "The dynasty this person gets from their father's and mother's dynasties and their rules.");
        byRule.Click += (sender, e) =>
        {
            SaveTypedFields();
            Character? now = session.Editor.Characters.Find(person.Id);
            string? byRuleId = now == null ? null : LineageInheritance.LineageByRule(session.Editor.Characters, now,
                FunctionRanks.StateLevelsOf(session.Editor.Attributes));
            if (byRuleId == null)
            {
                // Perhaps a founder: quietly removing their dynasty would surprise.
                problemText.Text = "Neither parent has a dynasty.";
                return;
            }

            JoinDynasty(person.Id, byRuleId, "Dynasty from parents");
        };
        line.Children.Add(byRule);
        if (HasChildren(person.Id))
        {
            line.Children.Add(new DescendantsBox(descendantsChoice, choice => descendantsChoice = choice) { Margin = new Thickness(6, 0, 0, 0) });
        }

        return line;
    }

    private bool HasChildren(string characterId)
    {
        CharacterBook book = session.Editor.Characters;
        return book.ChildrenOf(characterId, false).Count + book.ChildrenOf(characterId, true).Count > 0;
    }

    // One undo step; the message tells how many descendants followed.
    private void JoinDynasty(string characterId, string lineageId, string stepName)
    {
        SaveTypedFields();
        CharacterBook before = session.Editor.Characters;
        Run(new JoinLineageCommand(characterId, lineageId, descendantsChoice, stepName));
        if (lastProblem == null)
        {
            Tell(DescendantsBox.ResultWords(stepName, before, session.Editor.Characters, characterId));
        }
    }
}
