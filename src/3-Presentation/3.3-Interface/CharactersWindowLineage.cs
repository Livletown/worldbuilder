// CharactersWindowLineage.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// selected character's lineage (format 1.14): the dynasty or house they
// belong to, "Choose...", "None", and "By rule" (the lineage the father's
// and mother's lineages and their rules give, LineageInheritance in
// subset 1.9). Each button is one undo step.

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
    // "Lineage: House Valois [Choose...] [None] [By rule]".
    private Control MakeLineageLine(Character person)
    {
        WrapPanel line = new WrapPanel();
        line.Children.Add(new TextBlock { Text = "Lineage", Width = 70, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        Lineage? lineage = session.Editor.Characters.FindLineage(person.LineageId);
        line.Children.Add(new TextBlock { Text = lineage?.FullName ?? "none", Opacity = lineage == null ? 0.6 : 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        Button choose = new Button { Content = "Choose...", Margin = new Thickness(0, 0, 6, 0) };
        choose.Click += async (sender, e) =>
        {
            List<CharacterRow> rows = LineageListing.RowsWithout(session.Editor.Characters, person.LineageId);
            if (rows.Count == 0)
            {
                problemText.Text = session.Editor.Characters.Lineages.Count == 0
                    ? "There are no lineages yet: add some with Map > Lineages..."
                    : person.ShownName + " is already in the only lineage there is.";
                return;
            }

            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Choose the lineage of " + person.ShownName, rows, "lineage");
            if (chosen != null)
            {
                RunOnCurrent(person.Id, now => new ChangeCharacterCommand(now with { LineageId = chosen }, "Set lineage"));
            }
        };
        line.Children.Add(choose);
        if (lineage != null)
        {
            Button none = new Button { Content = "None", Margin = new Thickness(0, 0, 6, 0) };
            none.Click += (sender, e) => RunOnCurrent(person.Id, now => new ChangeCharacterCommand(now with { LineageId = null }, "Leave lineage"));
            line.Children.Add(none);
        }

        Button byRule = new Button { Content = "By rule" };
        ToolTip.SetTip(byRule, "The lineage this person gets from their father's and mother's lineages and their rules.");
        byRule.Click += (sender, e) =>
        {
            SaveTypedFields();
            Character? now = session.Editor.Characters.Find(person.Id);
            string? byRuleId = now == null ? null : LineageInheritance.LineageByRule(session.Editor.Characters, now,
                FunctionRanks.StateLevelsOf(session.Editor.Attributes));
            if (now != null && byRuleId == null && now.LineageId != null)
            {
                // A founder: the rule gives nothing, and quietly removing their lineage would surprise.
                problemText.Text = "Neither parent has a lineage, so the rule gives none: nothing changed.";
                return;
            }

            RunOnCurrent(person.Id, current => new ChangeCharacterCommand(current with { LineageId = byRuleId }, "Lineage by rule"));
        };
        line.Children.Add(byRule);
        return line;
    }
}
