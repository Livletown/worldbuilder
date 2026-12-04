// MainWindow.axaml.cs (subset 3.3 Interface)
//
// WHAT: the code behind MainWindow.axaml. For now it only fills in the version text.
//
// WHY: showing the version in the window is the simplest way for Alban and his
// friends to check that they all run the same release.

using System.Reflection;
using Avalonia.Controls;

namespace FantasyMap.Presentation.Interface;

/// <summary>
/// The app's main window. In step 0 it shows a welcome text and the version number.
/// </summary>
public sealed partial class MainWindow : Window
{
    /// <summary>
    /// Builds the window from MainWindow.axaml and writes the version number into it.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = "Version " + DescribeVersion();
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
