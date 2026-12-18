// FeaturePanel.cs (subset 3.3 Interface)
//
// WHAT: the part of the right-hand side panel for the selected river or
// city (step 7b), shown only while one is selected (River or City tool):
//   - its name (applied with Enter or when leaving the box);
//   - for a river: its three effects, each on or off (magnet, split, water
//     channel), and the channel's width in map units;
//   - for a city (step 10c): a reminder that its values are in the
//     attribute panel below (picking a city also selects it there);
//   - for a river (December 2026): an "Edit shape" button, which picks
//     the Edit shape tool with this river's nodes shown (the window does
//     the switch: EditShapeAsked);
//   - a Delete button (the Delete key does the same).
//
// WHY: the project owner's choice (5 December 2026): each effect is the user's choice,
// per river. Every change goes through a command (CLAUDE.md, rule 6), so
// Ctrl+Z undoes it; when a command is refused (for example a channel too
// wide for the river's bends), the panel shows the river as it really is
// and the status line says why.

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Shows and edits the selected river or city (see the file header).</summary>
public sealed class FeaturePanel : UserControl
{
    private readonly StackPanel content = new StackPanel { Margin = new Thickness(8), Spacing = 6 };
    private EditingSession? session;
    private TypedValueBox? nameBox;
    private TypedValueBox? widthBox;

    // True while this panel runs a command: the change notices it causes
    // must not rebuild the panel under the user's cursor.
    private bool applying;

    /// <summary>Creates the panel (empty and hidden until something is selected).</summary>
    public FeaturePanel()
    {
        Content = content;
        IsVisible = false;
    }

    /// <summary>A message for the status line (why a change was refused, for example).</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised with a river's ID when its "Edit shape" button is clicked: the window picks the Edit shape tool for it.</summary>
    public event EventHandler<string>? EditShapeAsked;

    /// <summary>Follows another editing session (or none).</summary>
    /// <param name="newSession">The session, or null.</param>
    public void Attach(EditingSession? newSession)
    {
        if (session != null)
        {
            session.Features.Changed -= OnChanged;
            session.Editor.FeaturesChanged -= OnChanged;
            session.Editor.EditRefused -= OnEditRefused;
        }

        session = newSession;
        if (session != null)
        {
            session.Features.Changed += OnChanged;
            session.Editor.FeaturesChanged += OnChanged;
            session.Editor.EditRefused += OnEditRefused;
        }

        Rebuild();
    }

    /// <summary>
    /// Switches one effect of the selected river, or sets its width; used by
    /// the check boxes, and by tests.
    /// </summary>
    /// <param name="effects">The river's new effects.</param>
    /// <returns>What happened, or null when no river is selected.</returns>
    public CommandResult? ChangeEffects(RiverEffects effects)
    {
        River? river = session?.Features.SelectedRiver;
        if (session == null || river == null)
        {
            return null;
        }

        return Run(new ChangeRiverEffectsCommand(river.Id, effects, session.SnapDistance));
    }

    // View mode (0.48.0) refused a change typed or ticked here: show the
    // river or city as it is again (posted, after the click is handled).
    private void OnEditRefused(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(Rebuild);
    }

    private void OnChanged(object? sender, EventArgs e)
    {
        if (!applying)
        {
            Rebuild();
        }
    }

    private void Rebuild()
    {
        nameBox?.Retire();
        widthBox?.Retire();
        nameBox = null;
        widthBox = null;
        content.Children.Clear();
        River? river = session?.Features.SelectedRiver;
        City? city = session?.Features.SelectedCity;
        IsVisible = river != null || city != null;
        if (session == null || (river == null && city == null))
        {
            return;
        }

        string id = river != null ? river.Id : city!.Id;
        string name = river != null ? river.Name : city!.Name;
        content.Children.Add(new TextBlock { Text = river != null ? "Selected river" : "Selected city", FontWeight = FontWeight.Bold });
        nameBox = new TypedValueBox(name, "Name", text => Rename(id, text), UndoOrRedo);
        content.Children.Add(nameBox.Box);
        if (river != null)
        {
            AddRiverSettings(river);
            Button shape = new Button { Content = "Edit shape (move its nodes)" };
            ToolTip.SetTip(shape, "Shows the river's nodes in the Edit shape tool. To move the whole river, drag its square handle on the map.");
            shape.Click += (sender, e) => EditShapeAsked?.Invoke(this, id);
            content.Children.Add(shape);
        }
        else
        {
            content.Children.Add(new TextBlock
            {
                Text = "Its values and groups are under \"Selected provinces and cities\" in the attribute panel.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
            });
        }

        Button delete = new Button { Content = river != null ? "Delete river" : "Delete city" };
        delete.Click += (sender, e) => session?.DeleteSelectedFeature();
        content.Children.Add(delete);
        content.Children.Add(new Separator { Margin = new Thickness(0, 6) });
    }

