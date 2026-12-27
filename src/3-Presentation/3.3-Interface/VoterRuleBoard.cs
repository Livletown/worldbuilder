// VoterRuleBoard.cs (subset 3.3 Interface)
//
// WHAT: who can vote, built from blocks like a Scratch program (the project
// owner's wish): at the top the pieces to take, under them the rule, then the
// rule in words and the share of the people it lets vote.
//   - a piece is dragged into the rule, or clicked: it then goes at its end;
//   - a block of the rule is dragged elsewhere, or out of it to remove it;
//   - a click on a value chooses it; "is" becomes "is not" by a click.
// The dragging itself is in VoterRuleBoardDrag.cs, the look in RuleBlock.cs.
//
// The rule never changes in place: each act makes a new one (subset 1.18) and
// gives it to the page, which saves it as one undo step and shows it again.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The blocks of who can vote (see the file header).</summary>
internal sealed partial class VoterRuleBoard : Panel
{
    // In the order of RuleGroupKind.
    private static readonly string[] GroupWords = { "all of these are true", "at least one of these is true", "none of these is true" };
    private static readonly string[] PieceWords = { "All of...", "At least one of...", "None of..." };

    private readonly ElectionDesk desk;
    private readonly Society society;
    private readonly RuleGroup rule;
    private readonly Action<RuleGroup> set;
    private readonly WrapPanel pieces = new WrapPanel { Orientation = Orientation.Horizontal };
    private readonly RuleBlock hat;
    private readonly Canvas over = new Canvas { IsHitTestVisible = false };  // the block being dragged is drawn here

    /// <summary>Creates the board.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <param name="society">The country whose traits the blocks ask about.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="set">Called with the new rule after each act.</param>
    public VoterRuleBoard(ElectionDesk desk, Society society, RuleGroup rule, Action<RuleGroup> set)
    {
        this.desk = desk;
        this.society = society;
        this.rule = rule;
        this.set = set;
        Background = Brushes.Transparent;  // so that the whole board feels the mouse
        foreach (Trait trait in society.Traits)
        {
            pieces.Children.Add(Piece(new RuleIs(trait.Id, Array.Empty<string>()), trait.Name + " is..."));
        }

        for (int kind = 0; kind < PieceWords.Length; kind++)
        {
            pieces.Children.Add(Piece(new RuleGroup((RuleGroupKind)kind, new List<VoterRule>()), PieceWords[kind]));
        }

        hat = MakeGroup(rule, true);
        StackPanel content = new StackPanel { Spacing = 6 };
        content.Children.Add(pieces);
        content.Children.Add(hat);
        content.Children.Add(InWords());
        Children.Add(content);
        Children.Add(over);
    }

    /// <summary>The pieces to take, in their order (for tests).</summary>
    internal WrapPanel Pieces
    {
        get { return pieces; }
    }

    /// <summary>The outermost block (for tests).</summary>
    internal RuleBlock Hat
    {
        get { return hat; }
    }

    // The rule as a sentence, and a bar of who can vote.
    private Control InWords()
    {
        double share = ElectionRun.ShareWhoCanVote(society, rule);
        StackPanel words = new StackPanel { Spacing = 3 };
        words.Children.Add(new TextBlock { Text = VoterRuleWords.Of(rule, society.Traits), TextWrapping = TextWrapping.Wrap });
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
        line.Children.Add(new TextBlock { Text = OutcomeWords.Percent(share) + " of the people can vote at the start", FontSize = 12 });
        words.Children.Add(line);
        return words;
    }

    // One piece to take. It is a button, so the keyboard can use it too.
    private Button Piece(VoterRule block, string words)
    {
        TextBlock text = new TextBlock { Text = words, FontSize = 12 };
        RuleBlock look = new RuleBlock(block, text, null) { IsPiece = block is RuleGroup };
        Button button = new Button { Content = look, Classes = { "icon" }, Padding = new Thickness(1), Margin = new Thickness(0, 0, 4, 4), Cursor = new Cursor(StandardCursorType.Hand) };
        AutomationProperties.SetName(button, "Add the block " + words);
        ToolTip.SetTip(button, "Drag it into the rule, or click to add it at the end");
        button.Click += (sender, e) => PutIn(block, rule, rule.Blocks.Count);
        button.AddHandler(PointerPressedEvent, (sender, e) => Press(look, e), RoutingStrategies.Tunnel);
        return button;
    }

    private RuleBlock MakeBlock(VoterRule block)
    {
        RuleBlock made = block is RuleGroup group ? MakeGroup(group, false) : MakeQuestion((RuleIs)block);
        made.Cursor = new Cursor(StandardCursorType.SizeAll);
        made.PointerPressed += (sender, e) => Press(made, e);
        return made;
    }

