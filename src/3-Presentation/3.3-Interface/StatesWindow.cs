// StatesWindow.cs (subset 3.3 Interface)
//
// WHAT: the "States" window (format 1.12), opened by "States..." in the side
// panel. On the left, every state of one States attribute, with search
// and sort (the same list as for groups, GroupBrowser.cs; "in France
// (vassal)" says where each lies at the date shown). On the right, the
// selected state:
//   - its name, colour, star, tags and "Hidden", with "Save changes";
//   - its flags from a date on (format 1.20, StatesWindowFlags.cs);
//   - "Put the selected provinces in it" (the provinces selected when the
//     window was opened);
//   - its links through history, and a row to link it under another state
//     from a date (StatesWindowLinks.cs);
//   - "Absorb" another state, or "Release" this one (StatesWindowAbsorb.cs);
//   - its functions ("King of Runios") and who holds them when (format
//     1.15, StatesWindowFunctions.cs);
//   - its attributes (laws, political system...) and their dated values
//     (format 1.18, StatesWindowAttributes.cs);
//   - its relations with other states and its leagues, and the kinds of
//     relation (format 1.19, StatesWindowRelations.cs, StatesWindowLeagues.cs);
//   - "Remove state".
// Under the list, a box to add a state without provinces.
//
// WHY EVERY BUTTON RUNS ITS COMMAND AT ONCE (unlike the attribute window,
// which waits for OK): each action is one undo step of its own, and the
// map behind the window shows the result straight away, which matters
// when linking states (the map modes by level change).
//
// WHY BUILT IN CODE (no .axaml file): a list and a few boxes, like
// GroupListWindow.cs.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The States window (see the file header).</summary>
public sealed partial class StatesWindow : Window
{
    private readonly EditingSession session;
    private readonly string attributeId;
    private readonly List<string> selectedOwners;
    private readonly Action<string> status;
    private readonly GroupBrowser browser;
    private Dictionary<string, int>? counts;  // see CountOf
    private readonly StackPanel details = new StackPanel { Spacing = 8, Width = 360 };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };

    private StatesWindow(EditingSession session, string attributeId, List<string> selectedOwners, Action<string> status)
    {
        this.session = session;
        this.attributeId = attributeId;
        this.selectedOwners = selectedOwners;
        this.status = status;
        Title = "States: " + (Current()?.Name ?? "");
        Width = 940;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        browser = new GroupBrowser(Rows, CountOf, "Search a state or the state it lies under...");
        browser.SelectionChanged += (sender, e) =>
        {
            releaseUnticked.Clear();  // unticks belong to one state's release (StatesWindowAbsorb.cs)
            ShowDetails();
        };
        browser.StarClicked += (sender, row) =>
        {
            PoliticalState? state = Current()?.FindState(row.Id);
            if (state != null)
            {
                Run(new ChangeStateCommand(attributeId, state.WithFavourite(!state.Favourite), "Star state"));
            }
        };

        Content = MakeLayout(MakeNewStateBox());
        Opened += (sender, e) => browser.FocusSearch();
        ShowDetails();
    }

    // "New state: type a name, Enter" under the list.
    private TextBox MakeNewStateBox()
    {
        TextBox newState = new TextBox { PlaceholderText = "New state: type a name, Enter", Margin = new Thickness(0, 6, 0, 0) };
        newState.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && (newState.Text ?? "").Trim().Length > 0)
            {
                e.Handled = true;
                AddState(newState.Text!.Trim());
                newState.Text = "";
            }
        };
        return newState;
    }

    // The list (with the new-state box) on the left, the details on the right, Close at the bottom.
    private Control MakeLayout(TextBox newState)
    {
        Button close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        close.Click += (sender, e) => Close();

        DockPanel left = new DockPanel();
        DockPanel.SetDock(newState, Dock.Bottom);
        left.Children.Add(newState);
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

    /// <summary>Opens the window and waits until it is closed.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="attributeId">The States attribute shown.</param>
    /// <param name="selectedOwners">The provinces and cities selected now (may be empty).</param>
    /// <param name="startStateId">The state selected at first, or null.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed.</returns>
    public static async Task ShowAsync(Window owner, EditingSession session, string attributeId, List<string> selectedOwners,
        string? startStateId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        StatesWindow window = new StatesWindow(session, attributeId, selectedOwners, status);
        window.browser.Reload(startStateId);
        await window.ShowDialog(owner);
    }

    // The States attribute as it is at the date shown, or null when it is gone.
    private AttributeDefinition? Current()
    {
        AttributeDefinition? attribute = session.Editor.Attributes.Find(attributeId);
        return attribute != null && attribute.Kind == AttributeKind.States ? attribute : null;
    }

    private List<GroupRow> Rows()
    {
        counts = null;  // the list is rebuilt: count again (CountOf)
        AttributeDefinition? attribute = Current();
        if (attribute == null)
        {
            return new List<GroupRow>();
        }

        List<GroupRow> rows = StateListing.RowsOf(attribute);
        return session.ShowHidden ? rows : GroupListing.WithoutHidden(rows, browser?.SelectedRow?.Id);
    }

    // How many provinces and cities lie in the state, directly or in a state
    // below it, at the date shown. All states are counted in one pass over
    // the values, the first time a row asks (thousands of rows would
    // otherwise each scan every value).
    private int CountOf(string stateId)
    {
        if (counts == null)
        {
            counts = new Dictionary<string, int>(StringComparer.Ordinal);
            AttributeDefinition? attribute = Current();
            if (attribute != null)
            {
                foreach (AttributeValue value in session.Editor.Attributes.ValuesOf(attributeId).Values)
                {
                    foreach (PoliticalState holder in attribute.UpperChain(value.ChoiceId ?? ""))
                    {
                        counts.TryGetValue(holder.Id, out int known);
                        counts[holder.Id] = known + 1;
                    }
                }
            }
        }

        counts.TryGetValue(stateId, out int count);
        return count;
    }

    // Runs an attribute command; on success the list and the details follow.
    private void Run(IAttributeCommand command)
    {
        Report(command.Name, session.Editor.Execute(command));
    }

    // Runs a character command (functions and holders, format 1.15); on success the details follow.
    private void Run(ICharacterCommand command)
    {
        Report(command.Name, session.Editor.Execute(command));
    }

    // Runs a history command (links); on success the list and the details follow.
    private void Run(ITimeCommand command)
    {
        Report(command.Name, session.Editor.Execute(command));
    }

    private void Report(string name, CommandResult result)
    {
        status(result.WasDone ? name + ": done (Ctrl+Z to undo)." : name + ": " + result.RefusalReason);

        // After the click: the clicked control must not be removed while it handles it.
        string? keep = browser.SelectedRow?.Id;
        Dispatcher.UIThread.Post(() =>
        {
            browser.Reload(keep);
            ShowDetails(result.WasDone ? null : result.RefusalReason);
        });
    }

    private void AddState(string name)
    {
        AttributeDefinition? attribute = Current();
        if (attribute == null)
        {
            return;
        }

        MapColour.TryParse(AttributeDraft.PaletteColour(attribute.States.Count), out MapColour colour);
        PoliticalState state = new PoliticalState(StableIds.NewStateId(), name, colour, null, null);
        CommandResult result = session.Editor.Execute(new AddStateCommand(attributeId, state));
        status(result.WasDone ? "New state: done (Ctrl+Z to undo)." : "New state: " + result.RefusalReason);
        Dispatcher.UIThread.Post(() =>
        {
            browser.Reload(state.Id);
            ShowDetails();
        });
    }

    // Says what is wrong under the details (a refused command, a wrong colour).
    private void ShowProblem(string problem)
    {
        problemText.Text = problem;
    }

    // The right side for the selected state (see the file header).
    private void ShowDetails(string? problem = null)
    {
        details.Children.Clear();
        AttributeDefinition? attribute = Current();
        PoliticalState? state = browser.SelectedRow == null || attribute == null ? null : attribute.FindState(browser.SelectedRow.Id);
        if (attribute == null || state == null)
        {
            details.Children.Add(new TextBlock { Text = "Pick a state in the list, or type a new state's name under it.", TextWrapping = TextWrapping.Wrap });
            return;
        }

        details.Children.Add(new TextBlock { Text = StateListing.PlaceInWords(attribute, state.Id), TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold });
        details.Children.Add(MakeLooksArea(state));
        details.Children.Add(MakeFlagsArea(state));  // StatesWindowFlags.cs
        if (selectedOwners.Count > 0)
        {
            Button put = new Button { Content = "Put the selected provinces in it (" + selectedOwners.Count + ")" };
            put.Click += (sender, e) => Run(new SetAttributeValueCommand(attributeId, selectedOwners, AttributeValue.FromState(state.Id), session.Editor.Features));
            details.Children.Add(put);
        }

        details.Children.Add(MakeLinksArea(attribute, state));  // StatesWindowLinks.cs
        details.Children.Add(MakeAbsorbArea(attribute, state));  // StatesWindowAbsorb.cs
        details.Children.Add(MakeFunctionsArea(state));  // StatesWindowFunctions.cs
        details.Children.Add(MakeStateAttributesArea(state));  // StatesWindowAttributes.cs
        details.Children.Add(MakeRelationsArea(attribute, state));  // StatesWindowRelations.cs
        Button remove = new Button { Content = "Remove state" };
        ToolTip.SetTip(remove, "Its provinces go to the state it lies under (or to none); states under it lie under no state. Ctrl+Z brings all back.");
        remove.Click += (sender, e) => Run(new RemoveStateCommand(attributeId, state.Id));
        details.Children.Add(remove);
        problemText.Text = problem ?? "";
        details.Children.Add(problemText);
    }

    // Name, colour, star, tags and "Hidden", saved together by one button (one undo step).
    private Control MakeLooksArea(PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        TextBox name = new TextBox { Text = state.Name, PlaceholderText = "Name" };
        string colourText = state.Colour.ToHex();
        CheckBox star = new CheckBox { Content = "Favourite (shown first in the lists)", IsChecked = state.Favourite };
        TextBox tags = new TextBox { Text = TagList.ToText(state.Tags), PlaceholderText = "Tags, for example draft, north" };
        CheckBox hidden = new CheckBox { Content = "Hidden (left out of the lists, still drawn)", IsChecked = state.Hidden };
        Button save = new Button { Content = "Save changes" };
        save.Click += (sender, e) =>
        {
            if (!MapColour.TryParse(colourText.Trim(), out MapColour colour))
            {
                ShowProblem("'" + colourText + "' is not a colour like #3a7bd5.");
                return;
            }

            PoliticalState changed = state.WithName((name.Text ?? "").Trim()).WithColour(colour).WithFavourite(star.IsChecked == true)
                .WithLabels(TagList.FromText(tags.Text ?? ""), hidden.IsChecked == true);
            Run(new ChangeStateCommand(attributeId, changed));
        };

        // Generate (format 1.17): a state name from the default list, put in the name box.
        TextBlock nameNote = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap };
        area.Children.Add(NameGeneration.BoxWithButton(name, avoid => NameGeneration.ForState(session, avoid), message => nameNote.Text = message));
        area.Children.Add(nameNote);
        area.Children.Add(AttributeDialog.MakeColourEditor(colourText, text => colourText = text));
        area.Children.Add(star);
        area.Children.Add(tags);
        area.Children.Add(hidden);
        area.Children.Add(save);
        return area;
    }
}
