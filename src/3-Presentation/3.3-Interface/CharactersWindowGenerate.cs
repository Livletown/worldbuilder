// CharactersWindowGenerate.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// button "Generate families..." under the list, which opens the window that
// makes several families marrying into each other (FamilySetWindow.cs).
//
// WHY UNDER THE LIST, not beside "Generate family..." in the details: the
// new families start from nobody, so no character has to be selected.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "Generate families..." button of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    private Button MakeFamiliesButton()
    {
        Button button = new Button { Content = "Generate families...", Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(button, "Make several new families at once, which marry into each other, with a preview before anything is added.");
        button.Click += async (sender, e) =>
        {
            SaveTypedFields();
            string? founderId = await FamilySetWindow.ShowAsync(this, session, status);
            if (founderId != null)
            {
                Refresh(founderId);
            }
        };
        return button;
    }
}
