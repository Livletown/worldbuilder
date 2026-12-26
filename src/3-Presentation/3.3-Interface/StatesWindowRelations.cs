// StatesWindowRelations.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatesWindow class ("partial class"): the
// selected state's RELATIONS with other states (format 1.19, spec 2.5):
//   - one line per relation, "Alliance with Westmarch, 1200 to 1250",
//     with "Remove"; those in force at the date shown are marked;
//   - an "Add a relation" row: the kind, the other state, the start and
//     the end (each empty when not known), "Add relation";
//   - its leagues (StatesWindowLeagues.cs);
//   - the kinds of relation, shared by the whole map: pick one (or "(new
//     kind)"), type a name, pick a colour, "Save kind"; "Remove kind"
//     removes it with all its relations and leagues (Ctrl+Z brings all
//     back);
//   - "Show its relations on the map" (once the map has a relation or a
//     league, when the relations map mode exists): that mode, with this
//     state chosen (EditingSession.ShowRelationsOf).
// Each button is one undo step (RelationCommands.cs, subset 1.5).
//
// WHY THE STATE IS CHECKED HERE: the commands see only the book of
// characters, not the states; the window refuses a relation with a state
// that no longer exists (undone in the main window meanwhile).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The relations part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    // The kind chosen in the rows, kept while the details are rebuilt (null: the first kind; for the kinds row, "(new kind)").
    private string? chosenRelationKindId;
    private string? editedRelationKindId;

    private Control MakeRelationsArea(AttributeDefinition attribute, PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock { Text = "Relations with other states", FontWeight = FontWeight.SemiBold });
        CharacterBook book = session.Editor.Characters;
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        foreach (StateRelation relation in book.RelationsOf(state.Id))
        {
            bool inForce = shown != null && relation.Span.Covers(shown.Value);
            area.Children.Add(MakeRelationLine(attribute, state, relation, inForce));
        }

        if (book.RelationKinds.Count == 0)
        {
            area.Children.Add(InfoButton.Line("No kind of relation yet: make one below.", "For example Alliance or War.", 0.75));
        }
        else
        {
            area.Children.Add(MakeAddRelationRow(attribute, state, book));
        }

        area.Children.Add(MakeLeaguesArea(state));  // StatesWindowLeagues.cs
        area.Children.Add(MakeRelationKindsRow(book));
        if (book.Relations.Count == 0 && book.Leagues.Count == 0)
        {
            return area;  // the relations map mode is listed only once there is a relation or a league
        }

        Button show = new Button { Content = "Show its relations on the map" };
        ToolTip.SetTip(show, "Shows the map mode \"relations\": this state's partners in the colour of each kind of relation, at the date shown.");
        show.Click += (sender, e) =>
        {
            session.ShowRelationsOf(attributeId, state.Id);
            status("Relations of " + Named(state) + " are shown on the map.");
        };
        area.Children.Add(show);
        return area;
    }

    // "Alliance with Westmarch, 1200 to 1250 (at the date shown)  [Remove]".
    private Control MakeRelationLine(AttributeDefinition attribute, PoliticalState state, StateRelation relation, bool marked)
    {
        DockPanel line = new DockPanel();
        Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 1) };
        remove.Click += (sender, e) => Run(new RemoveStateRelationCommand(relation.Id));
        DockPanel.SetDock(remove, Dock.Right);
        line.Children.Add(remove);
        string kind = session.Editor.Characters.FindRelationKind(relation.KindId)?.ShownName ?? "(unknown kind)";
        PoliticalState? partner = attribute.FindState(relation.PartnerOf(state.Id) ?? "");
        string partnerName = partner == null ? "a state that no longer exists" : Named(partner);
        string text = kind + " with " + partnerName + ", " + relation.Span.InWords + (marked ? " (at the date shown)" : "");
        line.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    // [Alliance v] with [Westmarch v] from [    ] to [    ] [Add relation]
    private Control MakeAddRelationRow(AttributeDefinition attribute, PoliticalState state, CharacterBook book)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
        List<RelationKind> kinds = new List<RelationKind>(book.RelationKinds);
        ComboBox kindBox = new ComboBox { ItemsSource = kinds.ConvertAll(kind => kind.ShownName), MinWidth = 100, Margin = new Thickness(0, 0, 6, 4) };
        int chosen = kinds.FindIndex(kind => kind.Id == chosenRelationKindId);
        kindBox.SelectedIndex = chosen >= 0 ? chosen : 0;
        kindBox.SelectionChanged += (sender, e) => chosenRelationKindId = kindBox.SelectedIndex >= 0 ? kinds[kindBox.SelectedIndex].Id : null;

        List<PoliticalState> others = OtherStatesByName(attribute, state.Id);
        ComboBox partnerBox = new ComboBox
        {
            ItemsSource = others.ConvertAll(other => Named(other)),
            MinWidth = 120,
            PlaceholderText = "(choose a state)",
            Margin = new Thickness(0, 0, 6, 4),
        };
        TextBox startBox = new TextBox { PlaceholderText = "from", Width = 90, Margin = new Thickness(0, 0, 6, 4) };
        TextBox endBox = new TextBox { PlaceholderText = "to", Width = 90, Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(endBox, "The first number at which it no longer holds: a relation from 1200 to 1250 holds in 1249, not in 1250.");
        Button add = new Button { Content = "Add relation", Margin = new Thickness(0, 0, 0, 4) };
        add.Click += (sender, e) =>
        {
            RelationKind? kind = kindBox.SelectedIndex >= 0 ? kinds[kindBox.SelectedIndex] : null;
            PoliticalState? partner = partnerBox.SelectedIndex >= 0 ? others[partnerBox.SelectedIndex] : null;
            AddRelation(state, kind, partner, startBox.Text, endBox.Text);
        };
        row.Children.Add(kindBox);
        row.Children.Add(new TextBlock { Text = "with", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) });
        row.Children.Add(partnerBox);
        row.Children.Add(startBox);
        row.Children.Add(endBox);
        row.Children.Add(new InfoButton("Numbers on the history's scale. From: empty when unknown. To: the first number at which it no longer holds; empty when it still goes on.") { Margin = new Thickness(0, 0, 6, 4) });
        row.Children.Add(add);
        return row;
    }

    // Reads the row and runs the command (or says what is wrong).
    private void AddRelation(PoliticalState state, RelationKind? kind, PoliticalState? partner, string? startText, string? endText)
    {
        if (kind == null || partner == null)
        {
            ShowProblem("Choose a kind and the other state first.");
            return;
        }

        AttributeDefinition? attribute = Current();
        if (attribute?.FindState(state.Id) == null || attribute.FindState(partner.Id) == null)
        {
            ShowProblem("One of the two states no longer exists.");
            return;
        }

        if (!TryReadOptionalNumber(startText, "from", out double? start) || !TryReadOptionalNumber(endText, "to", out double? end))
        {
            return;
        }

        StateRelation relation = new StateRelation(StableIds.NewRelationId(), kind.Id, state.Id, partner.Id) { Span = new DatedSpan(start, end) };
        Run(new AddStateRelationCommand(relation));
    }

    // [(new kind) v] [name] [colour] [Save kind] [Remove kind]
    private Control MakeRelationKindsRow(CharacterBook book)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(InfoButton.Line("Kinds of relation", "Shared by every state of the map.", 0.8));
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
        List<RelationKind> kinds = new List<RelationKind>(book.RelationKinds);
        List<string> names = new List<string> { "(new kind)" };
        names.AddRange(kinds.ConvertAll(kind => kind.ShownName));
        ComboBox pick = new ComboBox { ItemsSource = names, MinWidth = 110, Margin = new Thickness(0, 0, 6, 4) };
        int edited = kinds.FindIndex(kind => kind.Id == editedRelationKindId);
        pick.SelectedIndex = edited + 1;  // -1 + 1 = 0: "(new kind)"
        RelationKind? current = edited >= 0 ? kinds[edited] : null;
        TextBox name = new TextBox { Text = current?.Name ?? "", PlaceholderText = "Name, for example Alliance", Width = 150, Margin = new Thickness(0, 0, 6, 4) };
        string colourText = (current?.Colour ?? DefaultKindColour(kinds.Count)).ToHex();
        pick.SelectionChanged += (sender, e) =>
        {
            editedRelationKindId = pick.SelectedIndex > 0 ? kinds[pick.SelectedIndex - 1].Id : null;
            // After the change: the list must not be removed while it handles it.
            Avalonia.Threading.Dispatcher.UIThread.Post(() => ShowDetails());  // shows the chosen kind's name and colour
        };
        Button save = new Button { Content = current == null ? "Add kind" : "Save kind", Margin = new Thickness(0, 0, 6, 4) };
        save.Click += (sender, e) => SaveRelationKind(current, (name.Text ?? "").Trim(), colourText);
        row.Children.Add(pick);
        row.Children.Add(name);
        row.Children.Add(save);
        if (current != null)
        {
            Button remove = new Button { Content = "Remove kind", Margin = new Thickness(0, 0, 6, 4) };
            ToolTip.SetTip(remove, "Removes this kind and every relation and league of this kind, for every state. Ctrl+Z brings all back.");
            remove.Click += (sender, e) =>
            {
                editedRelationKindId = null;
                Run(new RemoveRelationKindCommand(current.Id));
            };
            row.Children.Add(remove);
        }

        area.Children.Add(row);
        area.Children.Add(AttributeDialog.MakeColourEditor(colourText, text => colourText = text));
        return area;
    }

    private void SaveRelationKind(RelationKind? current, string name, string colourText)
    {
        if (!MapColour.TryParse(colourText.Trim(), out MapColour colour))
        {
            ShowProblem("'" + colourText + "' is not a colour like #3a7bd5.");
            return;
        }

        if (current == null)
        {
            RelationKind made = new RelationKind(StableIds.NewRelationKindId(), name, colour);
            editedRelationKindId = made.Id;
            chosenRelationKindId = made.Id;
            Run(new AddRelationKindCommand(made));
            return;
        }

        Run(new ChangeRelationKindCommand(current with { Name = name, Colour = colour }));
    }

    // Every other state of the attribute, sorted by name (capitals ignored), for the lists.
    private static List<PoliticalState> OtherStatesByName(AttributeDefinition attribute, string stateId)
    {
        List<PoliticalState> others = new List<PoliticalState>();
        foreach (PoliticalState other in attribute.States)
        {
            if (other.Id != stateId)
            {
                others.Add(other);
            }
        }

        others.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return others;
    }

    // A number typed in a box, or null when the box is empty; false (and a problem shown) when it is not a number.
    private bool TryReadOptionalNumber(string? text, string boxName, out double? number)
    {
        number = null;
        string trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0)
        {
            return true;
        }

        if (!AttributeColours.TryReadNumber(trimmed, out double read))
        {
            ShowProblem("'" + trimmed + "' in \"" + boxName + "\" is not a number: write for example 1200 or -250, or leave it empty.");
            return false;
        }

        number = read;
        return true;
    }

    // A new kind's suggested colour: the attribute palette's next one (blue, red, green...).
    private static MapColour DefaultKindColour(int kindCount)
    {
        MapColour.TryParse(AttributeDraft.PaletteColour(kindCount), out MapColour colour);
        return colour;
    }
}
