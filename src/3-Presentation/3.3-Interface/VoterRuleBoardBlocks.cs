// VoterRuleBoardBlocks.cs (subset 3.3 Interface)
//
// WHAT: another part of the VoterRuleBoard class ("partial class"): makes the
// blocks of the rule: the questions with their fields, and the "and", "or", "not"
// that hold them.
//
// HOW THE RULE IS SHOWN: its outermost group is "all of" (subset 1.18). With one
// block it is simply that block, with none an empty place; from two on, it is an
// "and" like any other. "None of" is "not A", or "neither A nor B".

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Making the blocks (see the file header).</summary>
internal sealed partial class VoterRuleBoard
{
    private const double FieldWidth = 170;  // a longer choice is cut with "..."; the pointer shows it whole

    /// <summary>The last list opened (for tests).</summary>
    internal PickList? OpenList { get; private set; }

    private Control Whole()
    {
        if (rule.Kind != RuleGroupKind.All || rule.Blocks.Count > 1)
        {
            return MakeGroup(rule);
        }

        return rule.Blocks.Count == 0 ? Slot(rule) : MakeBlock(rule.Blocks[0]);
    }

    private RuleHexagon MakeBlock(VoterRule block)
    {
        return block is RuleGroup group ? MakeGroup(group) : MakeQuestion((RuleIs)block);
    }

    private RuleHexagon MakeGroup(RuleGroup group)
    {
        RuleHexagon hexagon = Draggable(new RuleHexagon(group));
        int places = Math.Max(group.Blocks.Count, VoterRuleEditing.Places(group.Kind));
        for (int i = 0; i < places; i++)
        {
            if (i > 0 || group.Kind == RuleGroupKind.None)
            {
                hexagon.Children.Add(JoinWord(group, WordOf(group.Kind, i, places)));
            }

            hexagon.Children.Add(i < group.Blocks.Count ? MakeBlock(group.Blocks[i]) : Slot(group));
        }

        return hexagon;
    }

    // "and", "or", "not", or "neither ... nor ...": the word before the block number "place" ("and" and "or": between two).
    private static string WordOf(RuleGroupKind kind, int place, int places)
    {
        return kind switch
        {
            RuleGroupKind.All => "and",
            RuleGroupKind.Any => "or",
            _ => places == 1 ? "not" : place == 0 ? "neither" : "nor",
        };
    }

    private RuleHexagon MakeQuestion(RuleIs question)
    {
        Trait? trait = society.FindTrait(question.TraitId);
        RuleHexagon hexagon = Draggable(new RuleHexagon(question));
        hexagon.Children.Add(Field(trait?.Name ?? "A trait that is gone", "Ask about another trait", field => PickTrait(field, id =>
        {
            if (id != question.TraitId)
            {
                RuleIs other = new RuleIs(id, Array.Empty<string>(), question.IsNot);
                set(VoterRuleEditing.Replace(rule, question, other), other);
            }
        })));

        Button isOrNot = Field(question.IsNot ? "is not" : "is", "Click to turn it into " + (question.IsNot ? "is" : "is not"), null);
        isOrNot.Click += (sender, e) => set(VoterRuleEditing.Replace(rule, question, new RuleIs(question.TraitId, question.ValueIds, !question.IsNot)), null);
        hexagon.Children.Add(isOrNot);

        List<string> names = new List<string>();
        foreach (string valueId in question.ValueIds)
        {
            names.Add(trait?.FindValue(valueId)?.Name ?? "?");
        }

        Button values = Field(names.Count == 0 ? "choose" : string.Join(" or ", names), names.Count == 0 ? "Choose the values" : string.Join(" or ", names), field => PickValues(field, trait, question));
        values.Name = "Values";
        if (names.Count == 0)
        {
            values.Background = UiColours.LightFill;  // white: something is still to be chosen here
            values.Foreground = UiColours.DarkInk;
        }

        hexagon.Children.Add(values);
        return hexagon;
    }

