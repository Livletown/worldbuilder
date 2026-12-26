// ButtonWords.cs (tests of subset 3.7 Look)
//
// WHAT: the words by which a test names a button: its text, or the name of
// its icon ("Close", "Star") when it shows only an icon.
// WHY: a test presses a button as a person would, by what is written or
// drawn on it, whichever of the two it is.

using Avalonia.Controls;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Tests.LookTests;

/// <summary>Names buttons for the tests (see the file header).</summary>
internal static class ButtonWords
{
    /// <summary>The words of a button. Example: the cross that closes a panel gives "Close".</summary>
    /// <param name="button">The button.</param>
    /// <returns>Its words, or null when it has none.</returns>
    public static string? Of(Button button)
    {
        if (button.Content is Viewbox box && box.Child is UiIcon icon)
        {
            return icon.Kind;
        }

        if (button.Content is StackPanel line)
        {
            foreach (Control part in line.Children)
            {
                if (part is TextBlock words)
                {
                    return words.Text;
                }
            }
        }

        return button.Content as string;
    }
}
