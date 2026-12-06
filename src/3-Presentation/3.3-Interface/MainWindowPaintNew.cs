// MainWindowPaintNew.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class: the Paint row's two "New"
// buttons (after 0.23.0, the project owner's request):
//   - "New value..." (named after what it makes: "New area...", "New
//     state..."): shown for a category, a group level or States. It opens
//     NewValueDialog.cs; after OK, the value is added (one undo step) and
//     becomes the value painted, so the next click paints with it;
//   - "New attribute...": the attribute window, as the side panel's
//     "New..." does; the new attribute's map mode is shown at once, so the
//     row is ready to paint it.
//
// WHY: making a value used to mean leaving Paint for the side panel or the
// attribute window, then coming back and finding the value in the list.
// The owner wanted to save those trips.

using Avalonia.Controls;
using Avalonia.Interactivity;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Paint row's "New value..." and "New attribute..." buttons (see the file header).</summary>
public sealed partial class MainWindow
{
    // Shows "New value..." when the map mode shown can get one, named after what it makes.
    private void ShowPaintNewButtons(AttributeDefinition? attribute)
    {
        NewValueDraft? draft = NewValueDraft.For(attribute, ShownGroupLevelId, painted: null, favourite: false);
        PaintNewValueButton.IsVisible = draft != null;
        PaintNewValueButton.Content = draft == null ? "New value..." : "New " + draft.What + "...";
    }

    // False when the value names a choice, group or state the attribute no
    // longer has: after Ctrl+Z took a new value away, painting with it
    // would only be refused at each click.
    private static bool ValueStillExists(AttributeDefinition? attribute, AttributeValue? value)
    {
        if (attribute == null || value?.ChoiceId == null)
        {
            return true;
        }

        string id = value.ChoiceId;
        return attribute.FindChoice(id) != null || attribute.FindGroup(id) != null || attribute.FindState(id) != null;
    }

    /// <summary>
    /// The draft "New value..." starts from, for the map mode shown, or null
    /// when it gets none. Public for tests, which cannot fill in the window.
    /// </summary>
    /// <returns>The draft with its defaults, or null.</returns>
    public NewValueDraft? NewPaintValueDraft()
    {
        if (session == null || ShownAttributeId == null)
        {
            return null;
        }

        AttributeDefinition? attribute = session.Editor.Attributes.Find(ShownAttributeId);
        AttributeValue? painted = session.Painter.ValueChosen ? session.Painter.Value : null;
        // Starred at first when the list will hold only favourites (NewValueDraft.cs).
        bool favouritesOnly = attribute != null && ValueCount(attribute) + 1 > FavouritesOnlyAbove && PaintAllCheck.IsChecked != true;
        return NewValueDraft.For(attribute, ShownGroupLevelId, painted, favouritesOnly, session.ShowHidden);
    }

    /// <summary>Adds the value of a checked draft, as one undo step, and makes it the value painted.</summary>
    /// <param name="draft">The draft (FindProblem gives null).</param>
    /// <returns>What happened, or null when no map is open.</returns>
    public CommandResult? AddPaintValue(NewValueDraft draft)
    {
        System.ArgumentNullException.ThrowIfNull(draft);
        if (session == null)
        {
            return null;
        }

        IAttributeCommand command = draft.Build(out AttributeValue value);
        CommandResult result = session.Editor.Execute(command);
        if (!result.WasDone)
        {
            MessageText.Text = command.Name + ": " + result.RefusalReason;
            return result;
        }

        // The change notice has refreshed the row already, with the old value;
        // now the new one is painted, and the row shows it.
        session.Painter.Value = value;
        session.Painter.ValueChosen = true;
        RefreshPaintRow();
        MessageText.Text = command.Name + " \"" + draft.Name.Trim() + "\": done, Paint paints with it now (Ctrl+Z to undo).";
        return result;
    }

    private async void OnPaintNewValueClick(object? sender, RoutedEventArgs e)
    {
        NewValueDraft? draft = NewPaintValueDraft();
        if (draft == null || session == null)
        {
            return;
        }

        EditingSession asking = session;
        bool ok = await NewValueDialog.AskAsync(this, draft, (owner, level) => asking.ChooseGroupAsync(owner, draft.AttributeId, level));
        // Another map may have been opened meanwhile: only the same one gets the value.
        if (ok && session == asking)
        {
            AddPaintValue(draft);
        }
    }

    private async void OnPaintNewAttributeClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        EditingSession asking = session;
        AttributeDraft? draft = await AttributeDialog.AskAsync(this, null, false, names.Library.ListNames());
        if (draft != null && session == asking)
        {
            // The side panel creates it and shows its map mode (AttributeCreated).
            AttributeSidePanel.CreateAttribute(draft);
        }
    }
}
