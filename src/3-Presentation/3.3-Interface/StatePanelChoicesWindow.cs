// StatePanelChoicesWindow.cs (subset 3.3 Interface)
//
// WHAT: the small window opened by the state panel's "⚙" button: which
// attributes the panel lists. Two lists of tick boxes:
//   About the state:   [x] Political system   [ ] Levy   [x] Motto
//   About its rulers:  [x] Faith              [ ] Epithet
// Each tick changes the map's look at once (MapLook.StatePanelAttributes,
// format 1.21), so the panel behind the window changes while the user
// ticks; "Close" only closes. The ticks are saved with the map (the
// project owner's choice, 7 December 2026).
//
// WHY HIDDEN ATTRIBUTES ARE LISTED TOO: hiding an attribute keeps it out of
// the map mode list (format 1.11), but the user may still want to read it
// in the panel; "(hidden)" is written after its name.
//
// LIMIT: the lists are made when the window opens; an attribute created or
// removed while it is open appears or goes when it is opened again.
//
// Built in code (no .axaml file) because it is only two lists of boxes.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses the attributes listed by the state panel (see the file header).</summary>
public sealed class StatePanelChoicesWindow : Window
{
    private readonly List<CheckBox> boxes = new List<CheckBox>();

    /// <summary>Makes the window (internal so tests can make it without showing it).</summary>
    /// <param name="book">The book of characters (its state and character attributes are listed).</param>
    /// <param name="look">The map's look now (which boxes start ticked).</param>
    /// <param name="tick">Called with an attribute's ID and true or false each time a box changes.</param>
    internal StatePanelChoicesWindow(CharacterBook book, MapLook look, Action<string, bool> tick)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(tick);
        Title = "What the state panel shows";
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        StackPanel content = new StackPanel { Margin = new Thickness(20), Spacing = 6, MinWidth = 320, MaxWidth = 480 };
        content.Children.Add(new TextBlock
        {
            Text = "Tick the attributes to show in the state panel. They are saved with the map.",
            TextWrapping = TextWrapping.Wrap,
        });
        AddList(content, "About the state", book.StateAttributes, look, tick,
            "This map has no state attributes yet (States window, Attributes part).");
        AddList(content, "About its rulers", book.CharacterAttributes, look, tick,
            "This map has no character attributes yet (Characters window, Attributes part).");
        Button close = new Button { Content = "Close", IsDefault = true, IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        close.Click += (sender, e) => Close();
        content.Children.Add(close);
        Content = new ScrollViewer { Content = content, MaxHeight = 640 };
    }

    /// <summary>The tick boxes, state attributes first (for tests).</summary>
    internal IReadOnlyList<CheckBox> Boxes
    {
        get { return boxes; }
    }

    /// <summary>Shows the window over the main window (not waiting: the panel changes while it is open).</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="book">The book of characters.</param>
    /// <param name="look">The map's look now.</param>
    /// <param name="tick">Called with an attribute's ID and true or false each time a box changes.</param>
    /// <returns>The window.</returns>
    public static StatePanelChoicesWindow Open(Window owner, CharacterBook book, MapLook look, Action<string, bool> tick)
    {
        ArgumentNullException.ThrowIfNull(owner);
        StatePanelChoicesWindow window = new StatePanelChoicesWindow(book, look, tick);
        window.Show(owner);
        return window;
    }

    // A heading, then one box per attribute (or a line saying there is none).
    private void AddList(StackPanel content, string heading, IReadOnlyList<AttributeDefinition> attributes, MapLook look,
        Action<string, bool> tick, string noneText)
    {
        content.Children.Add(new TextBlock { Text = heading, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        if (attributes.Count == 0)
        {
            content.Children.Add(new TextBlock { Text = noneText, Opacity = 0.7, TextWrapping = TextWrapping.Wrap });
            return;
        }

        foreach (AttributeDefinition attribute in attributes)
        {
            string id = attribute.Id;
            string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
            CheckBox box = new CheckBox
            {
                Content = attribute.Hidden ? name + " (hidden)" : name,
                IsChecked = look.ShowsInStatePanel(id),
            };
            box.IsCheckedChanged += (sender, e) => tick(id, box.IsChecked == true);
            boxes.Add(box);
            content.Children.Add(box);
        }
    }
}
