// PartiesWindowDetails.cs (subset 3.3 Interface)
//
// WHAT: another part of the PartiesWindow class ("partial class"): the right side
// for the party selected (its boxes, and who likes it), or for several of them.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The details of the Parties window (see the file header).</summary>
public sealed partial class PartiesWindow
{
    private const double LabelWidth = 84;

    // The boxes are made again after each change; the one with the keyboard gets it back.
    private void ShowDetails()
    {
        string? place = (FocusManager?.GetFocusedElement() as Control)?.Name;
        details.Children.Clear();
        IReadOnlyList<string> selected = browser.SelectedIds;
        (Party Party, Society Country)? found = MapParties.Find(session.Editor.Societies, selected.Count == 1 ? selected[0] : null);
        replaceForm = found?.Party.Id == shownId ? replaceForm : null;  // the form belongs to the party it was opened for
        shownId = found?.Party.Id;
        if (selected.Count > 1)
        {
            ShowSeveral(selected);
            return;
        }

        if (found is not (Party party, Society country))
        {
            details.Children.Add(InfoButton.Line(session.Editor.Societies.IsEmpty ? "There is no party yet." : "Pick a party in the list.",
                "Type a new party's name under the list. Ctrl+click or Shift+click picks several. The parties made in World > Elections are here too."));
            return;
        }

        StackPanel title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        title.Children.Add(ColourButton.Square(party.Colour, 16));
        title.Children.Add(new TextBlock { Text = party.BothNames, Classes = { "name" }, TextWrapping = TextWrapping.Wrap, MaxWidth = 400 });
        details.Children.Add(title);
        SectionTabs sections = new SectionTabs(shownSection);
        sections.Add("Party", MakeFields(party, country));
        sections.Add("Before and after", MakeSuccession(party, country));  // PartiesWindowSuccession.cs
        sections.Add("Supporters", MakeSupporters(party, country));
        sections.Add("Results", results.Of(party, country));
        details.Children.Add(sections);
        Dispatcher.UIThread.Post(() => FocusAgain(place), DispatcherPriority.Loaded);
    }

    private void FocusAgain(string? name)
    {
        if (!string.IsNullOrEmpty(name) && details.GetLogicalDescendants().OfType<Control>().FirstOrDefault(one => one.Name == name) is Control again)
        {
            again.Focus(NavigationMethod.Tab);
        }
    }

    // Changes the party as it is on the map now.
    private void Change(string partyId, string name, Func<Party, Party> change)
    {
        if (MapParties.Find(session.Editor.Societies, partyId) is (Party party, Society country) && change(party) is Party changed && changed != party)
        {
            Put(name, SocietyEditing.WithParty(country, changed));
        }
    }

    private Control MakeFields(Party party, Society country)
    {
        PartyBoxes boxes = new PartyBoxes(party, country, (name, change) => Change(party.Id, name, change));
        Button elections = new Button { Name = "PartyElections", Content = "Elections..." };
        ToolTip.SetTip(elections, "The Elections window, on this country");
        elections.Click += (sender, e) => ElectionsWindow.Open(ToolWindows.MainOf(this), session, status).Desk.Open(country.Id);
        TextField tags = new TextField("PartyTags", TagList.ToText(party.Tags), text => Change(party.Id, "Change tags of party", now => TagList.Same(TagList.FromText(text), now.Tags) ? now : now with { Tags = TagList.FromText(text) }))
        {
            MayBeEmpty = true, PlaceholderText = "such as workers, banned", Width = 320,
        };
        TextField notes = new TextField("PartyNotes", party.Notes, text => Change(party.Id, "Change notes of party", now => now with { Notes = text }))
        {
            MayBeEmpty = true, PlaceholderText = "Notes", TextWrapping = TextWrapping.Wrap, Width = 410, MinHeight = 74, VerticalContentAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left,
        };
        Button remove = new Button { Content = "Remove party", Margin = new Thickness(0, 8, 0, 0) };
        ToolTip.SetTip(remove, "It then never existed. To end it in a year, use Dissolved in. Ctrl+Z brings it back.");
        remove.Click += (sender, e) => Put("Remove party", SocietyEditing.WithoutParty(session.Editor.Societies.Find(country.Id) ?? country, party.Id));

        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(Labelled("Long name", boxes.LongName(320)));
        area.Children.Add(Labelled("Short name", boxes.ShortName()));
        area.Children.Add(Labelled("Colour", boxes.Colour()));
        area.Children.Add(Labelled("Country", new TextBlock { Text = country.Name, VerticalAlignment = VerticalAlignment.Center }, elections));
        area.Children.Add(Labelled("Years", boxes.Founded(), boxes.Dissolved()));
        area.Children.Add(Labelled("Tags", tags));
        area.Children.Add(notes);
        area.Children.Add(remove);
        return area;
    }

