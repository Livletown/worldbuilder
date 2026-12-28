// GeneratePeopleWindow.cs (subset 3.3 Interface)
//
// WHAT: the one window that generates people (0.92.0, the project owner's
// request; it replaces "Generate families"). At the top, WHAT IT STARTS FROM:
//   - a throne: its rulers between two years, with the events the user wants;
//   - houses: a tree of dynasties the user defines, or families married at random;
//   - people: the family around them, or their descendants;
//   - two people: every way to link them.
// On the left, the choices in a few parts; the last three, "Spouses" (where husbands
// and wives come from), "Lives" (how people live) and "Names", are shared by all. On the right, the picture of what is made.
// Below, the seed, "Try again" (another seed), "Keep" (adds everything as ONE
// undo step) and "Cancel".
//
// ONE CRITERION FOR THE WHOLE WINDOW (what one starts from): the older windows
// were cut by what they made (a family, families, a holder), which overlapped.
//
// THE PICTURE FOLLOWS THE CHOICES by itself, with the same seed: the user sees at
// once what a choice changes. How: GeneratePeopleWindowRun.cs.
// Each way of generating is a "maker" (IPeopleMaker.cs).
//
// IT DOES NOT BLOCK THE MAP (ToolWindows.cs): one looks at the map while
// writing the history of a throne.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Generate people window (see the file header).</summary>
public sealed partial class GeneratePeopleWindow : Window
{
    private static readonly string[] HouseWays = { "The houses I define", "Families married at random" };
    private static readonly string[] PeopleWays = { "The family around them", "Their descendants" };

    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly GeneratorMemory memory;
    private readonly List<string> peopleIds;  // the people picked: shared by the two ways that start from people
    private readonly Dictionary<GeneratorStart, RadioButton> startButtons = new Dictionary<GeneratorStart, RadioButton>();
    private readonly ComboBox wayBox = new ComboBox { Width = 260 };
    private readonly LineageNumbersPanel numbers;
    private readonly SpousesPanel spouses;
    private readonly TextBox labelBox = new TextBox { PlaceholderText = "Title of the dynasties", Width = 200 };
    private readonly NameListChooser nameLists;
    private readonly ContentControl partsHolder = new ContentControl();
    private readonly ContentControl previewHolder = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly SectionChoice shownPart = new SectionChoice();

    // The makers used so far: going back to one finds its choices as they were left.
    private readonly Dictionary<(GeneratorStart Start, bool SecondWay), IPeopleMaker> makers = new Dictionary<(GeneratorStart Start, bool SecondWay), IPeopleMaker>();
    private IPeopleMaker maker;
    private GeneratorStart start;
    private bool filling;  // true while the app fills the boxes itself

