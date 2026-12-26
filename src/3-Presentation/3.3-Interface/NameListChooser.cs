// NameListChooser.cs (subset 3.3 Interface)
//
// WHAT: the drop-down list "Names from", shown under every name box that has
// a Generate button and in the two windows that generate families. "Automatic" lets the
// app choose the name list (a culture's list, else the lineage's, else the
// default list: NameListChoice.cs in subset 1.10); any other item makes
// Generate use that list.
//
// WHY ONE PICK FOR THE WHOLE APP: the pick is kept by the NameListKeeper, so
// it stays when another character or province is selected (naming ten people
// from one list takes one pick), and every "Names from" shown at the same
// time says the same thing.
//
// WHY IT LISTENS ONLY WHILE IT IS SHOWN: the windows make their boxes again
// at each selection, while the keeper lives as long as the app. A chooser
// that never stopped listening would never be freed from memory.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "Names from" drop-down list (see the file header).</summary>
public sealed class NameListChooser : DockPanel
{
    private const string Tip = "The name list Generate uses. Automatic: the list of the culture (or another value), else of the dynasty, else the default list. "
        + "Children may still get a parent's or grandparent's name (World > Name lists...).";

    private readonly NameListKeeper names;
    private readonly ComboBox box = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
    private bool filling;  // true while the items are refilled: the selection then is not the user's

    /// <summary>Makes the drop-down list.</summary>
    /// <param name="names">The name lists of this computer, which also keep the pick.</param>
    public NameListChooser(NameListKeeper names)
    {
        this.names = names ?? throw new ArgumentNullException(nameof(names));
        TextBlock label = new TextBlock { Text = "Names from", Opacity = 0.8, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
        SetDock(label, Dock.Left);
        Children.Add(label);
        Children.Add(box);
        ToolTip.SetTip(this, Tip);
        box.SelectionChanged += (sender, e) =>
        {
            if (!filling && box.SelectedItem != null)
            {
                this.names.Pick(NameListChoices.ListOf(box.SelectedItem));
            }
        };
        Fill();
    }

    /// <summary>The drop-down list itself (used by tests).</summary>
    internal ComboBox Box
    {
        get { return box; }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        names.Changed += OnNamesChanged;
        Fill();  // the lists may have changed while this was not shown
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        names.Changed -= OnNamesChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnNamesChanged(object? sender, EventArgs e)
    {
        Fill();
    }

    // "Automatic", then every list of this computer; the pick is selected.
    private void Fill()
    {
        filling = true;
        string picked = names.PickedList?.Name ?? "";
        List<NameListChoices.Item> items = NameListChoices.Items(names.Library.ListNames(), picked, "Automatic");
        box.ItemsSource = items;
        box.SelectedIndex = NameListChoices.IndexOf(items, picked);
        filling = false;
    }
}
