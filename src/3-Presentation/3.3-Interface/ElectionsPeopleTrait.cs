// ElectionsPeopleTrait.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsPeople class ("partial class"): the settings
// of the unfolded trait: its values and their shares at the start. How people
// change afterwards is the subject of the next page (ElectionsChanges.cs); a button
// leads there.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The settings of a trait (see the file header).</summary>
internal sealed partial class ElectionsPeople
{
    // Shares that vary with another trait: for which of its values they are shown ("": the first one).
    private string givenStart = "";

    private Control TraitSettings(Society society, Trait trait)
    {
        StackPanel settings = new StackPanel { Spacing = 4, Margin = new Thickness(18, 0, 0, 4) };
        settings.Children.Add(Line(Word("Name"), new TextField("Name:" + trait.Id, trait.Name, text => Desk.ChangeTrait(trait.Id, "Rename trait", now => now with { Name = text })) { Width = 180 },
            Cross("Remove this trait", () => Desk.Change("Remove trait", now => SocietyEditing.WithoutTrait(now, trait.Id)))));
        settings.Children.Add(ValuesTable(society, trait));
        settings.Children.Add(Push("+ Add a value", () => AddValue(trait.Id)));
        Button changes = Push("Changes...", () => ChangesRequested?.Invoke(this, trait.Id));
        changes.Name = "Changes:" + trait.Id;
        ToolTip.SetTip(changes, "How many people pass from one value to another, such as from one religion to another (page Changes)");
        settings.Children.Add(Line(Word("Later: " + ChangeInWords(trait.Change)), changes));

        return settings;
    }

    // The values: colour, name, share at the start, remove.
    private Control ValuesTable(Society society, Trait trait)
    {
        Trait? with = society.FindTrait(trait.StartsVaryWith);
        string given = GivenShown(with, givenStart);
        StackPanel rows = new StackPanel { Spacing = 0 };
        if (society.Traits.Count > 1)
        {
            Predicate<Trait> goesRound = other => SocietyEditing.StartsGoRound(society.Traits, trait, other.Id);
            rows.Children.Add(VaryLine(society, trait, "Shares at the start", with, goesRound, given, chosen => givenStart = chosen,
                other => Desk.ChangeTrait(trait.Id, "Change what shares vary with", now => SocietyEditing.StartsVaryingWith(now, other))));
        }

        double sum = 0;
        foreach (TraitValue value in trait.Values)
        {
            string key = NumberTable.Key(given, value.Id);
            sum += Math.Max(0, trait.Starts.Of(key));
            WrapPanel row = Line(
                new ColourButton(value.Colour, value.Name, colour => ChangeValue(trait.Id, value.Id, "Change colour", now => now with { Colour = colour })),
                new TextField("Value:" + value.Id, value.Name, text => ChangeValue(trait.Id, value.Id, "Rename value", now => now with { Name = text })) { Width = 130 },
                new NumberField("Share:" + key, trait.Starts.Of(key), 0, 1e9, share => Desk.ChangeTrait(trait.Id, "Change shares", now => now with { Starts = now.Starts.With(key, share) }), false, 56),
                Word("%"));
            if (trait.Values.Count > 1)
            {
                row.Children.Add(Cross("Remove " + value.Name, () => Desk.Change("Remove value", now => SocietyEditing.WithoutValue(now, trait.Id, value.Id))));
            }

            rows.Children.Add(row);
        }

        if (Math.Abs(sum - 100) > 0.05)
        {
            rows.Children.Add(Remark("Together " + NumberField.Write(sum) + " %: they are used in proportion, so " + NumberField.Write(sum) + " counts as everybody."));
        }

        return rows;
    }

    private void AddValue(string traitId)
    {
        Desk.ChangeTrait(traitId, "Add value", now =>
        {
            string name = FreeName("New value", new List<TraitValue>(now.Values).ConvertAll(one => one.Name));
            TraitValue added = new TraitValue(SocietyBook.NewId("tv"), name) { Colour = ElectionColours.At(now.Values.Count) };
            return now with { Values = new List<TraitValue>(now.Values) { added } };
        });
    }

    private void ChangeValue(string traitId, string valueId, string name, Func<TraitValue, TraitValue> change)
    {
        Desk.ChangeTrait(traitId, name, now => now with { Values = new List<TraitValue>(now.Values).ConvertAll(one => one.Id == valueId ? change(one) : one) });
    }
}
