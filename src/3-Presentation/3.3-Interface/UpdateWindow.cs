// UpdateWindow.cs (subset 3.3 Interface)
//
// WHAT: Help > "Check for updates..." and the button "Version ... available"
// of the menu bar: says whether there is a newer version and what it
// changes, and updates the app in one click. What it shows follows AppUpdateDesk.cs.
//
// WHY A WINDOW BESIDE THE MAP: the download takes a while; one can go on
// drawing. The app must never close itself in the middle of other work: at
// the end of the download it goes on by itself only if this window is still in
// front, else it waits for a click on "Install". Closing the window stops the download.

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Shows and drives an update of the app (see the file header).</summary>
public sealed class UpdateWindow : Window
{
    private readonly AppUpdateDesk desk;
    private readonly PreferenceKeeper preferences;
    private readonly TextBlock title = new TextBlock { Classes = { "title" }, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock words = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock problem = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
    private readonly StackPanel newsList = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 14, 0) };  // the margin leaves room for the scroll bar
    private readonly ScrollViewer newsArea;
    private readonly ProgressBar bar = new ProgressBar { Minimum = 0, Maximum = 1, Height = 8 };
    private readonly Button updateButton = new Button { Content = "Update now" };
    private readonly Button installButton = new Button { Content = "Install" };
    private readonly Button pageButton = new Button { Content = "Open the download page" };
    private readonly Button againButton = new Button { Content = "Look again" };
    private readonly Button skipButton = new Button { Content = "Skip this version" };
    private readonly Button cancelButton = new Button { Content = "Cancel" };

    private AppUpdate? newsShown;

    private UpdateWindow(AppUpdateDesk desk, PreferenceKeeper preferences, Action install)
    {
        this.desk = desk;
        this.preferences = preferences;
        IsInFront = () => IsActive;
        Title = "Updates";
        Width = 500;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        updateButton.Click += async (sender, e) =>
        {
            await desk.DownloadAsync();
            if (desk.Step == UpdateStep.Ready && IsInFront())
            {
                install();  // one click goes to the end: MainWindowUpdates.cs
            }
        };
        installButton.Click += (sender, e) => install();
        pageButton.Click += (sender, e) => OpenPage();
        againButton.Click += async (sender, e) => await desk.LookAsync();
        skipButton.Click += (sender, e) => Skip();
        cancelButton.Click += (sender, e) => desk.CancelDownload();

        WrapPanel buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        foreach (Button button in new[] { skipButton, cancelButton, againButton, pageButton, installButton, updateButton })
        {
            button.Margin = new Thickness(8, 0, 0, 0);
            buttons.Children.Add(button);
        }

        // Focusable: Tab reaches the list, and the arrow keys then scroll it.
        newsArea = new ScrollViewer { Content = newsList, MaxHeight = 300, Focusable = true };
        StackPanel content = new StackPanel { Margin = new Thickness(20), Spacing = 14 };
        content.Children.Add(title);
        content.Children.Add(words);
        content.Children.Add(newsArea);
        content.Children.Add(bar);
        content.Children.Add(problem);
        content.Children.Add(buttons);
        Content = content;

        desk.Changed += OnDeskChanged;
        Closed += (sender, e) =>
        {
            desk.Changed -= OnDeskChanged;
            desk.CancelDownload();
        };
        ShowStep();
    }

    /// <summary>Says whether this window is the one in use (tests replace it: their windows are never sent back).</summary>
    public Func<bool> IsInFront { get; set; }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="desk">The update.</param>
    /// <param name="preferences">Where "Skip this version" is kept.</param>
    /// <param name="install">Saves the map, starts the installer and closes the app.</param>
    /// <returns>The window.</returns>
    public static UpdateWindow Show(Window main, AppUpdateDesk desk, PreferenceKeeper preferences, Action install)
    {
        ArgumentNullException.ThrowIfNull(desk);
        ArgumentNullException.ThrowIfNull(preferences);
        ArgumentNullException.ThrowIfNull(install);
        UpdateWindow? window = ToolWindows.FindOpen<UpdateWindow>(main, w => true);
        if (window == null)
        {
            window = new UpdateWindow(desk, preferences, install);
            _ = ToolWindows.ShowBeside(window, main);  // not awaited: the main window goes on
        }

        window.Activate();
        return window;
    }

    /// <summary>A file size in words. Example: 57671680 gives "55 MB".</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>Whole megabytes, at least 1.</returns>
    public static string DescribeSize(long bytes)
    {
        long megabytes = Math.Max(1, (long)Math.Round(bytes / (1024.0 * 1024.0)));
        return megabytes.ToString(CultureInfo.InvariantCulture) + " MB";
    }

    private void OnDeskChanged(object? sender, EventArgs e)
    {
        ShowStep();
    }

    private void ShowStep()
    {
        UpdateStep step = desk.Step;
        AppUpdate? update = desk.Update;
        bool installable = update?.File != null;
        string running = MainWindow.DescribeVersion();

        title.Text = step switch
        {
            UpdateStep.NotAsked => "Updates",
            UpdateStep.Looking => "Looking for a new version...",
            UpdateStep.UpToDate => "You have the newest version",
            UpdateStep.Downloading => "Downloading version " + update?.Version,
            _ => "Version " + update?.Version + " is available",
        };
        words.Text = step switch
        {
            UpdateStep.Found when installable => "You have version " + running + ". The update is a download of " + DescribeSize(update!.File!.Size)
                + ". The app then closes, installs it and opens your map again. You are asked first if the map has unsaved changes.",
            UpdateStep.Found => "You have version " + running + ". This copy of the app cannot replace itself: download the new one from its page.",
            UpdateStep.Downloading => "You can go on working: the update then waits for you. If this window stays in front, the app closes and updates at the end. Closing this window stops the download.",
            UpdateStep.Ready => "It is downloaded. The app closes, installs it and opens your map again.",
            _ => "You have version " + running + ".",
        };
        problem.Text = desk.Problem;
        problem.IsVisible = desk.Problem != null;
        bar.IsVisible = step == UpdateStep.Downloading;
        bar.Value = desk.Progress;

        ShowNews(update);

        updateButton.IsVisible = step == UpdateStep.Found && installable;
        installButton.IsVisible = step == UpdateStep.Ready;

        // Also after a failed download: a way out that does not depend on this app.
        pageButton.IsVisible = step == UpdateStep.Found && (!installable || desk.Problem != null);
        againButton.IsVisible = step == UpdateStep.NotAsked || step == UpdateStep.UpToDate;
        skipButton.IsVisible = step == UpdateStep.Found && preferences.Current.SkippedVersion != update?.Version;
        cancelButton.IsVisible = step == UpdateStep.Downloading;
    }

    // What changes, under the title of each version. Made once: the progress
    // of a download calls ShowStep a hundred times, which must not scroll the list back.
    private void ShowNews(AppUpdate? update)
    {
        newsArea.IsVisible = update != null && update.News.Count > 0;
        if (update == newsShown)
        {
            return;
        }

        newsShown = update;
        newsList.Children.Clear();
        foreach (VersionNews version in update?.News ?? Array.Empty<VersionNews>())
        {
            newsList.Children.Add(new TextBlock { Text = "New in " + version.Version, Classes = { "heading" } });
            foreach (string change in version.Changes)
            {
                Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("16,*") };
                TextBlock sentence = new TextBlock { Text = change, TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(sentence, 1);
                line.Children.Add(new TextBlock { Text = "\u2022" });  // a round dot
                line.Children.Add(sentence);
                newsList.Children.Add(line);
            }
        }
    }

    // No more notice for this version; the next one is announced again.
    private void Skip()
    {
        string? version = desk.Update?.Version;
        if (version != null)
        {
            preferences.Change(now => now with { SkippedVersion = version });
        }

        Close();
    }

    private void OpenPage()
    {
        if (desk.Update != null)
        {
            _ = Launcher.LaunchUriAsync(new Uri(desk.Update.PageAddress));
        }
    }
}
