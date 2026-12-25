// LineagesWindowFields.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineagesWindow class ("partial class"): the
// boxes of the selected lineage's own fields (name, label, colour,
// founded, rule for newborns, notes) and the keys Ctrl+Z / Ctrl+Y.
//
// TYPED FIELDS ARE NEVER LOST (as in the Characters window): the boxes are
// saved by "Save changes", and also, as their own undo step, before any
// other button of the window runs its command, when another lineage is
// picked, and when the window closes (SaveTypedFields).

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The fields part of the Lineages window (see the file header).</summary>
public sealed partial class LineagesWindow
{
    /// <summary>The rules for newborns as the list shows them, in the order of LineageRule.</summary>
    public static readonly string[] RuleNames =
    {
        "Father's lineage",
        "Mother's lineage",
        "Higher-ranked parent's lineage (the father, until functions exist)",
    };

    // Reads the boxes of the details shown: the command that would save
    // them, or null when nothing differs or a box is wrong. Null when no
    // lineage is shown.
    private Func<ICharacterCommand?>? typedFields;

    // True when a box of the details shown differs from the lineage as the
    // boxes were filled, or holds a colour or number that cannot be read:
    // only then do the boxes count as typed (the window does not block the
    // main window, so the lineage can change meanwhile; an undo made there
    // must not be put back by saving boxes the user never touched). Null
    // when no lineage is shown.
    private Func<bool>? fieldsChanged;

    // Saves typed fields that differ from the book (see the file header).
    // Returns true when something was saved.
    /// <inheritdoc/>
    public void SaveTypedText()
    {
        if (SaveTypedFields())
        {
            Dispatcher.UIThread.Post(() => Refresh(browser.SelectedRow?.Id));
        }
    }

    private bool SaveTypedFields()
    {
        Func<ICharacterCommand?>? read = typedFields;
        typedFields = null;
        ICharacterCommand? command = read?.Invoke();
        return command != null && Execute(command).WasDone;
    }

    // Name, label, colour, founded, rule and notes, saved together (one undo step).
    private Control MakeFieldsArea(Lineage lineage)
    {
        LineageBoxes boxes = new LineageBoxes(lineage, session.Names.Library.ListNames());
        Lineage filled = lineage with { Notes = lineage.Notes.Trim() };  // as Read gives it when nothing was typed
        fieldsChanged = () => boxes.Read(lineage, lineage) != filled;
        typedFields = () =>
        {
            if (!fieldsChanged())
            {
                return null;  // the boxes show the lineage as it was read: nothing typed
            }

            Lineage? now = session.Editor.Characters.FindLineage(lineage.Id);
            Lineage? changed = now == null ? null : boxes.Read(lineage, now);

            // Nothing typed differs: no command, so no "Nothing changed." message.
            return changed == null || changed == now ? null : new ChangeLineageCommand(changed);
        };

        Button save = new Button { Content = "Save changes" };
        save.Click += (sender, e) =>
        {
            Lineage? now = session.Editor.Characters.FindLineage(lineage.Id);
            Lineage? changed = now == null ? null : boxes.Read(lineage, now);
            if (changed == null)
            {
                problemText.Text = "The colour must be like #3a7bd5, and the founding number a number such as 987 (or left empty).";
                return;
            }

            typedFields = null;  // saved right here, not a second time by Run
            Run(new ChangeLineageCommand(changed));
        };

        StackPanel area = new StackPanel { Spacing = 4 };
        // Generate (format 1.17): a lineage name from its list, put in the name box.
        area.Children.Add(NameGeneration.BoxWithButton(
            session.Names,
            boxes.Name,
            avoid => NameGeneration.ForLineage(session, (session.Editor.Characters.FindLineage(lineage.Id) ?? lineage) with { NameList = boxes.ReadNameList() }, avoid),
            message => statusText.Text = message));
        area.Children.Add(Labelled("Label", boxes.Label));
        area.Children.Add(Labelled("Colour", AttributeDialog.MakeColourEditor(boxes.ColourText, text => boxes.ColourText = text)));
        area.Children.Add(Labelled("Founded", boxes.Founded.Row));
        area.Children.Add(Labelled("Newborns", boxes.Rule));
        area.Children.Add(Labelled("Name list", boxes.NameList));
        area.Children.Add(boxes.Tags);
        area.Children.Add(boxes.Notes);
        area.Children.Add(save);
        return area;
    }

