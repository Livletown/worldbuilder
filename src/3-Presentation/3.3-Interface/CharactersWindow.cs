// CharactersWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Characters" window (format 1.13), opened by Map > Characters...
// On the left, every character, with search (CharacterBrowser.cs), and a
// box to add a new one. On the right, the selected character:
//   - name, sex, birth and death (a number on the history's scale, plus
//     an optional text such as "c. 1032"), "born out of wedlock", notes,
//     saved together by "Save changes" (one undo step), and also when
//     another button is used or another person picked, so typing is never
//     lost (CharactersWindowFields.cs);
//   - the family (CharactersWindowFamily.cs): father, mother, adoptive
//     parents, spouses with their marriage and divorce dates, children,
//     "Add child";
//   - the attributes (CharactersWindowAttributes.cs, format 1.16): dated
//     values such as "Religion: Catholic from 1080";
//   - "Family tree...", "Generate family..." (the lineage generator,
//     LineageGeneratorWindow.cs) and "Remove character".
// At the top of the details, how the character is at the date shown
// ("alive, 34 in Year 1066").
//
// WHY A WINDOW (inferred, not chosen by the project owner): the spec puts
// lists in the side panel, but the side panel shows the SELECTED
// PROVINCES, and characters are not tied to provinces until functions
// come (a later part). The States window (format 1.12) set the example.
//
// WHY EVERY BUTTON RUNS ITS COMMAND AT ONCE: each action is one undo
// step of its own, as in the States window. Ctrl+Z and Ctrl+Y work in the
// window too (it blocks the main window while open).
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
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly CharacterBrowser browser;
    private readonly StackPanel details = new StackPanel { Spacing = 8, Width = 380 };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };

    private string? lastProblem;  // the refusal to show under the details, once

    private CharactersWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        Title = "Characters";
        Width = 960;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = new CharacterBrowser(() => CharacterListing.RowsOf(session.Editor.Characters, ShownNumber(session.Editor)));
        browser.SelectionChanged += (sender, e) =>
        {
            // Typed but unsaved fields of the person left are kept (CharactersWindowFields.cs).
            if (SaveTypedFields())
            {
                Dispatcher.UIThread.Post(() => browser.Reload());
            }

            ShowDetails();
        };
        Content = MakeLayout(MakeNewCharacterBox());
        Opened += (sender, e) => browser.FocusSearch();
        Closing += (sender, e) => SaveTypedFields();
        KeyDown += OnUndoKeys;  // CharactersWindowFields.cs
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

        DockPanel bottom = new DockPanel();
        DockPanel.SetDock(close, Dock.Right);
        bottom.Children.Add(close);
        bottom.Children.Add(statusText);
        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        content.Children.Add(bottom);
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
    // character (or showing "selectAfter" when given). Fields typed but not
    // saved yet are saved first, as their own step, so they are not lost.
    private void Run(ICharacterCommand command, string? selectAfter = null)
    {
        SaveTypedFields();
        Execute(command);

        // After the click: the clicked control must not be removed while it handles it.
        string? keep = selectAfter ?? browser.SelectedRow?.Id;
        Dispatcher.UIThread.Post(() => Refresh(keep));
    }

    // Like Run, for a change of one character worked out from the character
    // as it is in the book NOW (after the typed fields were saved).
    private void RunOnCurrent(string characterId, Func<Character, ICharacterCommand> makeCommand)
    {
        SaveTypedFields();
        Character? now = session.Editor.Characters.Find(characterId);
        if (now != null)
        {
            Run(makeCommand(now));
        }
    }

    // Runs a command and tells the result here and in the main window.
    private CommandResult Execute(ICharacterCommand command)
    {
        CommandResult result = session.Editor.Execute(command);
        string message = result.WasDone ? command.Name + ": done (Ctrl+Z to undo)." : command.Name + ": " + result.RefusalReason;
        status(message);
        statusText.Text = message;
        lastProblem = result.WasDone ? null : result.RefusalReason;
        return result;
    }

    // Reads the list again and rebuilds the details.
    private void Refresh(string? selectId)
    {
        browser.Reload(selectId);
        ShowDetails(lastProblem);
        lastProblem = null;
    }

    private void AddCharacter(Character character, string stepName)
    {
        Run(new AddCharacterCommand(character, stepName), character.Id);
    }

    // The right side for the selected character (see the file header).
    private void ShowDetails(string? problem = null)
    {
        details.Children.Clear();
        typedFields = null;  // the boxes are made again (MakeFieldsArea)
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
        details.Children.Add(MakeAttributesArea(person));  // CharactersWindowAttributes.cs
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

    // "Family tree...", "Generate family..." and "Remove character".
    private Control MakeLastButtons(Character person)
    {
        WrapPanel buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };  // wraps when the three buttons do not fit
        Button tree = new Button { Content = "Family tree..." };
        tree.Click += async (sender, e) =>
        {
            SaveTypedFields();
            string? last = await FamilyTreeWindow.ShowAsync(this, session, person.Id);
            Select(last ?? person.Id);
        };
        Button remove = new Button { Content = "Remove character" };
        ToolTip.SetTip(remove, "Their children lose them as a parent and their marriages go. Ctrl+Z brings all back.");
        remove.Click += (sender, e) =>
        {
            typedFields = null;  // the person goes: what was typed for them goes too
            Run(new RemoveCharacterCommand(person.Id));
        };
        Button generate = new Button { Content = "Generate family..." };
        ToolTip.SetTip(generate, "Make descendants of this person (and their spouse) over several generations, with a preview before anything is added.");
        generate.Click += async (sender, e) =>
        {
            SaveTypedFields();
            bool added = await LineageGeneratorWindow.ShowAsync(this, session, person.Id, status);
            if (added)
            {
                Refresh(person.Id);
            }
        };
        foreach (Button button in new[] { tree, generate, remove })
        {
            button.Margin = new Thickness(0, 0, 8, 6);
            buttons.Children.Add(button);
        }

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
