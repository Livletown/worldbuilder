// GenerateFamiliesWindow.cs (subset 3.3 Interface)
//
// WHAT: the one window that generates people (0.70.0, the project owner's
// request; it replaces "Generate family" and "Generate families"). Opened
// from the Characters window, with the people selected there as ancestors,
// or with nobody.
//   - on the left, the choices, in four parts, one for each question:
//       Ancestors  who begins the families  (GenerateFamiliesWindowAncestors.cs)
//       Marriages  who marries whom         (GenerateFamiliesWindowMarriages.cs)
//       Lives      how people live          (LineageNumbersPanel.cs)
//       Names      what they are called     (NameListChooser.cs)
//   - on the right, the PREVIEW;
//   - below, "Generate" (the seed in the box), "Try again" (a new seed),
//     "Keep" (adds everything as ONE undo step) and "Cancel".
//
// TWO GENERATORS, ONE WINDOW: with one ancestor and no new family, the
// descendants of one couple are made (LineageGenerator), and each person can
// be locked (GenerateFamiliesWindowOne.cs). Else the families advance
// together and marry each other (FamilySetGenerator,
// GenerateFamiliesWindowSeveral.cs); there are no locks then, because each
// person is tied to the forebears of both spouses: keeping one would soon
// keep almost everyone. Seeds noted in earlier versions stay valid in both.
//
// WHY NOTHING IS ADDED BEFORE "KEEP": the families live only in this window
// until then, so any number of tries leaves the map as it is.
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