    // A round field on a block, a little darker than it. With a list, it has an arrow and opens it.
    private static Button Field(string words, string tip, Action<Button>? open)
    {
        TextBlock text = new TextBlock { Text = words, FontSize = 12, MaxWidth = FieldWidth, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        StackPanel content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        content.Children.Add(text);
        Button field = new Button
        {
            Content = content, Classes = { "ruleField" }, Padding = new Thickness(8, 0), MinHeight = 20, Height = 20, CornerRadius = new CornerRadius(10), Margin = new Thickness(0),
            Background = new SolidColorBrush(Colors.Black, 0.2), Foreground = UiColours.LightInk, BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Center, Cursor = new Cursor(StandardCursorType.Hand),
        };
        if (open != null)
        {
            content.Children.Add(UiIcon.Small("Down", 8));
            field.Click += (sender, e) => open(field);
        }

        ToolTip.SetTip(field, tip);
        AutomationProperties.SetName(field, words + ". " + tip);
        return field;
    }

    private static TextBlock Text(string words)
    {
        return new TextBlock { Text = words, FontSize = 12, Foreground = UiColours.LightInk, VerticalAlignment = VerticalAlignment.Center };
    }

    // The word between two blocks: a click changes it, or takes it away.
    private Button JoinWord(RuleGroup group, string words)
    {
        Button word = Field(words, "Click to change it", null);
        word.Background = Brushes.Transparent;
        word.Padding = new Thickness(2, 0);
        word.FontWeight = FontWeight.SemiBold;
        MenuFlyout menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        string[] choices = { "and: all of them", "or: at least one of them", group.Blocks.Count < 2 ? "not" : "neither, nor: none of them" };
        for (int kind = 0; kind < choices.Length; kind++)
        {
            RuleGroupKind other = (RuleGroupKind)kind;  // each entry needs its own
            MenuItem entry = new MenuItem { Header = choices[kind], ToggleType = MenuItemToggleType.Radio, IsChecked = other == group.Kind };
            entry.Click += (sender, e) =>
            {
                if (other != group.Kind)
                {
                    set(VoterRuleEditing.Replace(rule, group, new RuleGroup(other, group.Blocks)), null);
                }
            };
            menu.Items.Add(entry);
        }

        bool isWholeAnd = ReferenceEquals(group, rule) && group.Kind == RuleGroupKind.All;
        MenuItem keep = new MenuItem { Header = "Take this word away, keep the rest", IsEnabled = !isWholeAnd };
        keep.Click += (sender, e) => set(VoterRuleEditing.Unwrap(rule, group), null);
        MenuItem remove = new MenuItem { Header = "Remove with what is inside" };
        remove.Click += (sender, e) => Remove(group);
        menu.Items.Add(new Separator());
        menu.Items.Add(keep);
        menu.Items.Add(remove);
        word.Flyout = menu;
        return word;
    }

    // An empty place; a click offers what can go there, for those who do not drag.
    private RuleSlot Slot(RuleGroup group)
    {
        RuleSlot slot = new RuleSlot(group) { Cursor = new Cursor(StandardCursorType.Hand) };
        ToolTip.SetTip(slot, "Drop a block here, or click to choose a trait");
        slot.PointerPressed += (sender, e) =>
        {
            e.Handled = true;
            PickTrait(slot, id => PutIn(new RuleIs(id, Array.Empty<string>()), group, group.Blocks.Count));
        };
        return slot;
    }

    // A block of the rule: it can be dragged, and a right click offers to remove it.
    private RuleHexagon Draggable(RuleHexagon hexagon)
    {
        hexagon.Cursor = new Cursor(StandardCursorType.SizeAll);
        hexagon.PointerPressed += (sender, e) => Press(hexagon, e);
        MenuItem remove = new MenuItem { Header = "Remove this block" };
        remove.Click += (sender, e) => Remove(hexagon.Rule);
        hexagon.ContextFlyout = new MenuFlyout { Items = { remove } };
        return hexagon;
    }

    private void Remove(VoterRule block)
    {
        set(ReferenceEquals(block, rule) ? new RuleGroup(RuleGroupKind.All, new List<VoterRule>()) : VoterRuleEditing.Without(rule, block), null);
    }

    private void PickTrait(Control under, Action<string> picked)
    {
        OpenList = PickList.ShowOne(under, new List<Trait>(society.Traits).ConvertAll(trait => new PickEntry(trait.Id, trait.Name)), "No trait yet: add one on the page People.", picked);
    }

    private void PickValues(Control under, Trait? trait, RuleIs question)
    {
        List<PickEntry> entries = trait == null ? new List<PickEntry>() : new List<TraitValue>(trait.Values).ConvertAll(value => new PickEntry(value.Id, value.Name, value.Colour));
        string whyEmpty = trait == null ? "This trait is gone: choose another one." : "No value yet: add one on the page People.";
        OpenList = PickList.ShowSeveral(under, entries, question.ValueIds, whyEmpty, chosen =>
        {
            // If the country changed while the list was open (Undo), this board is an old one: its rule must not come back.
            if (Equals(desk.Society, society))
            {
                set(VoterRuleEditing.Replace(rule, question, new RuleIs(question.TraitId, chosen, question.IsNot)), null);
            }
        });
    }

    // Opens the values of a question just put in: they are what one chooses next.
    private void OpenValues(RuleIs question)
    {
        foreach (Visual one in stack.GetVisualDescendants())
        {
            if (one is RuleHexagon hexagon && ReferenceEquals(hexagon.Rule, question) && hexagon.Children[^1] is Button values)
            {
                PickValues(values, society.FindTrait(question.TraitId), question);
                return;
            }
        }
    }
}
