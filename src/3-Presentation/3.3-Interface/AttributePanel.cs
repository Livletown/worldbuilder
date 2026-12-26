// AttributePanel.cs (subset 3.3 Interface)
//
// WHAT: the two parts of the side panel about attributes (step 7), each in
// a tab of its own (MainWindow.axaml):
//   1. "Selection": the name and the values of the selected provinces,
//      editable (AttributePanelValues.cs). It is the content of this control;
//   2. "Attributes": the attributes the user created, with New, Edit and
//      Delete buttons (this file). It is ListPart, which the window puts in
//      the other tab.
//
// WHY ONE CLASS for two tabs: both follow the same map and run the same
// commands. WHY TWO TABS: what is selected changes at every click; the list
// of attributes is set up once and then left alone.
//
// WHY: the project owner's rule (5 December 2026): attributes are created by the user,
// and each one becomes a map mode at once. This panel is where they are
// created; the window then shows the new attribute's map mode.
//
// Every change goes through a command (CLAUDE.md, rule 6), so Ctrl+Z
// undoes it. The panel only builds commands and hands them to the editor.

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
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The attribute side panel (see the file header).</summary>
public sealed partial class AttributePanel : UserControl
{
    private readonly ContentControl attributeArea = new ContentControl();  // holds attributeList
    private ObjectBrowser? attributeList;  // the list common to all objects (subset 3.5), or null without a map

    private EditingSession? session;

    // True while this panel runs a command: the change notices it causes
    // must not rebuild the panel under the user's cursor.
    private bool applying;

    /// <summary>Builds the panel (empty until <see cref="Attach"/> gives it a map).</summary>
    public AttributePanel()
    {
        Content = new ScrollViewer { Content = selectionArea };
        StackPanel list = new StackPanel { Margin = new Thickness(8), Spacing = 6 };
        list.Children.Add(InfoButton.Line("What provinces can have", "Create your own attributes: culture, religion, population, owner... Each one becomes a map mode."));
        list.Children.Add(attributeArea);
        list.Children.Add(MakeListButtons());
        ListPart = new ScrollViewer { Content = list };
    }

    /// <summary>The list of the map's attributes, shown by the window in its own tab.</summary>
    public Control ListPart { get; }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised with the ID of an attribute just created (the window then shows its map mode).</summary>
    public event EventHandler<string>? AttributeCreated;

    /// <summary>The attributes shown in the list, in order (for tests).</summary>
    public IReadOnlyList<AttributeDefinition> ListedAttributes
    {
        get
        {
            List<AttributeDefinition> listed = new List<AttributeDefinition>();
            foreach (ObjectRow row in attributeList?.ShownRows ?? Array.Empty<ObjectRow>())
            {
                listed.Add(session!.Editor.Attributes.Find(row.Id)!);
            }

            return listed;
        }
    }

    /// <summary>Shows the attributes and selection of a map being edited (null: nothing).</summary>
    /// <param name="newSession">The session, or null.</param>
    public void Attach(EditingSession? newSession)
    {
        if (session != null)
        {
            session.Editor.AttributesChanged -= OnMapOrSelectionChanged;
            session.Editor.Changed -= OnMapChanged;
            session.Editor.FeaturesChanged -= OnMapOrSelectionChanged;
            session.Selection.SelectionChanged -= OnMapOrSelectionChanged;
            session.Editor.EditRefused -= OnEditRefused;
            session.Editor.ViewModeChanged -= OnMapOrSelectionChanged;
        }

        session = newSession;
        attributeList = session == null ? null : AttributeList.Make(session, message => StatusMessage?.Invoke(this, message));
        attributeArea.Content = attributeList;
        if (session != null)
        {
            session.Editor.AttributesChanged += OnMapOrSelectionChanged;
            session.Editor.Changed += OnMapChanged;

            // A city renamed (or its renaming undone) shows its new name.
            session.Editor.FeaturesChanged += OnMapOrSelectionChanged;
            session.Selection.SelectionChanged += OnMapOrSelectionChanged;
            session.Editor.EditRefused += OnEditRefused;
            session.Editor.ViewModeChanged += OnMapOrSelectionChanged;  // values to read or to set (AttributePanelReading.cs)
        }

        Refresh();
    }

    /// <summary>Creates an attribute from a checked draft, as one undoable command.</summary>
    /// <param name="draft">The draft (FindProblem must give null).</param>
    /// <returns>What happened, or null when no map is open.</returns>
    public CommandResult? CreateAttribute(AttributeDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        AttributeDefinition attribute = draft.Build(null);
        CommandResult? result = Run(new CreateAttributeCommand(attribute), draft.Folders);
        if (result != null && result.WasDone)
        {
            AttributeCreated?.Invoke(this, attribute.Id);
        }

        return result;
    }

