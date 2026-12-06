// LineagesWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Lineages" window (format 1.14), opened by Map > Lineages...
// A lineage is a dynasty or a house: one kind of object, which the user
// labels as they like (spec 1.4). On the left, every lineage, with search,
// and a box to add a new one. On the right, the selected lineage:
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
// WHY BUILT IN CODE (no .axaml file): a list and a few boxes, like CharactersWindow.cs.

using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Lineages window (see the file header).</summary>
public sealed partial class LineagesWindow : Window
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly CharacterBrowser browser;
    private readonly StackPanel details = new StackPanel { Spacing = 8, Width = 400 };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };

    private string? lastProblem;  // the refusal to show under the details, once

    private LineagesWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        Title = "Lineages (dynasties and houses)";
        Width = 960;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = new CharacterBrowser(() => LineageListing.RowsOf(session.Editor.Characters), "lineage");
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

    /// <summary>Opens the window and waits until it is closed.</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="startId">The lineage selected at first, or null.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed; its result is the lineage selected last, or null.</returns>
    public static async Task<string?> ShowAsync(Window owner, EditingSession session, string? startId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(status);
        LineagesWindow window = new LineagesWindow(session, status);
        window.browser.Reload(startId);
        window.ShowDetails();
        await window.ShowDialog(owner);
        return window.SelectedId;
    }

    /// <summary>A colour for a new lineage: the palette of new choices, taken in turn.</summary>
    /// <param name="book">The lineages there are now.</param>
    /// <returns>The colour.</returns>
    public static MapColour NewColour(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        // The palette's entries are fixed, valid "#rrggbb" texts (AttributeDraft.cs), so the parse cannot fail.
        MapColour.TryParse(AttributeDraft.PaletteColour(book.Lineages.Count), out MapColour colour);
        return colour;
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
        TextBox box = new TextBox { PlaceholderText = "New lineage: type a name, Enter", Margin = new Thickness(0, 6, 0, 0) };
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
        string? keep = selectAfter ?? browser.SelectedRow?.Id;
        Dispatcher.UIThread.Post(() => Refresh(keep));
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

    // The right side for the selected lineage (see the file header).
    private void ShowDetails(string? problem = null)
    {
        details.Children.Clear();
        typedFields = null;  // the boxes are made again (MakeFieldsArea)
        Lineage? lineage = session.Editor.Characters.FindLineage(browser.SelectedRow?.Id);
        if (lineage == null)
        {
            details.Children.Add(new TextBlock { Text = "Pick a lineage in the list, or type a new lineage's name under it.", TextWrapping = TextWrapping.Wrap });
            return;
        }

        details.Children.Add(new TextBlock { Text = lineage.FullName, FontWeight = FontWeight.SemiBold, FontSize = 16 });
        details.Children.Add(MakeFieldsArea(lineage));   // LineagesWindowFields.cs
        details.Children.Add(MakeFamilyArea(lineage));   // LineagesWindowFamily.cs
        details.Children.Add(MakeLastButtons(lineage));
        problemText.Text = problem ?? "";
        details.Children.Add(problemText);
    }

    // "Found a new lineage...", "House view..." and "Remove lineage".
    private Control MakeLastButtons(Lineage lineage)
    {
        WrapPanel buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        Button found = new Button { Content = "Found a new lineage...", Margin = new Thickness(0, 0, 8, 4) };
        ToolTip.SetTip(found, "A new lineage coming from this one (a branch) or from this one and another (a house of two lineages), with the people who move into it.");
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
        Button houses = new Button { Content = "House view...", Margin = new Thickness(0, 0, 8, 4) };
        houses.Click += async (sender, e) =>
        {
            SaveTypedFields();
            string? last = await FamilyTreeWindow.ShowHousesAsync(this, session, lineage.Id);
            Select(last ?? lineage.Id);
        };
        Button remove = new Button { Content = "Remove lineage", Margin = new Thickness(0, 0, 8, 4) };
        ToolTip.SetTip(remove, "Its members then belong to no lineage, and younger lineages forget it. Ctrl+Z brings all back.");
        remove.Click += (sender, e) =>
        {
            typedFields = null;  // the lineage goes: what was typed for it goes too
            Run(new RemoveLineageCommand(lineage.Id));
        };
        buttons.Children.Add(found);
        buttons.Children.Add(houses);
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
