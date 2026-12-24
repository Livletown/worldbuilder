// AttributePanel.cs (subset 3.3 Interface)
//
// WHAT: the side panel on the right of the window (step 7), in two parts:
//   1. "Attributes": the attributes the user created, with New, Edit and
//      Delete buttons (this file);
//   2. "Selected provinces": the name and the values of the provinces
//      selected with the Select tool, editable (AttributePanelValues.cs).
//
// WHY: Alban's rule (5 December 2026): attributes are created by the user,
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

namespace Worldbuilder.Presentation.Interface;

/// <summary>The attribute side panel (see the file header).</summary>
public sealed partial class AttributePanel : UserControl
{
    private readonly ListBox attributeList = new ListBox { MaxHeight = 220 };
    private readonly List<AttributeDefinition> listed = new List<AttributeDefinition>();

    // The part hidden in view mode (AttributePanelReading.cs): the text
    // above the list, the list, its buttons and the line under them.
    private readonly List<Control> editingPart = new List<Control>();
    private EditingSession? session;

    // True while this panel runs a command: the change notices it causes
    // must not rebuild the panel under the user's cursor.
    private bool applying;

    /// <summary>Builds the panel (empty until <see cref="Attach"/> gives it a map).</summary>
    public AttributePanel()
    {
        StackPanel content = new StackPanel { Margin = new Thickness(8), Spacing = 6 };
        content.Children.Add(new TextBlock { Text = "Attributes", FontWeight = FontWeight.Bold });
        editingPart.Add(new TextBlock
        {
            Text = "Create your own (culture, population...). Each one is a map mode.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.7,
        });
        editingPart.Add(attributeList);
        editingPart.Add(MakeListButtons());
        editingPart.Add(new Separator { Margin = new Thickness(0, 6) });
        foreach (Control control in editingPart)
        {
            content.Children.Add(control);
        }

        content.Children.Add(selectionArea);
        Content = new ScrollViewer { Content = content };
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised with the ID of an attribute just created (the window then shows its map mode).</summary>
    public event EventHandler<string>? AttributeCreated;

    /// <summary>The attributes shown in the list, in order (for tests).</summary>
    public IReadOnlyList<AttributeDefinition> ListedAttributes
    {
        get { return listed; }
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
        CommandResult? result = Run(new CreateAttributeCommand(attribute));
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
        return Run(new ChangeAttributeCommand(draft.Build(previous)));
    }

    /// <summary>Deletes an attribute and its values, as one undoable command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>What happened, or null when no map is open.</returns>
    public CommandResult? DeleteAttribute(string attributeId)
    {
        return Run(new DeleteAttributeCommand(attributeId));
    }

    // Runs an attribute command and reports the result in the status line.
    private CommandResult? Run(IAttributeCommand command)
    {
        if (session == null)
        {
            return null;
        }

        // The editor's change notice refreshes the panel (OnMapOrSelectionChanged).
        CommandResult result = session.Editor.Execute(command);
        StatusMessage?.Invoke(this, result.WasDone
            ? command.Name + ": done (Ctrl+Z to undo)."
            : command.Name + ": " + result.RefusalReason);
        return result;
    }

    private Control MakeListButtons()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        Button create = new Button { Content = "New..." };
        create.Click += async (sender, e) => await AskAndCreateAsync();
        Button edit = new Button { Content = "Edit..." };
        edit.Click += async (sender, e) => await AskAndChangeAsync();
        Button delete = new Button { Content = "Delete" };
        delete.Click += (sender, e) =>
        {
            AttributeDefinition? chosen = ChosenAttribute();
            if (chosen != null)
            {
                DeleteAttribute(chosen.Id);
            }
        };
        row.Children.Add(create);
        row.Children.Add(edit);
        row.Children.Add(delete);
        return row;
    }

    private async Task AskAndCreateAsync()
    {
        if (session == null || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        AttributeDraft? draft = await AttributeDialog.AskAsync(owner, null, false, session?.Names.Library.ListNames());
        if (draft != null)
        {
            CreateAttribute(draft);
        }
    }

    private async Task AskAndChangeAsync()
    {
        AttributeDefinition? chosen = ChosenAttribute();
        if (chosen == null || TopLevel.GetTopLevel(this) is not Window owner)
        {
            StatusMessage?.Invoke(this, "Pick an attribute in the list first.");
            return;
        }

        if (chosen.Kind == AttributeKind.FromNewerApp)
        {
            StatusMessage?.Invoke(this, "This attribute was made by a newer version of the app and cannot be changed here.");
            return;
        }

        AttributeDraft? draft = await AttributeDialog.AskAsync(owner, chosen, false, session?.Names.Library.ListNames());
        if (draft != null)
        {
            ChangeAttribute(draft);
        }
    }

    private AttributeDefinition? ChosenAttribute()
    {
        int index = attributeList.SelectedIndex;
        return index >= 0 && index < listed.Count ? listed[index] : null;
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
        string? chosenId = ChosenAttribute()?.Id;
        listed.Clear();
        List<string> lines = new List<string>();
        if (session != null)
        {
            foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
            {
                listed.Add(attribute);
                lines.Add(DescribeInList(attribute));
            }
        }

        attributeList.ItemsSource = lines;
        attributeList.SelectedIndex = listed.FindIndex(attribute => attribute.Id == chosenId);
        ShowEditingPart();  // AttributePanelReading.cs
        RefreshSelection();
    }

    private static string DescribeInList(AttributeDefinition attribute)
    {
        string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
        if (attribute.Hidden)
        {
            name += " (hidden)";  // format 1.11: still listed here, to be edited or shown again
        }

        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                return name + "  (category, " + attribute.Choices.Count + " choices)";
            case AttributeKind.Number:
                return name + "  (number)";
            case AttributeKind.Text:
                return name + "  (text)";
            case AttributeKind.YesNo:
                return name + "  (yes / no)";
            case AttributeKind.Groups:
                return name + "  (groups: " + attribute.Levels.Count + " levels, " + attribute.Groups.Count + " groups)";
            case AttributeKind.States:
                return name + "  (states: " + attribute.States.Count + " states, " + attribute.LinkKinds.Count + " kinds of link)";
            default:
                return name + "  (from a newer app version)";
        }
    }
}