    private GeneratePeopleWindow(EditingSession session, GeneratorStart start, IReadOnlyList<string> peopleIds, Action<string> status)
    {
        this.session = session;
        this.status = status;
        this.start = start;
        this.peopleIds = new List<string>(peopleIds);
        memory = session.Generator;
        numbers = new LineageNumbersPanel(session, message => Say(message));
        spouses = new SpousesPanel(session, this, memory.Spouses);
        spouses.Changed += (sender, e) => Restart();
        nameLists = new NameListChooser(session.Names);
        if (memory.Numbers != null)
        {
            numbers.Fill(memory.Numbers);
        }

        labelBox.Text = memory.HouseLabel;
        Title = "Generate people";
        Width = 1240;
        Height = 800;
        MinWidth = 900;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        maker = MakerNow();
        Content = MakeLayout();  // GeneratePeopleWindowLayout.cs
        ShowMaker();
        UndoKeys.Listen(this, session, status, () => maker is HousesMakerPart houses && houses.UndoDrawing(words => Say(words)));
        ToolWindows.FollowChanges(this, session.Editor, OnMapChanged);
        Closed += (sender, e) => OnClosed();
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front, on another start.</summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="start">What to start from.</param>
    /// <param name="peopleIds">The people selected, for a start from people; else empty.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed, with the ID of the first person kept, or null when nothing was kept.</returns>
    public static async Task<string?> ShowAsync(Window owner, EditingSession session, GeneratorStart start, IReadOnlyList<string> peopleIds, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(peopleIds);
        ArgumentNullException.ThrowIfNull(status);
        Window main = ToolWindows.MainOf(owner);
        CloseOpen(main, session);
        GeneratePeopleWindow opened = new GeneratePeopleWindow(session, start, peopleIds, status);
        opened.TryAgain();
        if (session.Presets.LoadProblem != null)
        {
            opened.Say(session.Presets.LoadProblem);  // the presets file was damaged: say so once
        }

        await ToolWindows.ShowBeside(opened, main);
        return opened.firstPersonKept;
    }

    // Closes the window already open: it writes down its own choices, so this comes before any new ones.
    private static void CloseOpen(Window owner, EditingSession session)
    {
        ToolWindows.FindOpen<GeneratePeopleWindow>(ToolWindows.MainOf(owner), window => window.session == session)?.Close();
    }

    /// <summary>The same, for the rulers of an office.</summary>
    /// <param name="owner">The window it is opened from.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="officeId">The office shown first, or null for the one used last.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed, with the ID of the first person kept, or null.</returns>
    public static Task<string?> ShowThroneAsync(Window owner, EditingSession session, string? officeId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(session);
        CloseOpen(owner, session);
        session.Generator.OfficeId = officeId ?? session.Generator.OfficeId;
        return ShowAsync(owner, session, GeneratorStart.Throne, new List<string>(), status);
    }

    /// <summary>The same, for houses that come from a dynasty of the map or marry into it.</summary>
    /// <param name="owner">The window it is opened from.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="dynastyId">The dynasty.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed, with the ID of the first person kept, or null.</returns>
    public static Task<string?> ShowHousesAsync(Window owner, EditingSession session, string dynastyId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(session);
        CloseOpen(owner, session);
        session.Generator.HousesAtRandom = false;
        session.Generator.Houses = HousesMakerPart.PlanWith(session, dynastyId);
        return ShowAsync(owner, session, GeneratorStart.Houses, new List<string>(), status);
    }

    /// <summary>The maker shown (for tests).</summary>
    internal IPeopleMaker Maker
    {
        get { return maker; }
    }

    /// <summary>The presets and numbers of "Lives" (for tests).</summary>
    internal LineageNumbersPanel Numbers
    {
        get { return numbers; }
    }

    /// <summary>Changes what the window starts from, as a click at the top does.</summary>
    /// <param name="next">What to start from.</param>
    internal void StartFrom(GeneratorStart next)
    {
        if (next == start)
        {
            return;
        }

        start = next;
        ChangeMaker();
    }

    /// <summary>Chooses the first or the second way of the start shown (see HouseWays and PeopleWays).</summary>
    /// <param name="second">True for the second one.</param>
    internal void ChooseWay(bool second)
    {
        if (start == GeneratorStart.Houses)
        {
            memory.HousesAtRandom = second;
        }
        else
        {
            memory.Descendants = second;
        }

        ChangeMaker();
    }

    private bool SecondWay
    {
        get { return start == GeneratorStart.Houses ? memory.HousesAtRandom : start == GeneratorStart.People && memory.Descendants; }
    }

    private void ChangeMaker()
    {
        maker = MakerNow();
        ShowMaker();
        maker.Follow();
        Restart();  // GeneratePeopleWindowRun.cs
    }

    // The maker of the start and the way chosen, made the first time it is asked for.
    private IPeopleMaker MakerNow()
    {
        (GeneratorStart Start, bool SecondWay) key = (start, SecondWay);
        if (makers.TryGetValue(key, out IPeopleMaker? known))
        {
            return known;
        }

        IPeopleMaker made = key switch
        {
            (GeneratorStart.Throne, _) => new ThroneMakerPart(session, this),
            (GeneratorStart.Houses, false) => new HousesMakerPart(session, this),
            (GeneratorStart.Houses, true) => new FamiliesMakerPart(session, this, numbers, new List<string>(), atRandom: true),
            (GeneratorStart.TwoPeople, _) => new LinkMakerPart(session, this, peopleIds),
            (_, false) => new KinMakerPart(session, this, peopleIds),
            _ => new FamiliesMakerPart(session, this, numbers, peopleIds, atRandom: false),
        };
        made.Changed += (sender, e) => Restart();
        makers.Add(key, made);
        return made;
    }

    // The map changed (here, by Ctrl+Z, or in another window).
    private void OnMapChanged()
    {
        if (ReferenceEquals(bookUsed, session.Editor.Characters) && ReferenceEquals(countriesUsed, session.Editor.Societies))
        {
            return;  // the people and the countries that vote are the same: a province was painted, for example
        }

        maker.Follow();
        spouses.Follow();
        Restart();
    }

    private void OnClosed()
    {
        StopWork();
        memory.Start = start;
        memory.Numbers = numbers.ReadSettings(out _) ?? memory.Numbers;
        memory.Spouses = spouses.Read(out _) ?? memory.Spouses;
        memory.HouseLabel = (labelBox.Text ?? "").Trim();
        foreach (IPeopleMaker used in makers.Values)
        {
            used.Remember(kept: wasKept && used == maker);
        }
    }
}