    // One line for everybody, then the values of each trait: the party's column of the table of the Elections window.
    private Control MakeSupporters(Party party, Society country)
    {
        StackPanel area = new StackPanel { Spacing = 2 };
        area.Children.Add(InfoButton.Line("How much these people like it", "Click or drag in a box: to the right, these people like the party; to the left, they do not. What a person feels is the sum of the lines they belong to.\n\n"
            + "The Elections window shows the same boxes for all the parties of a year, side by side, with the results beside them."));
        if (country.Dated.Count > 0)
        {
            area.Children.Add(YearsBar.Buttons(country, SettingsYearIn(country), year =>
            {
                settingsYear = year;
                ShowDetails();
            }));
        }

        double? shownYear = SettingsYearIn(country);
        NumberTable likings = shownYear == null ? country.Leanings : SettingsInTime.At(country, shownYear.Value).Leanings;
        area.Children.Add(SupportersLine(party, country, likings, "Everybody", "Everybody", "", true));
        foreach (Trait trait in country.Traits)
        {
            area.Children.Add(new TextBlock { Text = trait.Name, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
            foreach (TraitValue value in trait.Values)
            {
                area.Children.Add(SupportersLine(party, country, likings, value.Name, trait.Name + " " + value.Name, value.Id, false));
            }
        }

        return area;
    }

    // The year whose likings are shown: one of the country's, or null for the start.
    private double? SettingsYearIn(Society country)
    {
        return DatedEditing.Find(country, settingsYear)?.Year;
    }

    private DockPanel SupportersLine(Party party, Society country, NumberTable likings, string shown, string who, string valueId, bool isBold)
    {
        string key = NumberTable.Key(party.Id, valueId);
        double? year = SettingsYearIn(country);
        LeaningCell cell = new LeaningCell("Leaning:" + key, likings.Of(key), who, party.BothNames, value => { }, value =>
        {
            if (session.Editor.Societies.Find(country.Id) is Society now)
            {
                Society Change(Society one) => one with { Leanings = one.Leanings.With(key, value) };
                Put("Change who likes " + party.Name, year == null ? Change(now) : DatedEditing.Written(now, year.Value, Change));
            }
        })
        {
            Width = LeaningCell.UsualWidth,
            SetOrTakeBack = () =>
            {
                if (year != null && session.Editor.Societies.Find(country.Id) is Society now)
                {
                    string setting = SettingKeys.OfLeaning(key);
                    bool isSet = DatedEditing.Find(now, year)?.Numbers.Has(setting) == true;
                    Put((isSet ? "Take back who likes " : "Set who likes ") + party.Name, isSet ? DatedEditing.Forget(now, year.Value, one => one == setting) : DatedEditing.Keep(now, year.Value, new[] { setting }));
                }
            },
        };
        cell.Follow(likings.Of(key), year != null && !DatedEditing.Find(country, year)!.Numbers.Has(SettingKeys.OfLeaning(key)), year != null);
        TextBlock name = new TextBlock { Text = shown, Width = 190, Margin = new Thickness(isBold ? 0 : 14, 0, 8, 0), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, FontWeight = isBold ? FontWeight.SemiBold : FontWeight.Normal };
        name.Width -= isBold ? 0 : 14;
        DockPanel line = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left };
        line.Children.Add(name);
        line.Children.Add(cell);
        return line;
    }

    private void ShowSeveral(IReadOnlyList<string> selected)
    {
        List<string> names = new List<string>();
        HashSet<string> heirs = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in selected)
        {
            if (MapParties.Find(session.Editor.Societies, id) is (Party party, Society country))
            {
                names.Add(party.BothNames + (PartyList.YearsInWords(party) is string years && years.Length > 0 ? ", " + years : ""));
                heirs.UnionWith(MapParties.HeirsOf(country, id).ConvertAll(heir => heir.Id));
            }
        }

        heirs.ExceptWith(selected);
        List<string> effects = new List<string>();
        if (heirs.Count > 0)
        {
            effects.Add("parties that would forget where they come from: " + heirs.Count);
        }

        SeveralSelected.Show(details, "parties", names, effects,
            () => session.Editor.Execute(new PutSocietiesCommand("Remove " + CountWords.Of(selected.Count, "party"), MapParties.Without(session.Editor.Societies, selected))));
    }

    // A word in front of controls, on one line.
    private static WrapPanel Labelled(string label, params Control[] controls)
    {
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new TextBlock { Text = label, Width = LabelWidth, VerticalAlignment = VerticalAlignment.Center });
        foreach (Control control in controls)
        {
            control.Margin = new Thickness(0, 0, 10, 0);
            line.Children.Add(control);
        }

        return line;
    }
}
