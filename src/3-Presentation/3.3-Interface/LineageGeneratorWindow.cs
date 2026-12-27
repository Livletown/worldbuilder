// LineageGeneratorWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Generate family" window of the lineage generator (spec 5.2),
// opened by "Generate family..." in the Characters window for the
// selected character (the founder):
//   - on the left, the numbers (generations, children per couple,
//     lifespan...), the presets ("Medieval", "Elves", "Modern", saved, removed,
//     exported, imported: LineageNumbersPanel.cs), the spouses' lineage,
//     the families of the map to marry into, the name list ("Names from") and the seed;
//   - on the right, the PREVIEW: the generated family as an indented tree,
//     with a lock box on each person (LineageGeneratorWindowPreview.cs);
//   - "Generate" makes the family of the seed in the box (the same seed,
//     numbers, founder's birth and name lists remake the same family, as
//     long as nobody is locked), "Try again" draws a new seed; both keep
//     the locked people and redraw the rest. Locked people come from an
//     earlier try, so a family with locked people cannot be remade from
//     its seed alone: the summary says so;
//   - "Keep" adds everything as ONE undo step (AddFamilyCommand), "Cancel"
//     adds nothing.
//
// WHY NOTHING IS ADDED BEFORE "KEEP": the spec asks for a preview first;
// the family lives only in this window until then (GeneratedFamily).
//
// WHY BUILT IN CODE (no .axaml file): a few boxes and a list, like the
// other windows of characters.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Generate family window (see the file header).</summary>
public sealed partial class LineageGeneratorWindow : Window
{
    private readonly EditingSession session;
    private readonly Character founder;
    private readonly Action<string> status;
    private readonly TextBox seedBox = new TextBox { PlaceholderText = "Seed", Width = 150 };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly HashSet<string> locked = new HashSet<string>();
    private GeneratedFamily? family;
    private bool kept;

    private LineageGeneratorWindow(EditingSession session, Character founder, Action<string> status)
    {
        this.session = session;
        this.founder = founder;
        this.status = status;
        numbers = new LineageNumbersPanel(session, message => statusText.Text = message);
        Title = "Generate a family: descendants of " + founder.ShownName;
        Width = 1080;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = MakeLayout();
    }

    /// <summary>The family shown in the preview, or null before the first one.</summary>
    internal GeneratedFamily? Family
    {
        get { return family; }
    }

    /// <summary>The slots kept by the next try: the ones the user locked, with their forebears (see GeneratedFamily.Expand).</summary>
    internal IReadOnlyCollection<string> Locked
    {
        get { return GeneratedFamily.Expand(locked); }
    }

    /// <summary>Opens the window for a founder, shows a first family, and waits until it is closed.</summary>
    /// <param name="owner">The window it belongs to (the Characters window).</param>
    /// <param name="session">The open map's editing session (characters, name lists, presets).</param>
    /// <param name="founderId">The founder's ID.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed; true when a family was kept.</returns>
    public static async Task<bool> ShowAsync(Window owner, EditingSession session, string founderId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(status);
        Character? founder = session.Editor.Characters.Find(founderId);
        if (founder == null)
        {
            return false;
        }

        LineageGeneratorWindow window = new LineageGeneratorWindow(session, founder, status);
        window.TryAgain();
        if (session.Presets.LoadProblem != null)
        {
            window.statusText.Text = session.Presets.LoadProblem;  // the presets file was damaged: say so once
        }

        await ToolWindows.AskAsync(window, owner);
        return window.kept;
    }

    /// <summary>"Try again": a new seed; the locked people are kept, the rest is drawn again.</summary>
    /// <returns>The message shown in the window.</returns>
    internal string TryAgain()
    {
        // Only the seed is drawn with .NET's Random: it may be any number.
        // The family itself comes from SeededRandom, so the seed shown
        // remakes it on any computer.
        return Generate(Random.Shared.NextInt64(1, 1_000_000_000));
    }

    /// <summary>"Generate": the family of the seed typed in the box (a new seed when the box is empty).</summary>
    /// <returns>The message shown in the window.</returns>
    internal string GenerateFromSeedBox()
    {
        string typed = (seedBox.Text ?? "").Trim();
        if (typed.Length == 0)
        {
            return TryAgain();
        }

        if (!long.TryParse(typed, NumberStyles.Integer, CultureInfo.InvariantCulture, out long seed))
        {
            statusText.Text = "The seed must be a whole number, for example 1234.";
            return statusText.Text;
        }

        return Generate(seed);
    }

