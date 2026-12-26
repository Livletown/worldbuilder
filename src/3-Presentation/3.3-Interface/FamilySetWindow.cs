// FamilySetWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Generate families" window (0.54.0, the project owner's
// request), opened by "Generate families..." under the list of the
// Characters window: several new families at once, which marry into each
// other.
//   - on the left, the choices: how many families, how tangled, which
//     relatives may not marry, culture... (FamilySetWindowOptions.cs), and
//     the presets and numbers shared with the "Generate family" window
//     (LineageNumbersPanel.cs);
//   - on the right, the PREVIEW: each family as an indented tree
//     (FamilySetWindowPreview.cs);
//   - "Generate" makes the families of the seed in the box, "Try again"
//     draws a new seed;
//   - "Keep" adds the people, marriages and lineages as ONE undo step
//     (AddFamilyCommand), "Cancel" adds nothing.
//
// WHY NO "LOCK" BOXES, unlike the "Generate family" window: there, keeping
// a person only keeps the parents above them. Here the families are tied to
// each other by marriages, so keeping one person would keep the forebears
// of both spouses, and soon almost everyone.
//
// WHY BUILT IN CODE (no .axaml file): a few boxes and a list, like the
// other windows of characters.

using System;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Generate families window (see the file header).</summary>
public sealed partial class FamilySetWindow : Window
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly LineageNumbersPanel numbers;
    private readonly TextBox seedBox = new TextBox { PlaceholderText = "Seed", Width = 150 };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private FamilySet? families;
    private string? firstFounderKept;

    private FamilySetWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        numbers = new LineageNumbersPanel(session, message => statusText.Text = message);
        Title = "Generate families that marry into each other";
        Width = 1120;
        Height = 760;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = MakeLayout();
    }

    /// <summary>The families shown in the preview, or null before the first ones.</summary>
    internal FamilySet? Families
    {
        get { return families; }
    }

    /// <summary>Opens the window, shows first families, and waits until it is closed.</summary>
    /// <param name="owner">The window it belongs to (the Characters window).</param>
    /// <param name="session">The open map's editing session (characters, name lists, presets).</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed, with the ID of the first family's founder, or null when nothing was kept.</returns>
    public static async Task<string?> ShowAsync(Window owner, EditingSession session, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(status);
        FamilySetWindow window = new FamilySetWindow(session, status);
        window.TryAgain();
        if (session.Presets.LoadProblem != null)
        {
            window.statusText.Text = session.Presets.LoadProblem;  // the presets file was damaged: say so once
        }

        await ToolWindows.AskAsync(window, owner);
        return window.firstFounderKept;
    }

    /// <summary>"Try again": new families from a new seed.</summary>
    /// <returns>The message shown in the window.</returns>
    internal string TryAgain()
    {
        // Only the seed is drawn with .NET's Random: it may be any number (see LineageGeneratorWindow.cs).
        return Generate(Random.Shared.NextInt64(1, 1_000_000_000));
    }

    /// <summary>"Generate": the families of the seed typed in the box (a new seed when the box is empty).</summary>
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
            return Say("The seed must be a whole number, for example 1234.");
        }

        return Generate(seed);
    }

    /// <summary>"Keep": adds the families shown as one undo step and closes the window.</summary>
    /// <returns>The message shown (in the window when refused, in the main window when done).</returns>
    internal string Keep()
    {
        if (families == null)
        {
            return Say("There is nobody to add: change the numbers and try again.");
        }

        AddFamilyCommand command = new AddFamilyCommand(families.People, families.Marriages, "Generate families", families.Lineages());
        CommandResult result = session.Editor.Execute(command);
        string message = result.WasDone
            ? "Generate families: " + families.People.Count + " people in " + CountWords.Of(families.Families.Count, "family") + " added (Ctrl+Z to undo)."
            : "Generate families: " + result.RefusalReason;
        status(message);
        Say(message);
        if (result.WasDone)
        {
            firstFounderKept = families.Families[0].FounderId;
            Close();
        }

        return message;
    }

    // Makes families with a seed and the choices on the left.
    private string Generate(long seed)
    {
        FamilySetRequest? request = ReadRequest(seed, out string? problem);  // FamilySetWindowOptions.cs
        if (request == null)
        {
            return Say(problem ?? "");
        }

        try
        {
            families = FamilySetGenerator.Generate(request);
        }
        catch (ArgumentException error)
        {
            // The map's characters refuse the families: say why instead of closing the app.
            return Say(error.Message);
        }

        seedBox.Text = seed.ToString(CultureInfo.InvariantCulture);
        ShowPreview(families);  // FamilySetWindowPreview.cs
        return Say(families.Note);
    }

    // Shows a message in the window and returns it (tests read it).
    private string Say(string message)
    {
        statusText.Text = message;
        return message;
    }

    // The choices on the left, the preview on the right, the buttons at the bottom.
    private Control MakeLayout()
    {
        StackPanel left = new StackPanel { Spacing = 6, Width = 420, Margin = new Thickness(0, 0, 16, 0) };
        left.Children.Add(MakeOptionsArea());  // FamilySetWindowOptions.cs
        left.Children.Add(numbers);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        Control bottom = MakeBottomLine();
        DockPanel.SetDock(bottom, Dock.Bottom);
        content.Children.Add(bottom);
        DockPanel leftSide = new DockPanel { Margin = new Thickness(0, 0, 12, 0) };
        Control seedLine = MakeSeedLine();
        DockPanel.SetDock(seedLine, Dock.Bottom);  // always in sight, below the boxes that scroll
        leftSide.Children.Add(seedLine);
        leftSide.Children.Add(new ScrollViewer { Content = left });
        DockPanel.SetDock(leftSide, Dock.Left);
        content.Children.Add(leftSide);
        content.Children.Add(MakePreviewArea());  // FamilySetWindowPreview.cs
        return content;
    }

    private Control MakeSeedLine()
    {
        Button generate = new Button { Content = "Generate" };
        ToolTip.SetTip(generate, "Make the families of the seed in the box: the same seed and choices make the same families.");
        generate.Click += (sender, e) => GenerateFromSeedBox();
        Button again = new Button { Content = "Try again" };
        ToolTip.SetTip(again, "A new seed: everyone is drawn again.");
        again.Click += (sender, e) => TryAgain();
        seedBox.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                e.Handled = true;  // Enter in the seed box generates; it never keeps
                GenerateFromSeedBox();
            }
        };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
        line.Children.Add(InfoButton.Beside(new TextBlock { Text = "Seed", VerticalAlignment = VerticalAlignment.Center }, "The same seed with the same settings gives the same family again."));
        line.Children.Add(seedBox);
        line.Children.Add(generate);
        line.Children.Add(again);
        return line;
    }

    private Control MakeBottomLine()
    {
        Button keep = new Button { Content = "Keep" };  // not the Enter button: adding families must be a click
        ToolTip.SetTip(keep, "Add these people and their dynasties to the map, as one step (Ctrl+Z takes them all away).");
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
        return bottom;
    }
}