    // The boxes of one lineage's fields, and how to read them back.
    private sealed class LineageBoxes
    {
        public LineageBoxes(Lineage lineage, List<string> listNames)
        {
            NameListItems = NameListChoices.Items(listNames, lineage.NameList);
            NameList = new ComboBox { ItemsSource = NameListItems, SelectedIndex = NameListChoices.IndexOf(NameListItems, lineage.NameList), Width = 300 };
            ToolTip.SetTip(NameList, "The list of names (Map > Name lists...) used by Generate for this lineage's members, unless their culture names one.");
            Name = new TextBox { Text = lineage.Name, PlaceholderText = "Name, for example Capet" };
            Label = new TextBox { Text = lineage.Label, PlaceholderText = "Dynasty, House, Clan...", Width = 200 };
            ColourText = lineage.Colour.ToHex();
            Founded = new DateBoxes(lineage.Founded);
            Rule = new ComboBox { ItemsSource = RuleNames, SelectedIndex = (int)lineage.Rule, Width = 300 };
            ToolTip.SetTip(Rule, "Which parent's lineage a newborn joins. When the two parents' lineages disagree, the higher-ranked parent's wins.");
            Tags = new TextBox { Text = TagList.ToText(lineage.Tags), PlaceholderText = "Tags, for example extinct, north" };
            Notes = new TextBox { Text = lineage.Notes, PlaceholderText = "Notes", AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap, MinHeight = 60 };
        }

        public TextBox Name { get; }

        public TextBox Label { get; }

        public string ColourText { get; set; }

        public DateBoxes Founded { get; }

        public ComboBox Rule { get; }

        public TextBox Tags { get; }

        public TextBox Notes { get; }

        public ComboBox NameList { get; }

        private List<NameListChoices.Item> NameListItems { get; }

        // The list chosen in the box ("" for none).
        public string ReadNameList()
        {
            return NameListChoices.ListOf(NameList.SelectedItem);
        }

        // The lineage as typed: the fields that differ from the lineage as
        // the boxes were filled ("shown"), over the lineage as it is in the
        // book now; null when the colour or the founding number is wrong.
        public Lineage? Read(Lineage shown, Lineage now)
        {
            if (!Founded.TryRead(out CharacterDate date) || !MapColour.TryParse(ColourText.Trim(), out MapColour colour))
            {
                return null;
            }

            string name = Name.Text ?? "";
            string label = Label.Text ?? "";
            LineageRule rule = (LineageRule)Math.Max(0, Rule.SelectedIndex);
            string notes = (Notes.Text ?? "").Trim();
            string nameList = ReadNameList();
            IReadOnlyList<string> tags = CharactersWindow.TypedTags(Tags, shown.Tags);
            Lineage changed = now with
            {
                Name = name != shown.Name ? name : now.Name,
                Label = label != shown.Label ? label : now.Label,
                Colour = colour != shown.Colour ? colour : now.Colour,
                Founded = date != shown.Founded ? date : now.Founded,
                Rule = rule != shown.Rule ? rule : now.Rule,
                Notes = notes != shown.Notes.Trim() ? notes : now.Notes,
                NameList = nameList != shown.NameList ? nameList : now.NameList,
            };

            // Set only when typed: setting them makes a new list, and two
            // lineages with two lists never count as equal.
            bool tagsTyped = !ReferenceEquals(tags, shown.Tags) && !TagList.Same(tags, now.Tags);
            return tagsTyped ? changed with { Tags = tags } : changed;
        }
    }

    // Ctrl+Z undoes and Ctrl+Y (or Ctrl+Shift+Z) redoes the last step of the
    // map, as in the main window; the list and the details follow.
    private void OnUndoKeys(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        if (!command || (e.Key != Key.Z && e.Key != Key.Y))
        {
            return;
        }

        e.Handled = true;
        typedFields = null;  // undo means "take back", not "save what was typed"
        bool redo = e.Key == Key.Y || shift;
        string? name = redo ? session.Editor.Redo() : session.Editor.Undo();
        string message = name == null ? (redo ? "Nothing to redo." : "Nothing to undo.") : (redo ? "Redone: " : "Undone: ") + name;
        status(message);
        statusText.Text = message;
        Dispatcher.UIThread.Post(() => Refresh(null));
    }
}
