// MainWindowSystemOpen.cs (subset 3.3 Interface)
//
// WHAT: opens a map the user double-clicked in the Finder of a Mac while the
// app is already running (or still starting).
//
// WHY ONLY MAC: Windows starts the app again with the file's path, which
// Program.cs reads. macOS starts an app once and then sends it messages, which
// Avalonia gives to App.axaml.cs.

using System;
using System.IO;
using System.Threading.Tasks;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The part of the window that opens files sent by the system.</summary>
public sealed partial class MainWindow
{
    // True while the question about unsaved changes is on screen: a second
    // double-click must not ask it twice.
    private bool openingFromSystem;

    // How many file windows (Open, Save as...) of this window are on screen.
    private int fileWindows;

    // Every file window goes through here. WHY: "Save as" saves the map shown
    // when its window closes; another map opened meanwhile by a double-click
    // would be written over the first one's file.
    private async Task<T> WhileFileWindowAsync<T>(Task<T> fileWindow)
    {
        fileWindows++;
        try
        {
            return await fileWindow;
        }
        finally
        {
            fileWindows--;
        }
    }

    /// <summary>Opens a map the system asks for, after the usual question about unsaved changes.</summary>
    /// <param name="path">The file.</param>
    /// <returns>True when the map was opened, or will be at the end of the start-up.</returns>
    public async Task<bool> OpenFromSystemAsync(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!started)
        {
            startupFile = path;  // the window is still behind the splash: it will open this file itself
            return true;
        }

        if (openingFromSystem)
        {
            return RefuseFromSystem(path);
        }

        openingFromSystem = true;
        try
        {
            await DemoMapShown;  // the start-up must not put its own map over this one
            Activate();

            // A question on screen blocks this window (ToolWindows.AskAsync); it is about the present map.
            if (!IsEnabled || fileWindows > 0)
            {
                return RefuseFromSystem(path);
            }

            return await ConfirmDropChangesAsync() && await OpenFileAsync(path);
        }
        catch (Exception problem)
        {
            // Nobody waits for this task: an error must be shown here or it is lost.
            MessageText.Text = "The map could not be opened. " + problem.Message;
            return false;
        }
        finally
        {
            openingFromSystem = false;
        }
    }

    private bool RefuseFromSystem(string path)
    {
        MessageText.Text = Path.GetFileName(path) + " was not opened: answer the open question first, then double-click it again.";
        return false;
    }
}
