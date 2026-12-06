// CharactersWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Characters" window (format 1.13), opened by Map > Characters...
// On the left, every character, with search (CharacterBrowser.cs), and a
// box to add a new one. On the right, the selected character:
//   - name, sex, birth and death (a number on the history's scale, plus
//     an optional text such as "c. 1032"), "born out of wedlock", notes,
//     saved together by "Save changes" (one undo step);
//   - the family (CharactersWindowFamily.cs): father, mother, adoptive
//     parents, spouses with their marriage and divorce dates, children,
//     "Add child";
//   - "Family tree..." and "Remove character".
// At the top of the details, how the character is at the date shown
// ("alive, 34 in Year 1066").
//
// WHY A WINDOW (inferred, not chosen by the project owner): the spec puts
// lists in the side panel, but the side panel shows the SELECTED
// PROVINCES, and characters are not tied to provinces until functions
// come (a later part). The States window (format 1.12) set the example.
//
// WHY EVERY BUTTON RUNS ITS COMMAND AT ONCE: each action is one undo
// step of its own, as in the States window.
//
// WHY BUILT IN CODE (no .axaml file): a list and a few boxes, like StatesWindow.cs.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Characters window (see the file header).</summary>
public sealed partial class CharactersWindow : Window
{
    private static readonly string[] SexNames = { "Unknown", "Male", "Female" };

    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly CharacterBrowser browser;
    private readonly StackPanel details = new StackPanel { Spacing = 8, Width = 380 };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };

    private CharactersWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        Title = "Characters";
        Width = 960;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = new CharacterBrowser(() => CharacterListing.RowsOf(session.Editor.Characters, ShownNumber(session.Editor)));
        browser.SelectionChanged += (sender, e) => ShowDetails();
        Content = MakeLayout(MakeNewCharacterBox());
        Opened += (sender, e) => browser.FocusSearch();
    }

    /// <summary>The character whose details are shown, or null.</summary>
    public string? SelectedId
    {
        get { return browser.SelectedRow?.Id; }
    }

    /// <summary>Opens the window and waits until it is closed.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="startId">The character selected at first, or null.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed; its result is the character selected last, or null.</returns>
    public static async Task<string?> ShowAsync(Window owner, EditingSession session, string? startId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(status);
        CharactersWindow window = new CharactersWindow(session, status);
        window.browser.Reload(startId);
        window.ShowDetails();
        await window.ShowDialog(owner);
        return window.SelectedId;
    }

    /// <summary>
    /// The number of the date shown in the main window (its order number), or
    /// null when the starting values are shown: characters' ages are then not shown.
    /// </summary>
    /// <param name="editor">The open map.</param>
    /// <returns>The number, or null.</returns>
    public static double? ShownNumber(MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        HistoryDate? date = editor.Timed.Timeline.Find(editor.ShownDateId);
        return date?.Order;
    }

    // "New character: type a name, Enter" under the list.
    private TextBox MakeNewCharacterBox()
    {
        TextBox box = new TextBox { PlaceholderText = "New character: type a name, Enter", Margin = new Thickness(0, 6, 0, 0) };
        box.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && (box.Text ?? "").Trim().Length > 0)
            {
                e.Handled = true;
                AddCharacter(new Character(StableIds.NewCharacterId(), box.Text!.Trim()), "Add character");
                box.Text = "";
            }
        };
        return box;
    }

    // The list on the left, the details on the right, Close at the bottom.
    private Control MakeLayout(TextBox newCharacter)
    {
        Button close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        close.Click += (sender, e) => Close();
        DockPanel left = new DockPanel();
        DockPanel.SetDock(newCharacter, Dock.Bottom);
        left.Children.Add(newCharacter);
        left.Children.Add(browser);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(close, Dock.Bottom);
        content.Children.Add(close);
        ScrollViewer right = new ScrollViewer { Content = details, Margin = new Thickness(12, 0, 0, 0) };
        DockPanel.SetDock(right, Dock.Right);
        content.Children.Add(right);
        content.Children.Add(left);
        return content;
    }

    /// <summary>Selects a character in the list (and shows their details), for example after a click on a parent's name.</summary>
    /// <param name="characterId">The character's ID.</param>
    public void Select(string characterId)
    {
        browser.Reload(characterId);
        ShowDetails();
    }

    // Runs a command; the list and the details follow, keeping the selected
    // character (or showing "selectAfter" when given).
    private void Run(ICharacterCommand command, string? selectAfter = null)
    {
        CommandResult result = session.Editor.Execute(command);
        status(result.WasDone ? command.Name + ": done (Ctrl+Z to undo)." : command.Name + ": " + result.RefusalReason);

        // After the click: the clicked control must not be removed while it handles it.
        string? keep = selectAfter ?? browser.SelectedRow?.Id;
        Dispatcher.UIThread.Post(() =>
        {
            browser.Reload(keep);
            ShowDetails(result.WasDone ? null : result.RefusalReason);
        });
    }

    private void AddCharacter(Character character, string stepName)
    {
        Run(new AddCharacterCommand(character, stepName), character.Id);
    }

    // The right side for the selected character (see the file header).
    private void ShowDetails(string? problem = null)
    {
        details.Children.Clear();
        Character? person = session.Editor.Characters.Find(browser.SelectedRow?.Id);
        if (person == null)
        {
            details.Children.Add(new TextBlock { Text = "Pick a character in the list, or type a new character's name under it.", TextWrapping = TextWrapping.Wrap });
            return;
        }

        details.Children.Add(new TextBlock { Text = person.ShownName, FontWeight = FontWeight.SemiBold, FontSize = 16 });
        string? when = WhenShown(person);
        if (when != null)
        {
            details.Children.Add(new TextBlock { Text = when, Opacity = 0.75 });
        }

        details.Children.Add(MakeFieldsArea(person));
        details.Children.Add(MakeFamilyArea(person));  // CharactersWindowFamily.cs
        details.Children.Add(MakeLastButtons(person));
        problemText.Text = problem ?? "";
        details.Children.Add(problemText);
    }

    // "Alive, 34 in Year 1066", or null when no date is shown.
    private string? WhenShown(Character person)
    {
        HistoryDate? date = session.Editor.Timed.Timeline.Find(session.Editor.ShownDateId);
        if (date == null)
        {
            return null;
        }

        string words = LifeSpan.InWords(person, date.Order);
        return char.ToUpperInvariant(words[0]) + words.Substring(1) + " in " + date.Label + " (the date shown).";
    }

    // Name, sex, birth, death, mark and notes, saved together (one undo step).
    private Control MakeFieldsArea(Character person)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        TextBox name = new TextBox { Text = person.Name, PlaceholderText = "Name" };
        ComboBox sex = new ComboBox { ItemsSource = SexNames, SelectedIndex = (int)person.Sex, MinWidth = 120 };
        DateBoxes birth = new DateBoxes(person.Birth);
        DateBoxes death = new DateBoxes(person.Death);
        CheckBox outOfWedlock = new CheckBox { Content = "Born out of wedlock", IsChecked = person.OutOfWedlock };
        TextBox notes = new TextBox { Text = person.Notes, PlaceholderText = "Notes", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 60 };
        Button save = new Button { Content = "Save changes" };
        save.Click += (sender, e) =>
        {
            if (!birth.TryRead(out CharacterDate born) || !death.TryRead(out CharacterDate died))
            {
                problemText.Text = "A birth or death number must be a number such as 1032 or -250 (or left empty).";
                return;
            }

            Run(new ChangeCharacterCommand(person with
            {
                Name = name.Text ?? "",
                Sex = (Sex)Math.Max(0, sex.SelectedIndex),
                Birth = born,
                Death = died,
                OutOfWedlock = outOfWedlock.IsChecked == true,
                Notes = (notes.Text ?? "").Trim(),
            }));
        };

        area.Children.Add(name);
        area.Children.Add(Labelled("Sex", sex));
        area.Children.Add(Labelled("Born", birth.Row));
        area.Children.Add(Labelled("Died", death.Row));
        area.Children.Add(outOfWedlock);
        area.Children.Add(notes);
        area.Children.Add(save);
        return area;
    }

    // "Family tree..." and "Remove character".
    private Control MakeLastButtons(Character person)
    {
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        Button tree = new Button { Content = "Family tree..." };
        tree.Click += async (sender, e) =>
        {
            string? last = await FamilyTreeWindow.ShowAsync(this, session, person.Id);
            Select(last ?? person.Id);
        };
        Button remove = new Button { Content = "Remove character" };
        ToolTip.SetTip(remove, "Their children lose them as a parent and their marriages go. Ctrl+Z brings all back.");
        remove.Click += (sender, e) => Run(new RemoveCharacterCommand(person.Id));
        buttons.Children.Add(tree);
        buttons.Children.Add(remove);
        return buttons;
    }

    // A label in front of a control, on one line.
    private static Control Labelled(string label, Control control)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 70, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
        return line;
    }
}
