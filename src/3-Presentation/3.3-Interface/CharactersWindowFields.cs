// CharactersWindowFields.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// boxes of the selected character's fixed fields (name, nickname, sex, birth, death,
// "born out of wedlock", notes) and the keys Ctrl+Z / Ctrl+Y.
//
// TYPED FIELDS ARE NEVER LOST (the review's finding): the boxes are saved
// by "Save changes", and also, as their own undo step, before any other
// button of the window runs its command, when another person is picked,
// and when the window closes (SaveTypedFields). Without this, a family
// button would rebuild the details and drop what was typed.
//
// ONLY WHAT THE USER CHANGED IS SAVED: the window does not block the main
// window, so the person can change meanwhile (an undo there, a function
// given in the States window). The boxes count as typed only when one
// differs from the person as the boxes were filled (fieldsChanged), and
// only those fields are written over the person as they are NOW
// (OnlyEdited); an undo made elsewhere is never put back.
//
// UNDO KEYS: the keys of the main window work only there, so this window
// answers Ctrl+Z and Ctrl+Y (Cmd on a Mac) itself, like the main window.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The fields part of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    private static readonly string[] SexNames = { "Unknown", "Male", "Female" };

    // Reads the boxes of the details shown: the command that would save
    // them, or null when nothing differs (or a number is wrong). Null when
    // no character is shown.
    private Func<ICharacterCommand?>? typedFields;

    // True when a box of the details shown differs from the person as the
    // boxes were filled, or holds a number that cannot be read (see the
    // file header). Null when no character is shown.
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

    // Name, nickname, sex, birth, death, mark and notes, saved together (one undo step).
    private Control MakeFieldsArea(Character person)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        TextBox name = new TextBox { Text = person.Name, PlaceholderText = "Name" };
        TextBox nickname = new TextBox { Text = person.Nickname, PlaceholderText = "For example The Bold", Width = 220 };
        ComboBox sex = new ComboBox { ItemsSource = SexNames, SelectedIndex = (int)person.Sex, MinWidth = 120 };
        DateBoxes birth = new DateBoxes(person.Birth);
        DateBoxes death = new DateBoxes(person.Death);
        CheckBox outOfWedlock = new CheckBox { Content = "Born out of wedlock", IsChecked = person.OutOfWedlock };
        TextBox tags = new TextBox { Text = TagList.ToText(person.Tags), PlaceholderText = "Tags, for example exiled, noble" };
        TextBox notes = new TextBox { Text = person.Notes, PlaceholderText = "Notes", AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap, MinHeight = 60 };

        // The person as the boxes say, built on the person as the boxes
        // were filled; null while a birth or death number cannot be read.
        Func<Character?> inBoxes = () =>
        {
            if (!birth.TryRead(out CharacterDate born) || !death.TryRead(out CharacterDate died))
            {
                return null;
            }

            Character boxes = person with
            {
                Name = name.Text ?? "",
                Nickname = nickname.Text ?? "",
                Sex = (Sex)Math.Max(0, sex.SelectedIndex),
                Birth = born,
                Death = died,
                OutOfWedlock = outOfWedlock.IsChecked == true,
                Notes = (notes.Text ?? "").Trim(),
            };

            // Set only when typed: setting them makes a new list, and two
            // characters with two lists never count as equal.
            IReadOnlyList<string> typedTags = TypedTags(tags, person.Tags);
            return ReferenceEquals(typedTags, person.Tags) ? boxes : boxes with { Tags = typedTags };
        };
        Character filled = person with { Notes = person.Notes.Trim() };  // as inBoxes reads it when nothing was typed
        fieldsChanged = () => inBoxes() != filled;

        // The character as typed: the fields the user changed, over the
        // character as it is in the book now (see the file header).
        Func<Character?> typed = () =>
        {
            Character? now = session.Editor.Characters.Find(person.Id);
            Character? boxes = inBoxes();
            return now == null || boxes == null ? null : OnlyEdited(person, boxes, now);
        };
        typedFields = () =>
        {
            if (!fieldsChanged())
            {
                return null;  // the boxes show the person as they were read: nothing typed
            }

            Character? changed = typed();
            Character? now = session.Editor.Characters.Find(person.Id);

            // Nothing typed differs: no command, so no "Nothing changed." message.
            return changed == null || changed == now ? null : new ChangeCharacterCommand(changed);
        };

        Button save = new Button { Content = "Save changes" };
        save.Click += (sender, e) =>
        {
            Character? changed = typed();
            if (changed == null)
            {
                problemText.Text = "A birth or death number must be a number such as 1032 or -250 (or left empty).";
                return;
            }

            typedFields = null;  // saved right here, not a second time by Run
            Run(new ChangeCharacterCommand(changed));
        };

        // Generate (format 1.17): a first name for the person as typed (sex,
        // birth), put in the name box; as saved when a typed number is wrong.
        area.Children.Add(NameGeneration.BoxWithButton(
            session.Names,
            name,
            avoid => NameGeneration.ForCharacter(session, typed() ?? session.Editor.Characters.Find(person.Id) ?? person, avoid),
            message => statusText.Text = message));
        area.Children.Add(Labelled("Nickname", nickname));
        area.Children.Add(Labelled("Sex", sex));
        area.Children.Add(Labelled("Born", birth.Row));
        area.Children.Add(Labelled("Died", death.Row));
        area.Children.Add(outOfWedlock);
        area.Children.Add(tags);
        area.Children.Add(notes);
        area.Children.Add(save);
        return area;
    }

    /// <summary>The tags typed in a box; the very same list when nothing was typed, so that nothing counts as changed.</summary>
    /// <param name="box">The box.</param>
    /// <param name="filled">The tags the box was filled with.</param>
    /// <returns>The tags.</returns>
    internal static IReadOnlyList<string> TypedTags(TextBox box, IReadOnlyList<string> filled)
    {
        IReadOnlyList<string> typed = TagList.FromText(box.Text ?? "");
        return box.Text == TagList.ToText(filled) || TagList.Same(typed, filled) ? filled : typed;
    }

    // The person as they are now, with only the fields that the boxes
    // changed from the person as the boxes were filled ("shown").
    private static Character OnlyEdited(Character shown, Character boxes, Character now)
    {
        Character changed = now with
        {
            Name = boxes.Name != shown.Name ? boxes.Name : now.Name,
            Nickname = boxes.Nickname != shown.Nickname ? boxes.Nickname : now.Nickname,
            Sex = boxes.Sex != shown.Sex ? boxes.Sex : now.Sex,
            Birth = boxes.Birth != shown.Birth ? boxes.Birth : now.Birth,
            Death = boxes.Death != shown.Death ? boxes.Death : now.Death,
            OutOfWedlock = boxes.OutOfWedlock != shown.OutOfWedlock ? boxes.OutOfWedlock : now.OutOfWedlock,
            Notes = boxes.Notes != shown.Notes.Trim() ? boxes.Notes : now.Notes,
        };
        bool tagsTyped = !ReferenceEquals(boxes.Tags, shown.Tags) && !TagList.Same(boxes.Tags, now.Tags);
        return tagsTyped ? changed with { Tags = boxes.Tags } : changed;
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
