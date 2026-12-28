// VoterRuleBoard.cs (subset 3.3 Interface)
//
// WHAT: who can vote, built from blocks as in Scratch (the project owner's wish):
// one line of pieces to take, the rule under it, then the rule in words and the
// share of the people it lets vote.
//   - a piece is dragged into the rule, or clicked: it then fills the first empty
//     place, or goes at the end;
//   - a block of the rule is dragged elsewhere, or out of it to remove it;
//   - the round fields of a question choose its trait and its values from a list
//     (PickList.cs); "and", "or", "not" are changed by a click on the word.
// The dragging itself is in VoterRuleBoardDrag.cs, the look in RuleHexagon.cs and
// RuleStack.cs.
//
// WHY THE VALUES ARE IN A LIST and not on the block: a trait may have twenty of
// them, and there may be fifteen traits. A question always takes one short line.
//
// The rule never changes in place: each act makes a new one (subset 1.18) and
// gives it to the page, which saves it as one undo step and shows it again.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What a board is about: it serves for two rules.</summary>
/// <param name="OnBlock">The words on the orange block. Example: "People can vote if".</param>
/// <param name="AfterShare">The words after the share of the people. Example: "of the people can vote at the start".</param>
/// <param name="WithoutRule">What a rule that asks nothing yet means. Example: "Everybody".</param>
/// <param name="ShareOf">Works out this share, from 0 to 1.</param>
internal sealed record RuleBoardWords(string OnBlock, string AfterShare, string WithoutRule, Func<RuleGroup, double> ShareOf);

