// LineagesWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Lineages" window (format 1.14), opened by Map > Lineages...
// A lineage is a dynasty or a house: one kind of object, which the user
// labels as they like (spec 1.4). On the left, every lineage, in the list
// common to all objects (ObjectBrowser, subset 3.5), and a box to add a new one. On the right, the selected lineage:
//   - name, label ("Dynasty", "House"...), colour, founded (a number on
//     the history's scale plus an optional text), the rule for newborns,
//     notes, saved together by "Save changes" (LineagesWindowFields.cs);
//   - its family (LineagesWindowFamily.cs): the one or two older lineages
//     it comes from, the younger lineages that come from it, its members;
//   - "Found a new lineage...", "House view..." and "Remove lineage".
//
// WHY A WINDOW LIKE THE CHARACTERS WINDOW: same layout, same habits
// (every button is one undo step, typed fields are never lost, Ctrl+Z
// works inside), so learning one teaches the other.
//
// WHY IT DOES NOT BLOCK THE MAIN WINDOW (ToolWindows.cs): the map and the
// other windows stay usable while it is open; it follows every change made
// elsewhere (RefreshAfterChange). Asking for it again brings it to the
// front on the lineage asked for.
//
// WHY BUILT IN CODE (no .axaml file): a list and a few boxes, like CharactersWindow.cs.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Lineages window (see the file header).</summary>
public sealed partial class LineagesWindow : Window, IHoldsTypedText
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly ObjectBrowser browser;
    private readonly SectionChoice shownSection = new SectionChoice();
    private readonly StackPanel details = new StackPanel { Spacing = 8, Width = 400 };
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };

    private string? lastProblem;  // the refusal to show under the details, once

    private LineagesWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        Title = "Dynasties";
        Width = 960;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = LineageList.Make(session, Tell, () => SaveTypedFields(), () => Dispatcher.UIThread.Post(() => Refresh(null)));
        browser.SelectionChanged += (sender, e) =>
        {
            // Typed but unsaved fields of the lineage left are kept (LineagesWindowFields.cs).
            if (SaveTypedFields())
            {
                Dispatcher.UIThread.Post(() => browser.Reload());
            }

            ShowDetails();
        };
        Content = MakeLayout(MakeNewLineageBox());
        Opened += (sender, e) => browser.FocusSearch();
        Closing += (sender, e) => SaveTypedFields();
        KeyDown += OnUndoKeys;  // LineagesWindowFields.cs
    }

    /// <summary>The lineage whose details are shown, or null.</summary>
    public string? SelectedId
    {
        get { return browser.SelectedRow?.Id; }
    }

    /// <summary>A colour for a new lineage: the palette of new choices, taken in turn.</summary>
    /// <param name="book">The lineages there are now.</param>
    /// <returns>The colour.</returns>
    public static MapColour NewColour(CharacterBook book)
    {
        return NewColours(book, 1)[0];
    }

    /// <summary>Colours for several new lineages: the palette goes on where the lineages of the map stop.</summary>
    /// <param name="book">The lineages there are now.</param>
    /// <param name="count">How many colours.</param>
    /// <returns>The colours, in order.</returns>
    public static List<MapColour> NewColours(CharacterBook book, int count)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<MapColour> colours = new List<MapColour>();
        for (int number = 0; number < count; number++)
        {
            // The palette's entries are fixed, valid "#rrggbb" texts (AttributeDraft.cs), so the parse cannot fail.
            MapColour.TryParse(AttributeDraft.PaletteColour(book.Lineages.Count + number), out MapColour colour);
            colours.Add(colour);
        }

        return colours;
    }

    /// <summary>Selects a lineage in the list (and shows its details).</summary>
    /// <param name="lineageId">The lineage's ID.</param>
    public void Select(string lineageId)
    {
        browser.Reload(lineageId);
        ShowDetails();
    }

    // "New lineage: type a name, Enter" under the list (a founding lineage, labelled "Dynasty").
    private TextBox MakeNewLineageBox()
    {
        TextBox box = new TextBox { PlaceholderText = "New dynasty: type a name, Enter", Margin = new Thickness(0, 6, 0, 0) };
        box.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && (box.Text ?? "").Trim().Length > 0)
            {
                e.Handled = true;
                Lineage lineage = new Lineage(StableIds.NewLineageId(), box.Text!.Trim(), NewColour(session.Editor.Characters)) { Label = "Dynasty" };
                Run(new AddLineageCommand(lineage), lineage.Id);
                box.Text = "";
            }
        };
        return box;
    }

    // The list on the left, the details on the right, Close at the bottom.
    private Control MakeLayout(TextBox newLineage)
    {
        Button close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        close.Click += (sender, e) => Close();
        DockPanel left = new DockPanel();
        DockPanel.SetDock(newLineage, Dock.Bottom);
        left.Children.Add(newLineage);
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

    // Runs a command; the list and the details follow, keeping the selected
    // lineage (or showing "selectAfter" when given). Fields typed but not
    // saved yet are saved first, as their own step, so they are not lost.
    private void Run(ICharacterCommand command, string? selectAfter = null)
    {
        SaveTypedFields();
        Execute(command);

        // After the click: the clicked control must not be removed while it handles it.
        Dispatcher.UIThread.Post(() => Refresh(selectAfter));
    }

    // Like Run, for a change of one lineage worked out from the lineage as
    // it is in the book NOW (after the typed fields were saved).
    private void RunOnCurrent(string lineageId, Func<Lineage, ICharacterCommand> makeCommand)
    {
        SaveTypedFields();
        Lineage? now = session.Editor.Characters.FindLineage(lineageId);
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

    // The right side for the selected lineage (see the file header).
    private void ShowDetails(string? problem = null)
    {
        details.Children.Clear();
        typedFields = null;  // the boxes are made again (MakeFieldsArea)
        fieldsChanged = null;
        IReadOnlyList<string> selected = browser.SelectedIds;
        if (selected.Count > 1)
        {
            ShowSelectionDetails(selected);  // LineagesWindowSelection.cs
            return;
        }

        Lineage? lineage = session.Editor.Characters.FindLineage(browser.SelectedRow?.Id);
        if (lineage == null)
        {
            details.Children.Add(InfoButton.Line("Pick a dynasty in the list.", "Or type a new dynasty's name under the list. Ctrl+click or Shift+click picks several."));
            return;
        }

        details.Children.Add(new TextBlock { Text = lineage.FullName, Classes = { "name" } });
        SectionTabs sections = new SectionTabs(shownSection);
        sections.Add("Dynasty", MakeFieldsArea(lineage));   // LineagesWindowFields.cs
        sections.Add("Family and members", MakeFamilyArea(lineage));   // LineagesWindowFamily.cs
        details.Children.Add(sections);
        details.Children.Add(MakeLastButtons(lineage));
        problemText.Text = problem ?? "";
        details.Children.Add(problemText);
    }

    // "Found a new lineage...", "House view..." and "Remove lineage".
    private Control MakeLastButtons(Lineage lineage)
    {
        WrapPanel buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        Button found = new Button { Content = "Found a new dynasty...", Margin = new Thickness(0, 0, 8, 4) };
        ToolTip.SetTip(found, "A new dynasty coming from this one (a branch) or from this one and another, with the people who move into it.");
        found.Click += async (sender, e) =>
        {
            SaveTypedFields();
            FoundLineageCommand? command = await FoundLineageWindow.AskAsync(this, session, lineage.Id);
            bool done = command != null && Execute(command).WasDone;

            // Always rebuilt, even after Cancel: the boxes must read the book
            // again, or what is typed next would not be saved (review finding).
            string? show = done ? command!.NewLineageId : lineage.Id;
            Dispatcher.UIThread.Post(() => Refresh(show));
        };
        Button houses = new Button { Content = "Dynasty tree...", Margin = new Thickness(0, 0, 8, 4) };
        houses.Click += (sender, e) =>
        {
            // Not awaited: the house view stays open beside this window,
            // which follows any change by itself (ToolWindows.FollowChanges).
            SaveTypedFields();
            _ = FamilyTreeWindow.ShowHousesAsync(this, session, lineage.Id);
        };
        Button generate = new Button { Content = "Generate houses...", Margin = new Thickness(0, 0, 8, 4) };
        ToolTip.SetTip(generate, "New dynasties that come from this one or marry into it, with their people.");
        generate.Click += (sender, e) =>
        {
            SaveTypedFields();
            _ = GeneratePeopleWindow.ShowHousesAsync(this, session, lineage.Id, Tell);
        };
        Button remove = new Button { Content = "Remove dynasty", Margin = new Thickness(0, 0, 8, 4) };
        ToolTip.SetTip(remove, "Its members then belong to no dynasty, and branches forget it. Ctrl+Z brings all back.");
        remove.Click += (sender, e) =>
        {
            typedFields = null;  // the lineage goes: what was typed for it goes too
            Run(new RemoveLineageCommand(lineage.Id));
        };
        buttons.Children.Add(found);
        buttons.Children.Add(houses);
        buttons.Children.Add(generate);
        buttons.Children.Add(remove);
        return buttons;
    }

    // A label in front of a control, on one line.
    private static Control Labelled(string label, Control control)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 80, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
        return line;
    }
}