    private RuleBlock MakeGroup(RuleGroup group, bool isHat)
    {
        ComboBox kinds = new ComboBox { ItemsSource = GroupWords, SelectedIndex = (int)group.Kind, MinHeight = 24, Padding = new Thickness(8, 2), Background = UiColours.LightFill, Foreground = UiColours.DarkInk, Cursor = Cursor.Default };
        kinds.SelectionChanged += (sender, e) => set(VoterRuleEditing.Replace(rule, group, new RuleGroup((RuleGroupKind)Math.Max(0, kinds.SelectedIndex), group.Blocks)));
        StackPanel head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        head.Children.Add(new TextBlock { Text = isHat ? "People can vote when" : "when", VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold });
        head.Children.Add(kinds);
        if (!isHat)
        {
            head.Children.Add(RemoveButton(group));
        }

        StackPanel inside = new StackPanel();
        foreach (VoterRule block in group.Blocks)
        {
            inside.Children.Add(MakeBlock(block));
        }

        if (group.Blocks.Count == 0)
        {
            inside.Children.Add(new TextBlock { Text = isHat ? "Everybody can vote. Drop a block here to choose who." : "Drop blocks here", FontSize = 12, FontStyle = FontStyle.Italic, Margin = new Thickness(12, 8, 12, 4), IsHitTestVisible = false });
        }

        return new RuleBlock(group, head, inside) { IsHat = isHat };
    }

    private RuleBlock MakeQuestion(RuleIs question)
    {
        Trait? trait = society.FindTrait(question.TraitId);
        WrapPanel head = new WrapPanel { Orientation = Orientation.Horizontal, MaxWidth = 340 };
        head.Children.Add(new TextBlock { Text = trait?.Name ?? "A trait that is gone", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        head.Children.Add(Chip(question.IsNot ? "is not" : "is", true, "Click to turn it into " + (question.IsNot ? "is" : "is not"), () => new RuleIs(question.TraitId, question.ValueIds, !question.IsNot), question));
        foreach (TraitValue value in trait?.Values ?? new List<TraitValue>())
        {
            bool chosen = new List<string>(question.ValueIds).Contains(value.Id);
            head.Children.Add(Chip(value.Name, chosen, chosen ? "Click to leave it out" : "Click to choose it", () => WithValue(question, value.Id, !chosen), question));
        }

        DockPanel whole = new DockPanel();
        Button cross = RemoveButton(question);
        cross.VerticalAlignment = VerticalAlignment.Top;
        DockPanel.SetDock(cross, Dock.Right);
        whole.Children.Add(cross);
        whole.Children.Add(head);
        return new RuleBlock(question, whole, null);
    }

    private static RuleIs WithValue(RuleIs question, string valueId, bool chosen)
    {
        List<string> values = new List<string>(question.ValueIds);
        values.Remove(valueId);
        if (chosen)
        {
            values.Add(valueId);
        }

        return new RuleIs(question.TraitId, values, question.IsNot);
    }

    // A small round button on a block: white when it is chosen, only an outline when it is not.
    private Button Chip(string words, bool chosen, string tip, Func<VoterRule> change, VoterRule block)
    {
        Button chip = new Button
        {
            Content = words, Padding = new Thickness(8, 1), MinHeight = 22, FontSize = 12, CornerRadius = new CornerRadius(11), Margin = new Thickness(0, 1, 4, 1),
            Background = chosen ? UiColours.LightFill : Brushes.Transparent, Foreground = chosen ? UiColours.DarkInk : UiColours.LightInk,
            BorderBrush = UiColours.LightFill, BorderThickness = new Thickness(1), Cursor = new Cursor(StandardCursorType.Hand),
        };
        ToolTip.SetTip(chip, tip);
        chip.Click += (sender, e) => set(VoterRuleEditing.Replace(rule, block, change()));
        return chip;
    }

    private Button RemoveButton(VoterRule block)
    {
        Button cross = new Button { Content = UiIcon.Small("Close", 11), Classes = { "icon" }, VerticalAlignment = VerticalAlignment.Center, Foreground = UiColours.LightInk, Padding = new Thickness(4, 0), Cursor = Cursor.Default };
        AutomationProperties.SetName(cross, "Remove this block");
        ToolTip.SetTip(cross, "Remove this block");
        cross.Click += (sender, e) => set(VoterRuleEditing.Without(rule, block));
        return cross;
    }

    // Puts a block in a group; says why when the rule does not change.
    private void PutIn(VoterRule block, RuleGroup into, int index)
    {
        RuleGroup changed = VoterRuleEditing.Put(rule, block, into, index);
        if (ReferenceEquals(changed, rule))
        {
            desk.Say("That block cannot go there: at most " + VoterRuleEditing.MostLevels + " blocks inside one another.");
            return;
        }

        set(changed);
    }
}