    /// <summary>Changes an attribute from a checked draft, as one undoable command.</summary>
    /// <param name="draft">The draft of an existing attribute.</param>
    /// <returns>What happened, or null when no map is open.</returns>
    public CommandResult? ChangeAttribute(AttributeDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        AttributeDefinition? previous = session?.Editor.Attributes.Find(draft.Id);
        return Run(new ChangeAttributeCommand(draft.Build(previous)), draft.Folders);
    }

    /// <summary>Deletes an attribute and its values, as one undoable command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>What happened, or null when no map is open.</returns>
    public CommandResult? DeleteAttribute(string attributeId)
    {
        return Run(new DeleteAttributeCommand(attributeId));
    }

    // Runs an attribute command and reports the result in the status line.
    // "folders": the changes made to the folders of its groups in the
    // attribute window, done in the same undo step (GroupList.cs).
    private CommandResult? Run(IAttributeCommand command, DraftFolders? folders = null)
    {
        if (session == null)
        {
            return null;
        }

        // The editor's change notice refreshes the panel (OnMapOrSelectionChanged).
        CommandResult result = session.Editor.ExecuteThenPlace(
            () => session.Editor.Execute(command),
            book => folders == null ? book : folders.ApplyTo(book));
        StatusMessage?.Invoke(this, result.WasDone
            ? command.Name + ": done (Ctrl+Z to undo)."
            : command.Name + ": " + result.RefusalReason);
        return result;
    }

    private Control MakeListButtons()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        Button create = new Button { Content = "New..." };
        create.Click += async (sender, e) =>
        {
            if (TopLevel.GetTopLevel(ListPart) is Window owner)
            {
                await AskAndCreateAsync(owner);
            }
        };
        Button edit = new Button { Content = "Edit..." };
        edit.Click += async (sender, e) => await AskAndChangeAsync();
        Button delete = new Button { Content = "Delete" };
        delete.Click += (sender, e) => attributeList?.DeleteSelected();  // the same as the Delete key in the list
        row.Children.Add(create);
        row.Children.Add(edit);
        row.Children.Add(delete);
        return row;
    }

    /// <summary>Asks for a new attribute in its window, and creates it ("New..." and Map > New attribute...).</summary>
    /// <param name="owner">The main window. Given, not looked for: the list is in no window while another tab is shown.</param>
    /// <returns>A task that ends when the window is closed.</returns>
    public async Task AskAndCreateAsync(Window owner)
    {
        if (session == null)
        {
            return;
        }

        AttributeDraft? draft = await AttributeDialog.AskAsync(owner, null, false, session.Names.Library.ListNames(), folders: new DraftFolders(session.Editor.Folders, session.ListMemoryOf));
        if (draft != null)
        {
            CreateAttribute(draft);
        }
    }

    private async Task AskAndChangeAsync()
    {
        AttributeDefinition? chosen = ChosenAttribute();
        if (chosen == null || TopLevel.GetTopLevel(ListPart) is not Window owner)
        {
            StatusMessage?.Invoke(this, "Pick one attribute in the list first.");
            return;
        }

        if (chosen.Kind == AttributeKind.FromNewerApp)
        {
            StatusMessage?.Invoke(this, "This attribute was made by a newer version of the app and cannot be changed here.");
            return;
        }

        AttributeDraft? draft = await AttributeDialog.AskAsync(owner, chosen, false, session?.Names.Library.ListNames(), folders: session == null ? null : new DraftFolders(session.Editor.Folders, session.ListMemoryOf));
        if (draft != null)
        {
            ChangeAttribute(draft);
        }
    }

    // The attribute selected in the list, or null when none or several are.
    private AttributeDefinition? ChosenAttribute()
    {
        return attributeList?.SelectedIds.Count == 1 ? session?.Editor.Attributes.Find(attributeList.SelectedIds[0]) : null;
    }

    // A shape change can rename or remove a selected province.
    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        OnMapOrSelectionChanged(sender, EventArgs.Empty);
    }

    // View mode (0.48.0) refused a value just chosen in the panel: show the
    // map's true values again. Posted, so the list being clicked is not
    // replaced while it still handles its click.
    private void OnEditRefused(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(Refresh);
    }

    private void OnMapOrSelectionChanged(object? sender, EventArgs e)
    {
        if (!applying)
        {
            Refresh();
        }
    }

    /// <summary>Shows the current attributes and selection again (after any change).</summary>
    public void Refresh()
    {
        attributeList?.Reload();
        RefreshSelection();
    }
}
