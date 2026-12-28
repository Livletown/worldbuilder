// ElectionsPageInTime.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsPage class ("partial class"): a setting that can
// be another one in later years. It is pale when it is not set in the year chosen, and
// has a tick box that sets it there, or takes it back.
//
// WHY HERE: the sliders of the page Opinion and those of the page Changes must look and
// work the same way.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Settings that change with time (see the file header).</summary>
internal abstract partial class ElectionsPage
{
    /// <summary>How pale a setting is that is not set in the year chosen.</summary>
    protected const double PaleOpacity = 0.55;

    /// <summary>The same for a setting that can change with time: it is set in the year chosen.</summary>
    /// <param name="slider">The slider.</param>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Gives the country with the slider's value.</param>
    protected void FollowInTime(SliderRow slider, string name, Func<Society, double, Society> change)
    {
        slider.Changed += (sender, e) => Desk.TrySettings(society => change(society, slider.Value));
        slider.Settled += (sender, e) => Desk.ChangeSettings(name, society => change(society, slider.Value));
    }

    /// <summary>
    /// A setting beside its explanation. In a year chosen, a box after it says whether it is set there; when it
    /// is not, it is pale.
    /// </summary>
    /// <param name="setting">The control.</param>
    /// <param name="info">The explanation; "" for none.</param>
    /// <param name="key">Its key (<see cref="SettingKeys"/>).</param>
    /// <returns>The line.</returns>
    protected Control InTime(Control setting, string info, string key)
    {
        bool isWritten = Desk.IsWritten(key);
        setting.Opacity = isWritten ? 1 : PaleOpacity;
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        line.Children.Add(info.Length == 0 ? setting : InfoButton.Beside(setting, info));
        if (Desk.SettingsYear != null)
        {
            line.Children.Add(SetHere(new[] { key }));
        }

        return line;
    }

    /// <summary>The tick box that says whether settings are set in the year chosen. A click sets them all with the numbers they have then, or takes them all back.</summary>
    /// <param name="keys">Their keys.</param>
    /// <returns>The box: ticked for all, a square for some, empty for none.</returns>
    protected CheckBox SetHere(IReadOnlyCollection<string> keys)
    {
        CheckBox box = new CheckBox { Name = "SetHere", MinWidth = 0, Padding = new Thickness(0), VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(box, "Ticked: set in this year. Tick it to keep things in this year as they are now, whatever later years say. Untick it to follow the years before and after.");
        AutomationProperties.SetName(box, "Set in this year");
        ShowWhetherSet(box, keys);
        box.Click += (sender, e) =>
        {
            Desk.SetOrTakeBack(keys);
            ShowWhetherSet(box, keys);
        };
        return box;
    }

    /// <summary>Makes such a box say what the country says.</summary>
    /// <param name="box">The box.</param>
    /// <param name="keys">The keys of its settings.</param>
    protected void ShowWhetherSet(CheckBox box, IReadOnlyCollection<string> keys)
    {
        int set = keys.Count(Desk.IsWritten);
        box.IsChecked = set == 0 ? false : set == keys.Count ? true : null;
    }
}