    /// <summary>"Keep": adds the family shown as one undo step and closes the window.</summary>
    /// <returns>The message shown (in the window when refused, in the main window when done).</returns>
    internal string Keep()
    {
        if (family == null || family.Marriages.Count + family.People.Count == 0)
        {
            statusText.Text = "There is nobody to add: change the numbers and try again.";
            return statusText.Text;
        }

        AddFamilyCommand command = new AddFamilyCommand(family.People, family.Marriages);
        CommandResult result = session.Editor.Execute(command);
        string message = result.WasDone
            ? "Generate family: " + family.People.Count + " people added"
                + (family.Joined.Count == 0 ? "" : ", " + CountWords.Of(family.Joined.Count, "marriage") + " with existing families") + " (Ctrl+Z to undo)."
            : "Generate family: " + result.RefusalReason;
        status(message);
        statusText.Text = message;
        if (result.WasDone)
        {
            kept = true;
            Close();
        }

        return message;
    }

    // Makes a family with a seed and the numbers in the boxes, keeping the locked people.
    private string Generate(long seed)
    {
        LineageSettings? settings = numbers.ReadSettings(out string? problem);
        double? birth = settings == null ? null : ReadFounderBirth(out problem);
        int? share = birth == null ? null : ReadFamiliesPercent(out problem);
        if (settings == null || birth == null || share == null)
        {
            statusText.Text = problem ?? "";
            return statusText.Text;
        }

        ShowUnmarried(settings);  // LineageGeneratorWindowFamilies.cs
        MapEditor editor = session.Editor;
        double shown = CharactersWindow.ShownNumber(editor) ?? 0;
        LineageRequest request = new LineageRequest(editor.Characters, founder.Id, settings, seed, session.Names.Library)
        {
            FounderBirthIfUnknown = birth.Value,
            ShownNumber = shown,
            SpouseLineageId = SpouseLineageId(),
            FamilyIds = TickedFamilies(),
            FamiliesPercent = share.Value,
            AvoidedKinship = kinship.AvoidedKinship,
            PickedList = session.Names.PickedList,
            Previous = family,
            Locked = new List<string>(locked),
        };
        try
        {
            family = LineageGenerator.Generate(request);
        }
        catch (ArgumentException error)
        {
            // The founder was removed, or the map's characters refuse the
            // family: say why instead of closing the app.
            statusText.Text = error.Message;
            return statusText.Text;
        }

        // A lock on someone who is not in the new family is dropped.
        locked.RemoveWhere(slot => family.InSlot(slot) == null);
        seedBox.Text = seed.ToString(CultureInfo.InvariantCulture);
        ShowPreview();  // LineageGeneratorWindowPreview.cs
        statusText.Text = family.Note;
        return family.Note.Length > 0 ? family.Note : "Seed " + seedBox.Text + ".";
    }

    // The numbers on the left, the preview on the right, the buttons at the bottom.
    private Control MakeLayout()
    {
        Button generate = new Button { Content = "Generate" };
        ToolTip.SetTip(generate, "Make the family of the seed in the box: the same seed and numbers make the same family (when nobody is locked).");
        generate.Click += (sender, e) => GenerateFromSeedBox();
        Button again = new Button { Content = "Try again" };
        ToolTip.SetTip(again, "A new seed: the locked people stay, the others are drawn again.");
        again.Click += (sender, e) => TryAgain();
        StackPanel seedLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        seedBox.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                e.Handled = true;  // Enter in the seed box generates; it never keeps
                GenerateFromSeedBox();
            }
        };
        seedLine.Children.Add(InfoButton.Beside(new TextBlock { Text = "Seed", VerticalAlignment = VerticalAlignment.Center }, "The same seed with the same settings gives the same family again, unless the map's characters changed."));
        seedLine.Children.Add(seedBox);
        seedLine.Children.Add(generate);
        seedLine.Children.Add(again);

        StackPanel left = new StackPanel { Spacing = 6, Width = 400 };
        left.Children.Add(MakeSettingsArea());  // LineageGeneratorWindowSettings.cs
        left.Children.Add(seedLine);

        Button keep = new Button { Content = "Keep" };  // not the Enter button: adding a family must be a click
        ToolTip.SetTip(keep, "Add these people to the map, as one step (Ctrl+Z takes them all away).");
        keep.Click += (sender, e) => Keep();
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(keep);
        buttons.Children.Add(cancel);
        DockPanel bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(buttons, Dock.Right);
        bottom.Children.Add(buttons);
        bottom.Children.Add(statusText);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        content.Children.Add(bottom);
        ScrollViewer settingsScroll = new ScrollViewer { Content = left, Margin = new Thickness(0, 0, 12, 0) };
        DockPanel.SetDock(settingsScroll, Dock.Left);
        content.Children.Add(settingsScroll);
        content.Children.Add(MakePreviewArea());  // LineageGeneratorWindowPreview.cs
        return content;
    }
}