    private void AddRiverSettings(River river)
    {
        RiverEffects effects = river.Effects;
        content.Children.Add(MakeCheck("Magnet: pen lines near it follow it", effects.Magnet, (now, on) => now with { Magnet = on }));
        content.Children.Add(MakeCheck("Split: it cuts the provinces it crosses", effects.Split, (now, on) => now with { Split = on }));
        content.Children.Add(MakeCheck("Water channel (fjord)", effects.Channel, (now, on) => now with { Channel = on }));
        content.Children.Add(new TextBlock { Text = "Channel width (map units):", Opacity = 0.8 });
        widthBox = new TypedValueBox(effects.ChannelWidth.ToString("0.###", CultureInfo.InvariantCulture), "Width", SetWidth, UndoOrRedo);
        content.Children.Add(widthBox.Box);
        content.Children.Add(new TextBlock
        {
            Text = "With the water channel on, Split adds nothing: the river runs through water. "
                + "A channel end on land is pointed; an end at sea stays open.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.7,
        });
    }

    // A check box for one effect. "change" makes the new effects from the
    // river's effects AT THE TIME OF THE CLICK (another box may have changed
    // them since the panel was built) and the box's new state.
    private CheckBox MakeCheck(string text, bool isOn, Func<RiverEffects, bool, RiverEffects> change)
    {
        CheckBox box = new CheckBox { Content = text, IsChecked = isOn };
        box.Click += (sender, e) =>
        {
            River? river = session?.Features.SelectedRiver;
            CommandResult? result = river == null ? null : ChangeEffects(change(river.Effects, box.IsChecked == true));
            if (result == null || !result.WasDone)
            {
                // Refused: show the river as it really is.
                Rebuild();
            }
        };
        return box;
    }

    private string? SetWidth(string text)
    {
        River? river = session?.Features.SelectedRiver;
        string cleaned = text.Trim().Replace(',', '.');
        if (river == null || !double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out double width)
            || !(width > 0) || double.IsInfinity(width))
        {
            StatusMessage?.Invoke(this, "The width must be a number above 0, for example 12 or 12.5.");
            return null;
        }

        CommandResult? result = ChangeEffects(river.Effects with { ChannelWidth = width });
        return result != null && result.WasDone ? width.ToString("0.###", CultureInfo.InvariantCulture) : null;
    }

    private string? Rename(string featureId, string text)
    {
        CommandResult? result = Run(new RenameFeatureCommand(featureId, text));
        return result != null && result.WasDone ? text : null;
    }

    private CommandResult? Run(IFeatureCommand command)
    {
        EditingSession? current = session;
        return current == null ? null : RunGuarded(() => current.Editor.Execute(command));
    }

    // Runs one command and tells the status line what happened.
    private CommandResult? RunGuarded(Func<CommandResult> execute)
    {
        CommandResult result;
        applying = true;
        try
        {
            result = execute();
        }
        catch (Exception problem)
        {
            // A hidden fault must not close the app: the editor has put the map back.
            StatusMessage?.Invoke(this, "Not changed, because of an internal error: " + problem.Message);
            return null;
        }
        finally
        {
            applying = false;
        }

        StatusMessage?.Invoke(this, result.WasDone ? result.CommandName + ": done (Ctrl+Z to undo)." : result.CommandName + " refused: " + result.RefusalReason);
        return result;
    }

    private void UndoOrRedo(bool undo)
    {
        if (undo)
        {
            session?.Undo();
        }
        else
        {
            session?.Redo();
        }
    }
}
