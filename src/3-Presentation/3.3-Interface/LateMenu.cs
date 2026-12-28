// LateMenu.cs
//
// WHAT: a menu whose lines are written each time it opens, because they
// depend on what the window shows at that moment ("Add event", "Country",
// the numbers of an office).
// WHY: Avalonia (12.2.1) shows nothing in a menu that had no line at all
// before it opened: lines first added in its Opening event stay unseen, and
// only a thin upright stroke appears. So this menu always holds one line,
// replaced before anybody sees it. A test refuses menus filled in their
// Opening event anywhere else.

using System;
using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes menus filled each time they open (see the file header).</summary>
internal static class LateMenu
{
    /// <summary>Makes a menu, for the <c>Flyout</c> of a button.</summary>
    /// <param name="fill">Adds the lines to the menu, which is empty again at each opening.</param>
    /// <returns>The menu.</returns>
    public static MenuFlyout Make(Action<MenuFlyout> fill)
    {
        MenuFlyout menu = new MenuFlyout();
        menu.Items.Add(new MenuItem());  // the line that is never seen (see the file header)
        menu.Opening += (sender, e) =>
        {
            menu.Items.Clear();
            fill(menu);
        };
        return menu;
    }
}