/// <summary>The Generate families window (see the file header).</summary>
public sealed partial class GenerateFamiliesWindow : Window
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly LineageNumbersPanel numbers;
    private readonly TextBox seedBox = new TextBox { PlaceholderText = "Seed", Width = 150 };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly SectionTabs parts = new SectionTabs(new SectionChoice());

    // What the preview shows: one family or several (the other is null), and
    // the dynasties its ancestors found.
    private GeneratedFamily? family;
    private FamilySet? families;
    private List<FoundedDynasty> founded = new List<FoundedDynasty>();
    private string dynastyNote = "";  // a remark about the names of these dynasties
    private string? firstFounderKept;

    private GenerateFamiliesWindow(EditingSession session, IReadOnlyList<string> startAncestors, Action<string> status)
    {
        this.session = session;
        this.status = status;
        numbers = new LineageNumbersPanel(session, message => statusText.Text = message);
        mapFamilies = new MapFamilyPicker(session.Editor.Characters);
        foreach (string id in startAncestors)
        {
            ancestorIds.Add(id);
        }

        Title = "Generate families";
        Width = 1120;
        Height = 760;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = MakeLayout();
        SuggestForAncestors();  // GenerateFamiliesWindowAncestors.cs
    }

    /// <summary>The descendants of the one ancestor in the preview, or null when it shows several families.</summary>
    internal GeneratedFamily? Family
    {
        get { return family; }
    }

    /// <summary>The several families in the preview, or null when it shows one ancestor's.</summary>
    internal FamilySet? Families
    {
        get { return families; }
    }

    /// <summary>The presets and numbers on the left (used by tests).</summary>
    internal LineageNumbersPanel Numbers
    {
        get { return numbers; }
    }

    /// <summary>Opens the window, shows first families, and waits until it is closed.</summary>
    /// <param name="owner">The window it belongs to (the Characters window).</param>
    /// <param name="session">The open map's editing session (characters, name lists, presets).</param>
    /// <param name="ancestorIds">The people of the map who each begin a family; empty to begin with new families.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed, with the ID of the first family's founder, or null when nothing was kept.</returns>
    public static async Task<string?> ShowAsync(Window owner, EditingSession session, IReadOnlyList<string> ancestorIds, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(ancestorIds);
        ArgumentNullException.ThrowIfNull(status);
        GenerateFamiliesWindow window = new GenerateFamiliesWindow(session, ancestorIds, status);
        window.TryAgain();
        if (session.Presets.LoadProblem != null)
        {
            window.statusText.Text = session.Presets.LoadProblem;  // the presets file was damaged: say so once
        }

        await ToolWindows.AskAsync(window, owner);
        return window.firstFounderKept;
    }

    /// <summary>"Try again": a new seed; locked people are kept, the rest is drawn again.</summary>
    /// <returns>The message shown in the window.</returns>
    internal string TryAgain()
    {
        // Only the seed is drawn with .NET's Random: it may be any number.
        // The people themselves come from SeededRandom, so the seed shown
        // remakes them on any computer.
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

    /// <summary>"Keep": adds what the preview shows as one undo step and closes the window.</summary>
    /// <returns>The message shown (in the window when refused, in the main window when done).</returns>
    internal string Keep()
    {
        IReadOnlyList<Character> people = family?.People ?? families?.People ?? new List<Character>();
        IReadOnlyList<Marriage> marriages = family?.Marriages ?? families?.Marriages ?? new List<Marriage>();
        int joined = family?.Joined.Count ?? families?.Joined.Count ?? 0;
        if (people.Count + marriages.Count == 0)
        {
            return Say("There is nobody to add: change the choices and try again.");
        }

        AddFamilyCommand command = new AddFamilyCommand(people, marriages, "Generate families", families?.Lineages(), founded);
        CommandResult result = session.Editor.Execute(command);
        string message = result.WasDone
            ? "Generate families: " + people.Count + " people added"
                + (joined == 0 ? "" : ", " + CountWords.Of(joined, "marriage") + " with existing families") + " (Ctrl+Z to undo)."
            : "Generate families: " + result.RefusalReason;
        status(message);
        Say(message);
        if (result.WasDone)
        {
            firstFounderKept = family?.FounderId ?? families!.Families[0].FounderId;
            Close();
        }

        return message;
    }

    // Makes the families with a seed and the choices on the left.
    private string Generate(long seed)
    {
        FamilySetRequest? request = ReadRequest(seed, out string? problem);  // GenerateFamiliesWindowMarriages.cs
        if (request == null)
        {
            return Say(problem ?? "");
        }

        mapFamilies.ShowFree(session.Editor.Characters, request.Settings.Checked().MarriageAgeMin);
        try
        {
            // Locked people already belong to the dynasties of the try before.
            bool keepDynasties = locked.Count > 0 && giveDynasty.IsChecked == true;
            List<FoundedDynasty> dynasties = keepDynasties ? founded : new List<FoundedDynasty>();
            dynastyNote = "";
            if (giveDynasty.IsChecked == true && !keepDynasties)
            {
                (_, dynasties, dynastyNote) = AncestorCouples.FoundDynasties(request);
            }

            request = request.On(FoundedDynasty.AddTo(session.Editor.Characters, dynasties));
            List<AncestorCouple> couples = AncestorCouples.Of(request.Book, ancestorIds);
            if (couples.Count == 1 && request.Families == 0)
            {
                GeneratedFamily made = LineageGenerator.Generate(OneFamilyRequest(request, couples[0].Founder.Id));  // GenerateFamiliesWindowOne.cs
                (family, families) = (made, null);
            }
            else
            {
                FamilySet made = FamilySetGenerator.Generate(request);
                (family, families) = (null, made);
            }

            founded = dynasties;
        }
        catch (ArgumentException error)
        {
            // The map's characters refuse the families: say why instead of closing the app.
            return Say(error.Message);
        }

        seedBox.Text = seed.ToString(CultureInfo.InvariantCulture);
        if (family != null)
        {
            ShowOne(family);  // GenerateFamiliesWindowOne.cs
            return Say((family.Note + " " + dynastyNote).Trim());
        }

        ShowSeveral(families!);  // GenerateFamiliesWindowSeveral.cs
        return Say((families!.Note + " " + dynastyNote).Trim());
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
        parts.Width = 420;
        parts.Margin = new Thickness(0, 0, 16, 0);
        parts.Add("Ancestors", MakeAncestorsPart());  // GenerateFamiliesWindowAncestors.cs
        parts.Add("Marriages", MakeMarriagesPart());  // GenerateFamiliesWindowMarriages.cs
        parts.Add("Lives", numbers);
        parts.Add("Names", LineageNumbersPanel.Line("Title of new dynasties", labelBox, "The word before their names, such as House."), new NameListChooser(session.Names));

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        Control bottom = MakeBottomLine();
        DockPanel.SetDock(bottom, Dock.Bottom);
        content.Children.Add(bottom);
        DockPanel leftSide = new DockPanel { Margin = new Thickness(0, 0, 12, 0) };
        Control seedLine = MakeSeedLine();
        DockPanel.SetDock(seedLine, Dock.Bottom);  // always in sight, below the boxes that scroll
        leftSide.Children.Add(seedLine);
        leftSide.Children.Add(new ScrollViewer { Content = parts });
        DockPanel.SetDock(leftSide, Dock.Left);
        content.Children.Add(leftSide);
        content.Children.Add(MakePreviewArea());  // GenerateFamiliesWindowOne.cs
        return content;
    }

    private Control MakeSeedLine()
    {
        Button generate = new Button { Content = "Generate" };
        ToolTip.SetTip(generate, "Make the families of the seed in the box.");
        generate.Click += (sender, e) => GenerateFromSeedBox();
        Button again = new Button { Content = "Try again" };
        ToolTip.SetTip(again, "A new seed: the locked people stay, the others are drawn again.");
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
        line.Children.Add(InfoButton.Beside(new TextBlock { Text = "Seed", VerticalAlignment = VerticalAlignment.Center },
            "The same seed with the same settings gives the same families again, unless somebody is locked or the map's characters changed."));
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