/// <summary>The blocks of who can vote, or of who can be elected (see the file header).</summary>
internal sealed partial class VoterRuleBoard : Panel
{
    private readonly ElectionDesk desk;
    private readonly Society society;
    private readonly RuleGroup rule;
    private readonly RuleBoardWords about;
    private readonly Action<RuleGroup, VoterRule?> set;
    private readonly WrapPanel pieces = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 6, LineSpacing = 4 };
    private readonly RuleStack stack;
    private readonly Canvas over = new Canvas { IsHitTestVisible = false };  // the block being dragged is drawn here

    /// <summary>Creates the board.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <param name="society">The country whose traits the blocks ask about.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="about">What the rule is for.</param>
    /// <param name="justAdded">The question just put in, whose list of values opens at once; null for none.</param>
    /// <param name="set">Called with the new rule after each act, and with the question just put in, if any.</param>
    public VoterRuleBoard(ElectionDesk desk, Society society, RuleGroup rule, RuleBoardWords about, VoterRule? justAdded, Action<RuleGroup, VoterRule?> set)
    {
        this.desk = desk;
        this.society = society;
        this.rule = rule;
        this.about = about;
        this.set = set;
        Background = Brushes.Transparent;  // so that the whole board feels the mouse
        FillPieces(FirstTraitNotAsked());
        stack = new RuleStack(about.OnBlock, Whole());
        StackPanel content = new StackPanel { Spacing = 6 };
        content.Children.Add(pieces);
        content.Children.Add(stack);
        content.Children.Add(InWords());
        Children.Add(content);
        Children.Add(over);
        if (justAdded is RuleIs question)
        {
            bool wasOpened = false;  // the board comes back each time its page is shown again; the list only opens once
            AttachedToVisualTree += (sender, e) =>
            {
                if (!wasOpened)
                {
                    wasOpened = true;
                    Dispatcher.UIThread.Post(() => OpenValues(question), DispatcherPriority.Background);
                }
            };
        }
    }

    /// <summary>The pieces to take, in their order: the question, and, or, not (for tests).</summary>
    internal WrapPanel Pieces
    {
        get { return pieces; }
    }

    /// <summary>The block that holds the rule (for tests).</summary>
    internal RuleStack Stack
    {
        get { return stack; }
    }

    // The rule as a sentence, and a bar of who can vote.
    private Control InWords()
    {
        double share = about.ShareOf(rule);
        StackPanel words = new StackPanel { Spacing = 3 };
        words.Children.Add(new TextBlock { Text = !SittingRule.SaysSomething(rule) ? about.WithoutRule : VoterRuleWords.Of(rule, society.Traits), TextWrapping = TextWrapping.Wrap });
        Grid bar = new Grid { ColumnDefinitions = new ColumnDefinitions(new GridLength(Math.Max(0.001, share), GridUnitType.Star) + "," + new GridLength(Math.Max(0.001, 1 - share), GridUnitType.Star)), Height = 8, Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
        Border can = new Border { CornerRadius = new CornerRadius(3) };
        Border cannot = new Border { CornerRadius = new CornerRadius(3), Margin = new Thickness(2, 0, 0, 0) };
        UiColours.Paint(can, Border.BackgroundProperty, UiColours.LikeBrush);
        UiColours.Paint(cannot, Border.BackgroundProperty, UiColours.LineBrush);
        Grid.SetColumn(cannot, 1);
        bar.Children.Add(can);
        bar.Children.Add(cannot);
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(bar);
        line.Children.Add(new TextBlock { Text = OutcomeWords.Percent(share) + " " + about.AfterShare, FontSize = 12 });
        words.Children.Add(line);
        return words;
    }

    // The pieces: a question about the trait chosen, then and, or, not with their empty places.
    private void FillPieces(Trait? asked)
    {
        pieces.Children.Clear();
        if (asked != null)
        {
            RuleIs question = new RuleIs(asked.Id, Array.Empty<string>());
            RuleHexagon look = new RuleHexagon(question);
            look.Children.Add(Field(asked.Name, "Ask about another trait", field => PickTrait(field, id => FillPieces(society.FindTrait(id)))));
            look.Children.Add(Text("is..."));
            pieces.Children.Add(Piece(question, look, "a question about " + asked.Name));
        }

        foreach (RuleGroupKind kind in new[] { RuleGroupKind.All, RuleGroupKind.Any, RuleGroupKind.None })
        {
            RuleGroup group = new RuleGroup(kind, new List<VoterRule>());
            RuleHexagon look = new RuleHexagon(group);
            if (kind != RuleGroupKind.None)
            {
                look.Children.Add(new RuleSlot(group, 24));
            }

            look.Children.Add(Text(WordOf(kind, 0, 1)));
            look.Children.Add(new RuleSlot(group, 24));
            pieces.Children.Add(Piece(group, look, WordOf(kind, 0, 1)));
        }
    }

    // A question about something new is the likeliest next one.
    private Trait? FirstTraitNotAsked()
    {
        foreach (Trait trait in society.Traits)
        {
            if (!Asks(rule, trait.Id))
            {
                return trait;
            }
        }

        return society.Traits.Count > 0 ? society.Traits[0] : null;
    }

    private static bool Asks(RuleGroup group, string traitId)
    {
        foreach (VoterRule block in group.Blocks)
        {
            if ((block is RuleIs question && question.TraitId == traitId) || (block is RuleGroup inside && Asks(inside, traitId)))
            {
                return true;
            }
        }

        return false;
    }

    // One piece to take. It can have the keyboard, and Enter or a click adds it.
    private Control Piece(VoterRule block, RuleHexagon look, string words)
    {
        Border piece = new Border { Child = look, Focusable = true, CornerRadius = new CornerRadius(4), Padding = new Thickness(1), Cursor = new Cursor(StandardCursorType.Hand) };
        AutomationProperties.SetName(piece, "Add " + words);
        ToolTip.SetTip(piece, "Drag it into the rule, or click to add it");
        piece.PointerPressed += (sender, e) => Press(look, e);
        piece.KeyDown += (sender, e) =>
        {
            if (e.Key is Key.Enter or Key.Space && ReferenceEquals(e.Source, piece))
            {
                e.Handled = true;
                Add(block);
            }
        };
        return piece;
    }

    // A click on a piece: a question fills the first empty place or goes at the end; and, or, not take the whole rule in.
    private void Add(VoterRule block)
    {
        RuleGroup? incomplete = VoterRuleEditing.FirstIncomplete(rule);
        if (block is RuleGroup group && incomplete == null)
        {
            // The outermost "and" does not show when it holds one block: what one sees is that block.
            RuleGroup seen = rule.Kind == RuleGroupKind.All && rule.Blocks.Count == 1 && rule.Blocks[0] is RuleGroup only ? only : rule;
            if (seen.Kind == group.Kind && seen.Blocks.Count > 1)
            {
                desk.Say("The whole rule is already joined by \"" + WordOf(group.Kind, 0, 2) + "\": add a question, or drag this block onto one.");
                return;
            }

            Save(VoterRuleEditing.Wrap(rule, group.Kind), null);
            return;
        }

        RuleGroup into = incomplete ?? rule;
        PutIn(block, into, into.Blocks.Count);
    }

    // Puts a block in a group.
    private void PutIn(VoterRule block, RuleGroup into, int index)
    {
        bool isNew = !VoterRuleEditing.Holds(rule, block);
        Save(VoterRuleEditing.Put(rule, block, into, index), isNew && block is RuleIs ? block : null);
    }

    // Gives the new rule; says why when it has not changed.
    private void Save(RuleGroup changed, VoterRule? justAdded)
    {
        if (ReferenceEquals(changed, rule))
        {
            desk.Say("That block cannot go there: at most " + VoterRuleEditing.MostLevels + " blocks inside one another.");
            return;
        }

        set(changed, justAdded);
    }
}
