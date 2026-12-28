// SliderRow.cs
//
// WHAT: one line of a panel: a word, a slider, and the slider's value.
//
// WHY TWO EVENTS: while the slider moves, a setting can follow it at once
// (Changed). A change of the MAP must wait until the slider is let go
// (Settled), or one drag would leave fifty steps in the undo list.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A word, a slider and its value (see the file header).</summary>
public sealed class SliderRow : Grid
{
    private readonly Slider slider;
    private readonly TextBlock number = new TextBlock { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 6, 0) };
    private readonly Func<double, string> write;
    private bool filling;
    private bool moved;

    /// <summary>Creates the line.</summary>
    /// <param name="word">What the slider sets, in one or two words.</param>
    /// <param name="low">The lowest value.</param>
    /// <param name="high">The highest value.</param>
    /// <param name="step">The step between two values.</param>
    /// <param name="write">Writes a value, for example 0.5 as "50 %".</param>
    public SliderRow(string word, double low, double high, double step, Func<double, string> write)
    {
        this.write = write;
        ColumnDefinitions = new ColumnDefinitions("Auto,*,52");
        slider = new Slider { Margin = new Thickness(0, -8), VerticalAlignment = VerticalAlignment.Center, Minimum = low, Maximum = high, TickFrequency = step, IsSnapToTickEnabled = true, SmallChange = step, LargeChange = step * 5 };
        TextBlock label = new TextBlock { Text = word, VerticalAlignment = VerticalAlignment.Center, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        SetColumn(slider, 1);
        SetColumn(number, 2);
        Children.Add(label);
        Children.Add(slider);
        Children.Add(number);
        slider.PropertyChanged += (sender, e) =>
        {
            if (e.Property == RangeBase.ValueProperty)
            {
                OnValueChanged();
            }
        };
        slider.AddHandler(PointerCaptureLostEvent, (sender, e) => Settle(), RoutingStrategies.Bubble, true);
        slider.AddHandler(KeyUpEvent, (sender, e) => Settle(), RoutingStrategies.Bubble, true);
    }

    /// <summary>Raised at every move of the slider by the user.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised once the user has let the slider go.</summary>
    public event EventHandler? Settled;

    /// <summary>The value. Setting it raises no event.</summary>
    public double Value
    {
        get
        {
            return slider.Value;
        }

        set
        {
            filling = true;
            slider.Value = value;
            number.Text = write(slider.Value);
            filling = false;
        }
    }

    /// <summary>Moves the slider as a user would (for tests).</summary>
    /// <param name="value">The new value.</param>
    internal void MoveTo(double value)
    {
        slider.Value = value;
        Settle();
    }

    private void OnValueChanged()
    {
        number.Text = write(slider.Value);
        if (!filling)
        {
            moved = true;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Settle()
    {
        if (moved)
        {
            moved = false;
            Settled?.Invoke(this, EventArgs.Empty);
        }
    }
}
