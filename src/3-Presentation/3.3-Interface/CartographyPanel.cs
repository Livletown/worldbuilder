// CartographyPanel.cs
//
// WHAT: the panel of the Cartography tool, on the right of the map while the
// tool is in use. Top: what the mouse does (stamp, brush, fill...). Middle:
// the settings of that action only. Bottom: how the whole layer looks.
//
// THE PARTS: CartographyPanelDraw.cs (symbols, lines, pen, size),
// CartographyPanelStyles.cs (the styles of symbols, the user's own pictures),
// CartographyPanelText.cs (texts), CartographyPanelSelected.cs (what is
// selected), CartographyPanelSheet.cs (paper, sea, frame...).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The settings of the Cartography tool and of its layer (see the file header).</summary>
public sealed partial class CartographyPanel : UserControl
{
    private readonly Dictionary<CartographyAction, RadioButton> actionButtons = new Dictionary<CartographyAction, RadioButton>();
    private readonly InkPainter ink = new InkPainter();
    private readonly TextBlock hint = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap };
    private EditingSession? session;
    private bool filling;
    private CartographyAction pickedAction = CartographyAction.Stamp;

    /// <summary>Creates the panel; it is empty until <see cref="Connect"/>.</summary>
    public CartographyPanel()
    {
        ink.Use(new InkPalette(CartographyLook.Default));
        StackPanel lines = new StackPanel { Spacing = 10, Margin = new Thickness(10) };
        lines.Children.Add(MakeActions());
        lines.Children.Add(MakeDecorate());
        lines.Children.Add(hint);
        lines.Children.Add(MakeDrawPart());
        lines.Children.Add(MakeTextPart());
        lines.Children.Add(MakeSelectedPart());
        lines.Children.Add(MakeSheetPart());
        Content = new ScrollViewer { Content = lines, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty)
        {
            FillSheet();  // nothing was filled in while it was hidden
        }
    }

    private CartographyTool? Tool
    {
        get { return session?.Cartographer; }
    }

    /// <summary>Shows the settings of a session's tool and layer.</summary>
    /// <param name="shown">The session.</param>
    public void Connect(EditingSession shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        session = shown;
        shown.Cartographer.SelectionChanged += (sender, e) => ShowAction();
        shown.CartographyShown += (sender, e) =>
        {
            FillSheet();
            RefreshOwnTiles();
        };
        ForgetOwnPictures();
        shown.Editor.AttributesChanged += (sender, e) => FillSheet();
        GiveOptions();
        ShowAction();
        FillSheet();
    }

    /// <summary>Chooses what the mouse does.</summary>
    /// <param name="action">The action.</param>
    public void Pick(CartographyAction action)
    {
        actionButtons[action].IsChecked = true;
    }

    private Control MakeActions()
    {
        // Two rows of four; "Stamp" and its neighbours draw, the last two correct.
        UniformGrid row = new UniformGrid { Columns = 4 };
        (CartographyAction Action, string Name, string Tip)[] actions =
        {
            (CartographyAction.Stamp, "Stamp", "One symbol per click"),
            (CartographyAction.Brush, "Brush", "Drag to spread symbols"),
            (CartographyAction.Fill, "Fill", "Click a province to cover it"),
            (CartographyAction.Line, "Line", "Drag to draw a road, a wall..."),
            (CartographyAction.Pen, "Pen", "Drag to draw anything"),
            (CartographyAction.Text, "Text", "Click to write"),
            (CartographyAction.Select, "Select", "Click or drag round drawings"),
            (CartographyAction.Erase, "Erase", "Drag over drawings"),
        };
        foreach ((CartographyAction action, string name, string tip) in actions)
        {
            RadioButton button = PressedButton(name, "CartographyActions", tip, action == CartographyAction.Stamp);
            button.IsCheckedChanged += (sender, e) =>
            {
                if (button.IsChecked == true)
                {
                    // Shown first: the boxes may describe a selected text, and
                    // must hold the tool's own settings again before they are read.
                    pickedAction = action;
                    ShowAction();
                    GiveOptions();
                }
            };
            actionButtons.Add(action, button);
            row.Children.Add(button);
        }

        return row;
    }

    // A radio button that looks like a button: one of its group is always pressed.
    private static RadioButton PressedButton(string name, string group, string tip, bool pressed)
    {
        RadioButton button = new RadioButton
        {
            Content = name,
            GroupName = group,
            Theme = Application.Current?.FindResource(typeof(ToggleButton)) as Avalonia.Styling.ControlTheme,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(2, 5),
            Margin = new Thickness(1),
            IsChecked = pressed,
        };
        ToolTip.SetTip(button, tip);
        return button;
    }

    // Two buttons that draw all over the map at once.
    private Control MakeDecorate()
    {
        Button land = new Button { Content = "Land" };
        land.Click += (sender, e) => Tool?.DecorateLand();
        ToolTip.SetTip(land, "Mountains, hills and woods");
        Button sea = new Button { Content = "Sea" };
        sea.Click += (sender, e) => Tool?.DecorateSea();
        ToolTip.SetTip(sea, "Compass, ships and monsters");
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(new TextBlock { Text = "Decorate all", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(land);
        row.Children.Add(sea);
        row.Children.Add(new InfoButton("Draws at random in the free places of the whole map. What is already drawn stays. If you do not like the result, undo (Ctrl+Z) and click again."));
        return row;
    }

    // Writes the panel's settings into the tool.
    private void GiveOptions()
    {
        if (Tool == null)
        {
            return;
        }

        CartographyOptions options = Tool.Options;
        options.Action = pickedAction;
        GiveDrawOptions(options);
        GiveTextOptions(options);
        Tool.OptionsChanged();
    }

    // Shows the parts the picked action uses, and hides the others.
    private void ShowAction()
    {
        IReadOnlyList<Drawing> selected = Tool?.Selected() ?? Array.Empty<Drawing>();
        ShowDrawPart(pickedAction);
        ShowTextPart(pickedAction, selected);
        ShowSelectedPart(pickedAction, selected);
        hint.Text = pickedAction == CartographyAction.Select && selected.Count == 0 ? "Nothing selected." : "";
        hint.IsVisible = hint.Text.Length > 0;
    }

    private static TextBlock Title(string words)
    {
        return new TextBlock { Text = words, FontWeight = FontWeight.SemiBold };
    }

    private static string AsPercent(double value)
    {
        return Math.Round(value * 100) + " %";
    }
}
