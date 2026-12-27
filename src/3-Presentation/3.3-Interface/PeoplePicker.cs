// PeoplePicker.cs (subset 3.3 Interface)
//
// WHAT: the people of the map from whom "Generate people > People" starts: one
// line for each, with "Remove", and "Add people...", which opens the common list
// of characters, where several can be chosen at once.
//
// WHY THE LIST OF IDS COMES FROM OUTSIDE: "The family around them" and "Their
// descendants" start from the same people; each has its picker on the same list.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses people of the map (see the file header).</summary>
internal sealed class PeoplePicker : StackPanel
{
    private readonly EditingSession session;
    private readonly List<string> ids;
    private readonly Func<Character, string> describe;
    private readonly string nobody;
    private readonly StackPanel lines = new StackPanel { Spacing = 2 };

    /// <summary>Creates the picker.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    /// <param name="ids">The people's IDs; the picker changes this very list.</param>
    /// <param name="describe">The words for one person.</param>
    /// <param name="nobody">What is said while there is nobody.</param>
    public PeoplePicker(EditingSession session, Window window, List<string> ids, Func<Character, string> describe, string nobody)
    {
        this.session = session;
        this.ids = ids;
        this.describe = describe;
        this.nobody = nobody;
        Spacing = 6;
        Button add = new Button { Content = "Add people..." };
        add.Click += async (sender, e) =>
        {
            ObjectLists.ObjectBrowser list = CharacterList.MakeChooser(session, person => !ids.Contains(person), several: true);
            Add(await CharacterChooserWindow.ChooseSeveralAsync(window, "Choose people", list));
        };
        Children.Add(lines);
        Children.Add(add);
        Follow();
    }

    /// <summary>Raised after people were added or removed.</summary>
    public event EventHandler? Changed;

    /// <summary>Adds people, as "Add people..." does after the choice.</summary>
    /// <param name="chosen">Their IDs; nothing happens when there are none.</param>
    public void Add(IReadOnlyList<string> chosen)
    {
        if (chosen.Count > 0)
        {
            ids.AddRange(chosen);
            Follow();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Shows the lines again; people no longer on the map are taken out.</summary>
    public void Follow()
    {
        CharacterBook book = session.Editor.Characters;
        ids.RemoveAll(id => book.Find(id) == null);
        lines.Children.Clear();
        foreach (string id in ids)
        {
            Button remove = new Button { Content = "Remove", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
            remove.Click += (sender, e) =>
            {
                ids.Remove(id);
                Follow();
                Changed?.Invoke(this, EventArgs.Empty);
            };
            DockPanel line = new DockPanel();
            DockPanel.SetDock(remove, Dock.Right);
            line.Children.Add(remove);
            line.Children.Add(new TextBlock { Text = describe(book.Find(id)!), TextWrapping = TextWrapping.Wrap, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
            lines.Children.Add(line);
        }

        if (ids.Count == 0)
        {
            lines.Children.Add(new TextBlock { Text = nobody, Opacity = 0.8, TextWrapping = TextWrapping.Wrap });
        }
    }
}
