// MainWindowRivers.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class": one class
// written in several files): the river row of the toolbar (step 7b): the
// effects new rivers get (magnet, split provinces, water channel) and the
// channel width, and the side panel of the selected river or city.
//
// WHY: the project owner's choice (5 December 2026): each effect is the user's own
// choice. The row sets the effects of the NEXT rivers drawn; a river
// already on the map is changed in the side panel (FeaturePanel.cs).

using System;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The river row and the river or city panel of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private bool featuresConnected;

    // Called when a map is opened: the panel follows the new map, and the
    // River tool gets the row's choices.
    private void ConnectFeatures()
    {
        if (!featuresConnected)
        {
            featuresConnected = true;
            FeatureSidePanel.StatusMessage += (sender, message) => MessageText.Text = message;
            FeatureSidePanel.EditShapeAsked += OnEditRiverShapeAsked;
            RiverWidthSlider.PropertyChanged += OnRiverWidthChanged;
        }

        FeatureSidePanel.Attach(session);
        ApplyRiverChoice();
    }

    // The panel's "Edit shape" button: the Edit shape tool, with this river's nodes shown.
    private void OnEditRiverShapeAsked(object? sender, string riverId)
    {
        if (session == null)
        {
            return;
        }

        PickTool(ToolChoice.Shape);
        session.ShapeEditor.Edit(Array.Empty<string>(), Array.Empty<string>(), new[] { riverId });
        MessageText.Text = "Edit shape: drag the river's nodes; double-click the river adds a node; Delete removes selected nodes. River tool (R) to go back.";
    }

    private void OnRiverChoiceClick(object? sender, RoutedEventArgs e)
    {
        ApplyRiverChoice();
    }

    private void OnRiverWidthChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == RangeBase.ValueProperty)
        {
            ApplyRiverChoice();
        }
    }

    // Gives the row's choices to the River tool and explains them in a short hint.
    private void ApplyRiverChoice()
    {
        bool magnet = RiverMagnetCheck.IsChecked == true;
        bool split = RiverSplitCheck.IsChecked == true;
        bool channel = RiverChannelCheck.IsChecked == true;
        if (session != null)
        {
            session.Rivers.StickToBorders = RiverStickCheck.IsChecked == true;
            session.Rivers.Effects = new RiverEffects(magnet, split, channel, RiverEffects.None.ChannelWidth);
            session.Rivers.ChannelWidthPixels = RiverWidthSlider.Value;
        }

        RiverWidthSlider.IsEnabled = channel;
        if (channel)
        {
            RiverHint.Text = "Draw from out at sea into the land: the end on land is pointed, like a fjord.";
        }
        else if (split)
        {
            RiverHint.Text = "The river will cut the provinces it crosses (a split river does not stick to borders).";
        }
        else if (magnet)
        {
            RiverHint.Text = "Lines drawn with the pen near the river will follow it.";
        }
        else
        {
            RiverHint.Text = "The river is only drawn on top of the map.";
        }
    }
}
