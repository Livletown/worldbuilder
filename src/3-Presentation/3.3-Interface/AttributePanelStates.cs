// AttributePanelStates.cs (subset 3.3 Interface)
//
// WHAT: the part of the attribute panel ("partial class") for attributes
// of kind States (format 1.12). For the selected provinces (and cities),
// under the attribute's name:
//   - a list: "(none)" and a short list of states (favourites, recently
//     used, the current one; all of them when there are only a few,
//     StateListing.cs); picking one puts the selected provinces in it
//     (an ordinary value: SetAttributeValueCommand, one undo step);
//   - "States...": the States window (StatesWindow.cs): every state, with
//     search, and where each one is linked (under which state, from which
//     date). The provinces selected now can be put in any state from there;
//   - a box "New state: type a name, Enter": creates the state and puts the
//     selected provinces in it, in the same undo step (AddStateCommand);
//   - where their state lies at the date shown, in words: "Dijon, a
//     substate of Burgundy, a vassal of France", after the state's flag
//     at the date shown when it has one (format 1.20);
//   - who holds the functions of that state and of the states above it at
//     the date shown (format 1.15): "King of France: Robert"; a click on a
//     name opens the family tree on that person (AttributePanelFunctions.cs).
// A row whose provinces are in different states shows "(mixed)".
//
// WHY THE SAME SHAPE AS GROUP ROWS (AttributePanelGroups.cs): the project
// owner already knows it, and it stays usable with thousands of states.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>States part of the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    /// <summary>The height of a state's flag in the panel, in pixels (format 1.20).</summary>
    public const double FlagHeight = 28;

    /// <summary>Creates a state and puts the selected provinces in it, as one undoable command.</summary>
    /// <param name="attributeId">The States attribute's ID.</param>
    /// <param name="name">The new state's name.</param>
    /// <returns>What happened, or null when nothing is selected or the attribute is gone.</returns>
    public CommandResult? PlaceSelectionInNewState(string attributeId, string name)
    {
        List<string> owners = SelectedOwners();
        return owners.Count == 0 ? null : PlaceInNewState(attributeId, owners, name);
    }

    private CommandResult? PlaceInNewState(string attributeId, List<string> provinceIds, string name)
    {
        AttributeDefinition? attribute = session?.Editor.Attributes.Find(attributeId);
        if (attribute == null)
        {
            return null;
        }

        MapColour.TryParse(AttributeDraft.PaletteColour(attribute.States.Count), out MapColour colour);
        PoliticalState state = new PoliticalState(StableIds.NewStateId(), name.Trim(), colour, null, null);
        return RunAndRefresh(new AddStateCommand(attributeId, state, provinceIds, session!.Editor.Features));
    }

    // Runs the command, then rebuilds the panel once the current click is over
    // (the same reason as for groups: the list must not vanish while in use).
    private CommandResult? RunAndRefresh(IAttributeCommand command)
    {
        CommandResult? result;
        applying = true;
        try
        {
            result = Run(command);
        }
        finally
        {
            applying = false;
        }

        Dispatcher.UIThread.Post(Refresh);
        return result;
    }

    // The attribute's name, then its list, buttons, new-state box and place in words.
    private Control MakeStatesRows(AttributeDefinition attribute, List<string> selected)
    {
        string? shared = SharedStateOf(attribute, selected, out bool mixed);
        Button open = MakeStatesButton(attribute, mixed ? null : shared);
        DockPanel listRow = new DockPanel();
        DockPanel.SetDock(open, Dock.Right);
        listRow.Children.Add(open);
        listRow.Children.Add(MakeStateBox(attribute, selected, shared, mixed));

        TypedValueBox newState = MakeTypedBox("", "New state: type a name, Enter", typed =>
        {
            if (typed.Trim().Length > 0)
            {
                PlaceInNewState(attribute.Id, selected, typed);
            }

            return "";
        }, enterOnly: true);
        newState.Box.HorizontalAlignment = HorizontalAlignment.Stretch;

        StackPanel editors = new StackPanel { Spacing = 2 };
        editors.Children.Add(listRow);
        editors.Children.Add(newState.Box);
        if (!mixed && shared != null)
        {
            editors.Children.Add(MakePlaceLine(attribute, shared));
            editors.Children.Add(MakeHolderLines(attribute, shared));  // AttributePanelFunctions.cs
        }

        StackPanel rows = new StackPanel { Spacing = 4 };
        rows.Children.Add(new TextBlock { Text = attribute.Name.Length > 0 ? attribute.Name : "(no name)", FontWeight = FontWeight.SemiBold });
        rows.Children.Add(editors);
        return rows;
    }

    // "Dijon, a substate of Burgundy", after the state's flag at the date
    // shown when it has one (format 1.20).
    private Control MakePlaceLine(AttributeDefinition attribute, string stateId)
    {
        TextBlock words = new TextBlock
        {
            Text = StateListing.PlaceInWords(attribute, stateId),
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.75,
            VerticalAlignment = VerticalAlignment.Center,
        };
        IImage? flag = session!.FlagOfState(stateId);
        if (flag == null)
        {
            return words;
        }

        DockPanel line = new DockPanel();
        Avalonia.Size size = FlagPictures.SizeAtHeight(flag, FlagHeight);
        Image picture = new Image { Source = flag, Width = size.Width, Height = size.Height, Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        DockPanel.SetDock(picture, Dock.Left);
        line.Children.Add(picture);
        line.Children.Add(words);
        return line;
    }

    // The state the selected provinces share (null for none), and whether they differ.
    private string? SharedStateOf(AttributeDefinition attribute, List<string> selected, out bool mixed)
    {
        AttributeBook book = session!.Editor.Attributes;
        string? shared = StateIdOf(attribute, book.ValueOf(attribute.Id, selected[0]));
        mixed = false;
        foreach (string provinceId in selected)
        {
            if (StateIdOf(attribute, book.ValueOf(attribute.Id, provinceId)) != shared)
            {
                mixed = true;
            }
        }

        return shared;
    }

    // The short list of states: picking one puts the selected provinces in it.
    private ComboBox MakeStateBox(AttributeDefinition attribute, List<string> selected, string? shared, bool mixed)
    {
        List<string> names = new List<string> { "(none)" };
        List<string?> ids = new List<string?> { null };
        foreach (GroupRow row in StateListing.ShortList(attribute, mixed ? null : shared, session!.ShowHidden))
        {
            names.Add(GroupListing.ShortLabel(row));
            ids.Add(row.Id);
        }

        ComboBox box = new ComboBox { ItemsSource = names, MinWidth = 150, PlaceholderText = "(mixed)" };

        // Set before the handler is attached, so filling the list runs no command.
        box.SelectedIndex = mixed ? -1 : ids.IndexOf(shared);
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                string? id = ids[box.SelectedIndex];
                RunAndRefresh(new SetAttributeValueCommand(attribute.Id, selected, id == null ? null : AttributeValue.FromState(id),
                    session?.Editor.Features));
            }
        };
        return box;
    }

    // "States...": opens the States window on the shared state (or none).
    private Button MakeStatesButton(AttributeDefinition attribute, string? startStateId)
    {
        Button open = new Button { Content = "States..." };
        ToolTip.SetTip(open, "Every state, with search: rename, recolour, star, link a state under another from a date, remove");
        open.Click += async (sender, e) =>
        {
            // The provinces selected NOW, for "Put the selected provinces in it".
            List<string> owners = SelectedOwners();
            if (session != null && TopLevel.GetTopLevel(this) is Window owner)
            {
                await StatesWindow.ShowAsync(owner, session, attribute.Id, owners, startStateId,
                    message => StatusMessage?.Invoke(this, message));
                Dispatcher.UIThread.Post(Refresh);
            }
        };
        return open;
    }

    private static string? StateIdOf(AttributeDefinition attribute, AttributeValue? value)
    {
        return value == null || !value.Fits(attribute) ? null : value.ChoiceId;
    }
}
