// ElectionsTraitPage.cs (subset 3.3 Interface)
//
// WHAT: what the pages "People" and "Changes" of the Elections window have in
// common: numbers that are the same for everybody, or different by another trait
// (more old people in the North, more conversions among the young).

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A page about the traits of the people (see the file header).</summary>
internal abstract class ElectionsTraitPage : ElectionsPage
{
    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    protected ElectionsTraitPage(ElectionDesk desk)
        : base(desk)
    {
    }

    /// <summary>"Shares at the start [the same for everybody / different by Region], shown for [North]".</summary>
    /// <param name="society">The country.</param>
    /// <param name="trait">The trait whose numbers may vary.</param>
    /// <param name="what">What varies, in words.</param>
    /// <param name="with">The trait they vary with, or null.</param>
    /// <param name="impossible">True for a trait that cannot be chosen.</param>
    /// <param name="given">The value whose numbers are shown.</param>
    /// <param name="show">Called with the value to show the numbers of.</param>
    /// <param name="change">Called with the trait chosen, or null.</param>
    /// <returns>The line.</returns>
    protected WrapPanel VaryLine(Society society, Trait trait, string what, Trait? with, Predicate<Trait> impossible, string given, Action<string> show, Action<Trait?> change)
    {
        List<Trait> others = new List<Trait>(society.Traits);
        others.RemoveAll(one => one.Id == trait.Id || one.Values.Count == 0 || (impossible(one) && one.Id != with?.Id));
        List<string> names = new List<string> { "the same for everybody" };
        names.AddRange(others.ConvertAll(one => "different by " + one.Name));
        ComboBox box = new ComboBox { Name = "Vary:" + what, ItemsSource = names, SelectedIndex = 1 + others.FindIndex(one => one.Id == with?.Id), MinHeight = 28 };
        box.SelectionChanged += (sender, e) =>
        {
            show("");
            change(box.SelectedIndex <= 0 ? null : others[box.SelectedIndex - 1]);
        };
        WrapPanel line = Line(Word(what + ":"), box);
        if (with != null)
        {
            ComboBox which = new ComboBox { Name = "Given:" + what, ItemsSource = new List<TraitValue>(with.Values).ConvertAll(one => one.Name), SelectedIndex = with.IndexOf(given), MinHeight = 28 };
            which.SelectionChanged += (sender, e) =>
            {
                show(with.Values[Math.Max(0, which.SelectedIndex)].Id);
                MakeAgain();
            };
            line.Children.Add(Word("Shown for"));
            line.Children.Add(which);
        }

        return line;
    }

    /// <summary>The value whose numbers are shown: the one chosen, or the first one; "" when nothing varies.</summary>
    /// <param name="with">The trait the numbers vary with, or null.</param>
    /// <param name="chosen">The ID of the value chosen before.</param>
    /// <returns>The ID.</returns>
    protected static string GivenShown(Trait? with, string chosen)
    {
        if (with == null || with.Values.Count == 0)
        {
            return "";
        }

        return with.FindValue(chosen)?.Id ?? with.Values[0].Id;
    }
}
