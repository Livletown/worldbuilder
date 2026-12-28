// MainWindow.axaml.cs (subset 3.3 Interface)
//
// WHAT: the code behind MainWindow.axaml. It connects the parts of the
// window (each has its own file, MainWindow....cs), builds the demo map once the window is open, writes the name of the
// province under the cursor in the status line, and answers the toolbar
// buttons and keyboard shortcuts (the second half, MainWindowToolbar.cs).
// The editing itself is wired in EditingSession.cs.
//
// The version is in Help > About and in the settings window. WHY: friends
// can check that they all run the same release. The demo map is built
// on a background thread (Task.Run) so the window appears at once instead of
// freezing while the world is made.

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// The app's main window: menus, bars, the map and the panels round it.
/// </summary>
public sealed partial class MainWindow : Window
{
    private EditingSession? session;

    private string? startupFile;
    private bool started;

    /// <summary>A window without file services (Open and Save are off): used by tests.</summary>
    public MainWindow()
        : this(null, null)
    {
    }

    /// <summary>
    /// Builds the window from MainWindow.axaml and connects its parts.
    /// </summary>
    /// <param name="files">Opening, saving and autosaving maps, or null to switch them off.</param>
    /// <param name="startupFile">A map file to open at start, or null for the demo map.</param>
    /// <param name="exporter">Making SVG and PNG pictures (step 11), or null to switch Export off.</param>
    /// <param name="nameLists">Where the name lists of this computer are kept (format 1.17), or null to keep them in memory only.</param>
    /// <param name="lineagePresets">Where the lineage generator's presets are kept, or null to keep them in memory only.</param>
    /// <param name="preferences">The app's settings (theme, shortcuts...), or null to keep them in memory only.</param>
    /// <param name="music">The ambient music player, or null for a window without music.</param>
    /// <param name="updates">Finds and installs new versions of the app, or null for a window that never looks.</param>
    public MainWindow(IMapFiles? files, string? startupFile, IMapExport? exporter = null, INameListStore? nameLists = null,
        ILineagePresetStore? lineagePresets = null, PreferenceKeeper? preferences = null, MusicPlayer? music = null,
        IAppUpdates? updates = null)
    {
        names = new NameListKeeper(nameLists);
        presets = new LineagePresetKeeper(lineagePresets);
        this.preferences = preferences ?? new PreferenceKeeper();
        this.files = files;
        this.exporter = exporter;
        this.startupFile = startupFile;
        AskToSaveChanges = AskToSaveChangesWithDialogAsync;
        AskToRecover = AskToRecoverWithDialogAsync;
        InitializeComponent();
        autosaveTimer.Tick += (sender, e) => AutosaveNow();
        Closing += OnClosing;
        PropertyChanged += OnWindowPropertyChanged;  // MainWindowMenu.cs
        ConnectMusic(music);  // MainWindowSettings.cs
        MapArea.HoveredProvinceChanged += OnHoveredProvinceChanged;
        OpacitySlider.PropertyChanged += OnOpacityChanged;
        FillStyleBox();
        FillSplitRow();
        FillIslandControls();
        ListenToShowImageBox();
        ListenToPaintOptions();
        FillToolsMenu();
        FillToolbox();
        AttributesPart.Content = AttributeSidePanel.ListPart;  // the tab "Attributes" shows the panel's list
        ConnectDisplayTab();  // MainWindowLook.cs
        ConnectCommands();  // the shortcuts, MainWindowCommands.cs
        ConnectPreferences();  // MainWindowSettings.cs
        ConnectUpdates(updates);  // MainWindowUpdates.cs
        ConnectStatePanelButtons();  // MainWindowStatePanel.cs
        ShowToolControls(ToolChoice.Pan);
        KeyDown += OnKeyDown;
        Opened += OnOpened;
        UpdateButtons();
    }

    /// <summary>The map being edited, or null while the demo map is being prepared.</summary>
    public EditingSession? Session
    {
        get { return session; }
    }

    /// <summary>
    /// A task that finishes once start-up is over: the demo map (or the file
    /// given at start) is shown and a recovery offer answered (used by tests).
    /// </summary>
    public Task DemoMapShown { get; private set; } = Task.CompletedTask;

    private void OnOpened(object? sender, EventArgs e)
    {
        started = true;
        DemoMapShown = StartUpAsync(startupFile);
        MusicButtons.Player?.Start();
        LookForUpdatesAtStart();  // MainWindowUpdates.cs
    }

    private async Task ShowDemoMapAsync()
    {
        try
        {
            MapEditor world = await Task.Run(ExampleWorld.Build);

            // After "await", we are back on the window's thread, the only one
            // allowed to change what is on screen.
            StartSession(world, null);
            session!.ImportFlag(ExampleWorld.Flag.ToArray(), ".svg");
            session.Editor.ShowDate(ExampleWorld.BestDateId);
            ShowMapModeAt(MapModeList.PositionOf(modes, ExampleWorld.StatesId, null));
            StatusText.Text = "Demo map";
        }
        catch (Exception problem)
        {
            // Never leave "Preparing..." on screen forever: say what went wrong.
            StatusText.Text = "The demo map could not be shown: " + problem.Message;
        }
    }

    private void OnHoveredProvinceChanged(object? sender, string? provinceId)
    {
        if (MapArea.Map == null)
        {
            return;
        }

        if (provinceId == null)
        {
            StatusText.Text = "";
            return;
        }

        // Provinces drawn by hand have no name until one is typed in the side panel.
        string name = MapArea.Map.GetProvince(provinceId).Name;
        StatusText.Text = (name.Length > 0 ? name : "Province without a name") + DescribeShownValue(provinceId)
            + DescribeReferenceValue(provinceId);  // the second map mode, MainWindowReferenceMode.cs
    }

    /// <summary>
    /// Returns the app version as text, for example "0.0.1".
    /// </summary>
    /// <returns>The version of the program that was started, or "unknown".</returns>
    /// <example><c>DescribeVersion()</c> returns <c>"0.0.1"</c> for the first release.</example>
    internal static string DescribeVersion()
    {
        // The "entry assembly" is the program that was launched (Worldbuilder.exe).
        // If there is none (some tools load the library directly), we fall back
        // to this library. All projects share one version number, set in
        // Directory.Build.props, so both give the same answer.
        Assembly assembly = Assembly.GetEntryAssembly() ?? typeof(MainWindow).Assembly;

        // InformationalVersion is the <Version> from Directory.Build.props,
        // possibly followed by "+<git commit>"; we keep only the part before "+".
        string? informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (string.IsNullOrEmpty(informational))
        {
            return "unknown";
        }

        int plusIndex = informational.IndexOf('+');
        return plusIndex >= 0 ? informational.Substring(0, plusIndex) : informational;
    }
}
