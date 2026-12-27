// CharactersWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Characters" window (format 1.13), opened by Map > Characters...
// On the left, every character, in the list common to all objects
// (ObjectBrowser, subset 3.5): search, folders, groups, a filter by dynasty,
// tag, date, age and attributes (ObjectFilterPanel.cs); under it, a box to add a new one. Several people can be selected at once: the right side then says
// who, and removes them all (CharactersWindowSelection.cs). On the right, the selected character:
//   - name, sex, birth and death (a number on the history's scale, plus
//     an optional text such as "c. 1032"), "born out of wedlock", notes,
//     saved together by "Save changes" (one undo step), and also when
//     another button is used or another person picked, so typing is never
//     lost (CharactersWindowFields.cs);
//   - the dynasty, at the top (CharactersWindowLineage.cs);
//   - the portrait, a PNG or JPEG picture (CharactersWindowPortrait.cs);
//   - the family (CharactersWindowFamily.cs): father, mother, adoptive
//     parents, spouses with their marriage and divorce dates, children,
//     "Add child";
//   - the attributes (CharactersWindowAttributes.cs, format 1.16): dated
//     values such as "Religion: Catholic from 1080";
//   - "Family tree...", "Generate descendants..." (the lineage generator,
//     GenerateFamiliesWindow.cs), "Select family" and "Remove character"
//     (CharactersWindowSelection.cs).
// "Generate families..." under the list makes several families at once
// (CharactersWindowGenerate.cs).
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
// window too.
//
// WHY IT DOES NOT BLOCK THE MAIN WINDOW (ToolWindows.cs): the map and the
// other windows stay usable while it is open; it follows every change made
// elsewhere (RefreshAfterChange). Asking for it again brings it to the
// front on the character asked for.
//
// WHY BUILT IN CODE (no .axaml file): a list and a few boxes, like StatesWindow.cs.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Characters window (see the file header).</summary>
public sealed partial class CharactersWindow : Window, IHoldsTypedText
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly ObjectBrowser browser;
    private readonly SectionChoice shownSection = new SectionChoice();
    private readonly StackPanel details = new StackPanel { Spacing = 8, Width = 380 };
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap };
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
        ObjectFilterPanel filter = new ObjectFilterPanel(session, new CharacterFilterSubject(session));
        browser = CharacterList.Make(session, filter, Tell, () => SaveTypedFields(), () => Dispatcher.UIThread.Post(() => Refresh(null)));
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

    /// <summary>The selected character (the highest in the list when several are), or null.</summary>
    public string? SelectedId
    {
        get { return browser.SelectedRow?.Id; }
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
        StackPanel underTheList = new StackPanel();
        underTheList.Children.Add(newCharacter);
        underTheList.Children.Add(MakeFamiliesButton());  // CharactersWindowGenerate.cs
        DockPanel.SetDock(underTheList, Dock.Bottom);
        left.Children.Add(underTheList);
        left.Children.Add(browser);

        DockPanel bottom = new DockPanel();
        DockPanel.SetDock(close, Dock.Right);
        bottom.Children.Add(close);
        bottom.Children.Add(statusText);
        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        content.Children.Add(bottom);
        details.Margin = new Thickness(0, 0, 14, 0);  // room for the scroll bar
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
        Dispatcher.UIThread.Post(() => Refresh(selectAfter));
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
        Tell(result.WasDone ? command.Name + ": done (Ctrl+Z to undo)." : command.Name + ": " + result.RefusalReason);
        lastProblem = result.WasDone ? null : result.RefusalReason;
        return result;
    }

    // Shows a message here and in the main window.
    private void Tell(string message)
    {
        status(message);
        statusText.Text = message;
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
        fieldsChanged = null;
        problemText.Text = problem ?? "";
        IReadOnlyList<string> selected = browser.SelectedIds;
        if (selected.Count > 1)
        {
            ShowSelectionDetails(selected);  // CharactersWindowSelection.cs
            details.Children.Add(problemText);
            return;
        }

        alsoRemoveLineages = false;
        Character? person = session.Editor.Characters.Find(browser.SelectedRow?.Id);
        if (person == null)
        {
            details.Children.Add(InfoButton.Line("Pick a character in the list.", "Or type a new character's name under the list. Ctrl+click or Shift+click picks several."));
            return;
        }

        details.Children.Add(new TextBlock { Text = session.Editor.Characters.WholeNameOf(person), Classes = { "name" } });
        string? when = WhenShown(person);
        if (when != null)
        {
            details.Children.Add(new TextBlock { Text = when, Opacity = 0.75 });
        }

        SectionTabs sections = new SectionTabs(shownSection);
        sections.Add("Person", MakeLineageLine(person), MakePortraitArea(person), MakeFieldsArea(person));  // CharactersWindowLineage.cs, ...Portrait.cs, ...Fields.cs
        sections.Add("Family", MakeFamilyArea(person));  // CharactersWindowFamily.cs
        sections.Add("Offices", MakeFunctionsLines(person));  // CharactersWindowFunctions.cs
        sections.Add("Attributes", MakeAttributesArea(person));  // CharactersWindowAttributes.cs
        details.Children.Add(sections);
        details.Children.Add(MakeLastButtons(person));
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

    // A label in front of a control, on one line.
    private static Control Labelled(string label, Control control)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 70, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
        return line;
    }
}
