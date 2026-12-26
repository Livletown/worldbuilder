// MainWindowStatePanel.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the STATE
// PANEL in the map's top-right corner (StatePanel.cs, 0.39.0). This part
//   - decides which state it shows: the state of the first selected
//     province (or city), in the States attribute of the map mode shown,
//     else in the map's first States attribute; on a States map mode of a
//     lower level, the state the map draws for it there
//     (StateSummary.StateFor). A click on "Vassal of France" in the panel shows
//     France until the selection changes;
//   - remakes it after every change that could alter it (selection, date,
//     map mode, attributes, characters, look), once per burst of notices;
//   - answers its buttons: the Characters, Family tree, Lineages and States
//     windows, the parliament view (0.44.0), the "⚙" window and "×";
//   - keeps View > "Show the state panel" ticked right. Whether the panel
//     is shown is part of the map's look (MapLook.ShowStatePanel, saved with
//     the map, inferred from the owner's choice to save the panel's ticks
//     in the map).
// A map without any States attribute shows no panel at all; nor does a map
// with nothing selected, or the Cartography tool: an empty card would only hide
// a part of the map.

using System;
using System.Collections.Generic;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The state panel's part of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // True while a remake of the panel waits on the window's thread.
    private bool statePanelPending;

    // A state chosen in the panel itself ("France" in "Vassal of France"), kept until the selection changes.
    private string? statePanelOverride;

    // The "⚙" window, while it is open.
    private StatePanelChoicesWindow? statePanelChoices;

    // Connects the panel's buttons once, when the window is made (called by the constructor).
    private void ConnectStatePanelButtons()
    {
        MapStatePanel.HideRequested += (sender, e) => SetStatePanelShown(false);
        MapStatePanel.ChoicesRequested += (sender, e) => OpenStatePanelChoices();
        MapStatePanel.StateRequested += (sender, stateId) =>
        {
            statePanelOverride = stateId;
            UpdateStatePanel();
        };
        MapStatePanel.StatesWindowRequested += OnPanelStatesWindow;
        MapStatePanel.CharacterRequested += OnPanelCharacter;
        MapStatePanel.FamilyTreeRequested += OnPanelFamilyTree;
        MapStatePanel.LineageRequested += OnPanelLineage;
        MapStatePanel.ParliamentRequested += OnPanelParliament;
    }

    // Called when a map is opened: the panel follows its selection, date, characters and look.
    private void ConnectStatePanel(EditingSession opened)
    {
        statePanelOverride = null;
        statePanelChoices?.Close();
        MapEditor editor = opened.Editor;
        opened.Selection.SelectionChanged += (sender, e) =>
        {
            statePanelOverride = null;
            UpdateStatePanelOf(opened);
        };
        editor.AttributesChanged += (sender, e) => UpdateStatePanelOf(opened);
        editor.CharactersChanged += (sender, e) => UpdateStatePanelOf(opened);
        editor.ShownDateChanged += (sender, e) => UpdateStatePanelOf(opened);
        editor.LookChanged += (sender, e) => UpdateStatePanelOf(opened);
        editor.EditRefused += (sender, e) => UpdateStatePanelOf(opened);  // view mode (0.48.0)
        UpdateStatePanel();
    }

    // A notice from a map that is no longer open is ignored.
    private void UpdateStatePanelOf(EditingSession from)
    {
        if (ReferenceEquals(from, session))
        {
            UpdateStatePanel();
        }
    }

    // Asks for the panel to be made again once the current notices are over (as for the legend).
    private void UpdateStatePanel()
    {
        if (statePanelPending)
        {
            return;
        }

        statePanelPending = true;
        Dispatcher.UIThread.Post(MakeStatePanel);
    }

    /// <summary>Makes the state panel again now (tests call it instead of waiting for the window's thread).</summary>
    internal void MakeStatePanel()
    {
        statePanelPending = false;
        MapStatePanel.ReadOnly = InViewMode;
        bool wanted = session != null && session.Editor.Look.ShowStatePanel;
        StatePanelMenuCheck.IsChecked = wanted;
        AttributeDefinition? states = session == null ? null : StatesForPanel(session.Editor.Attributes);
        if (!wanted || states == null || SelectedTool() == ToolChoice.Cartography)
        {
            MapStatePanel.HidePanel();
            return;
        }

        string? stateId = statePanelOverride != null && states.FindState(statePanelOverride) != null
            ? statePanelOverride
            : StateOfSelection(states);
        CharacterBook book = session!.Editor.Characters;
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        StateSummary? summary = stateId == null ? null : StateSummary.Make(states, stateId, book, at, session.Editor.Look.StatePanelAttributes);
        if (summary == null)
        {
            if (session.Selection.Selected.Count == 0 && session.Selection.SelectedCities.Count == 0)
            {
                MapStatePanel.HidePanel();
                return;
            }

            MapStatePanel.ShowHint("In no state of " + (states.Name.Length > 0 ? states.Name : "(no name)") + ".");
            return;
        }

        List<PoliticalState> upper = states.UpperChain(summary.State.Id);
        upper.RemoveAt(0);  // the chain starts with the state itself
        string? linkName = summary.State.KindId == null ? null : states.FindLinkKind(summary.State.KindId)?.Name;
        MapStatePanel.PortraitOf = session.PortraitOf;
        MapStatePanel.ShowState(summary, linkName, upper, session.FlagOfState(summary.State.Id), NumberInWords);
    }

    // The States attribute of the map mode shown, else the map's first one (shown ones before hidden ones).
    private AttributeDefinition? StatesForPanel(AttributeBook book)
    {
        AttributeDefinition? shown = ShownAttributeId == null ? null : book.Find(ShownAttributeId);
        if (shown != null && shown.Kind == AttributeKind.States)
        {
            return shown;
        }

        AttributeDefinition? hidden = null;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind == AttributeKind.States && !attribute.Hidden)
            {
                return attribute;
            }

            if (attribute.Kind == AttributeKind.States && hidden == null)
            {
                hidden = attribute;
            }
        }

        return hidden;
    }

    // The state shown for the first selected province, or else the first
    // selected city; null when nothing is selected or it has no state.
    private string? StateOfSelection(AttributeDefinition states)
    {
        List<string> owners = new List<string>(session!.Selection.Selected);
        owners.AddRange(session.Selection.SelectedCities);
        if (owners.Count == 0)
        {
            return null;
        }

        AttributeValue? value = session.Editor.Attributes.ValueOf(states.Id, owners[0]);
        string? own = value == null || !value.Fits(states) ? null : value.ChoiceId;
        string? shownLevel = ShownAttributeId == states.Id ? ShownLevelId : null;
        return StateSummary.StateFor(states, own, shownLevel);
    }

    // A number of the history's scale in words: the label of the history
    // date with that number when there is one ("Coronation of Aldric"),
    // else the number itself ("1090").
    private string NumberInWords(double number)
    {
        HistoryDate? date = session?.Editor.Timed.Timeline.FindByOrder(number);
        return date != null && date.Label.Length > 0 ? date.Label : CharacterDate.NumberText(number);
    }

    // Shows or hides the panel by changing the map's look. Like every look
    // change it redraws the map once (MainWindowLook.ShowLook), which the
    // panel does not need; a click is rare enough for that not to matter.
    private void SetStatePanelShown(bool shown)
    {
        if (session != null)
        {
            SetLook(session.Editor.Look with { ShowStatePanel = shown });  // MainWindowLook.cs
            if (!session.Editor.Look.ShowStatePanel)  // still shown when a read-only map refused
            {
                MessageText.Text = "State card hidden: View > State card brings it back.";
            }
            else if (SelectedTool() == ToolChoice.Cartography || (session.Selection.Selected.Count == 0 && session.Selection.SelectedCities.Count == 0))
            {
                MessageText.Text = "State card on: it appears when a province is selected.";
            }
        }
    }

    private void OnStatePanelMenuClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            SetStatePanelShown(!session.Editor.Look.ShowStatePanel);
        }
    }

    // The "⚙" window: each tick changes the look at once.
    private void OpenStatePanelChoices()
    {
        if (session == null)
        {
            return;
        }

        if (statePanelChoices != null)
        {
            statePanelChoices.Activate();
            return;
        }

        EditingSession shown = session;
        statePanelChoices = StatePanelChoicesWindow.Open(this, shown.Editor.Characters, shown.Editor.Look, (attributeId, ticked) =>
        {
            if (ReferenceEquals(shown, session))
            {
                SetLook(shown.Editor.Look.WithStatePanelAttribute(attributeId, ticked));
            }
        });
        statePanelChoices.Closed += (sender, e) => statePanelChoices = null;
    }

    private async void OnPanelStatesWindow(object? sender, string stateId)
    {
        AttributeDefinition? states = session == null ? null : StatesForPanel(session.Editor.Attributes);
        if (session == null || states == null)
        {
            return;
        }

        await StatesWindow.ShowAsync(this, session, states.Id, stateId, message => StatusText.Text = message);
    }

    private async void OnPanelCharacter(object? sender, string characterId)
    {
        if (session != null)
        {
            lastCharacterId = await CharactersWindow.ShowAsync(this, session, characterId, message => StatusText.Text = message) ?? lastCharacterId;
        }
    }

    private async void OnPanelFamilyTree(object? sender, string characterId)
    {
        if (session != null)
        {
            lastCharacterId = await FamilyTreeWindow.ShowAsync(this, session, characterId) ?? lastCharacterId;
        }
    }

    private async void OnPanelLineage(object? sender, string lineageId)
    {
        if (session != null)
        {
            lastLineageId = await LineagesWindow.ShowAsync(this, session, lineageId, message => StatusText.Text = message) ?? lastLineageId;
        }
    }

    // "Parliament" beside a function of several seats (0.44.0).
    private void OnPanelParliament(object? sender, string functionId)
    {
        if (session != null)
        {
            ParliamentWindow.Open(this, session, functionId, message => StatusText.Text = message);
        }
    }
}
