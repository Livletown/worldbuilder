// PartiesWindowSuccession.cs (subset 3.3 Interface)
//
// WHAT: another part of the PartiesWindow class ("partial class"): the part "Before
// and after": the parties this one comes from, those that follow it (a click goes to
// them), and the button that replaces, splits or merges (PartyReplaceForm.cs).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Where a party comes from and what it became (see the file header).</summary>
public sealed partial class PartiesWindow
{
    private PartyReplaceForm? replaceForm;  // open for the party shown, or null; kept while the details are made again

    private Control MakeSuccession(Party party, Society country)
    {
        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(InfoButton.Beside(Heading("Comes from"), "The parties whose place it took. Add one here to note it. When a party had already been founded before the other one ended, it takes over its supporters then: they joined it."));
        foreach (string oldId in party.Replaces)
        {
            Party? old = country.FindParty(oldId);
            if (old != null)
            {
                area.Children.Add(PartyLine(old, () => Change(party.Id, "Change what a party comes from", now => now with { Replaces = new List<string>(now.Replaces).FindAll(id => id != oldId) })));
            }
        }

        Button add = new Button { Name = "AddBefore", Content = "+ Add a party" };
        add.Click += async (sender, e) =>
        {
            List<string> leftOut = new List<string>(party.Replaces) { party.Id };
            IReadOnlyList<string> chosen = await CharacterChooserWindow.ChooseSeveralAsync(this, "Which parties does it come from?", PartyList.MakeChooser(session, country.Id, true, leftOut));
            if (chosen.Count > 0)
            {
                Change(party.Id, "Change what a party comes from", now => now with { Replaces = WithMore(now.Replaces, chosen) });
            }
        };
        area.Children.Add(add);

        List<Party> heirs = MapParties.HeirsOf(country, party.Id);
        area.Children.Add(Heading("Became"));
        foreach (Party heir in heirs)
        {
            area.Children.Add(PartyLine(heir, null));
        }

        if (heirs.Count == 0)
        {
            area.Children.Add(new TextBlock { Text = party.Until == null ? "It still exists." : "Nobody took its place.", Opacity = 0.8 });
        }

        if (replaceForm == null)
        {
            area.Children.Add(OpenReplaceButton(party, country));
            return area;
        }

        // The same form is given again each time the details are made: it must first leave the old ones.
        (replaceForm.Parent as Panel)?.Children.Remove(replaceForm);
        replaceForm.Follow();
        area.Children.Add(replaceForm);
        return area;
    }

    private Button OpenReplaceButton(Party party, Society country)
    {
        Button open = new Button { Name = "OpenReplace", Content = "Replace, split or merge...", Margin = new Thickness(0, 10, 0, 0) };
        ToolTip.SetTip(open, "In a given year, it takes a new name, splits, merges with others, or joins another party");
        open.Click += (sender, e) => StartReplacing(party, country);
        return open;
    }

    /// <summary>Unfolds the form for a party.</summary>
    /// <param name="party">The party.</param>
    /// <param name="country">Its country.</param>
    private void StartReplacing(Party party, Society country)
    {
        replaceForm = new PartyReplaceForm(this, session, party, country, UsualYear(party, country), replacement =>
        {
            if (replacement == null || session.Editor.Societies.Find(country.Id) is not Society now)
            {
                replaceForm = null;
                ShowDetails();
                return;
            }

            if (replacement.Problem(now) is string problem)
            {
                Tell(problem);
                return;
            }

            Society after = replacement.In(now);
            string next = after.Parties.Count > now.Parties.Count ? new List<Party>(after.Parties).Find(one => now.FindParty(one.Id) == null)!.Id : replacement.IntoId ?? party.Id;
            replaceForm = null;
            if (Put("Replace party", after))
            {
                Select(next);
            }
        });
        ShowDetails();
    }

    // The year it already ends; else the date shown on the map when the party exists then; else the middle of its life.
    private double UsualYear(Party party, Society country)
    {
        double from = Math.Max(party.From ?? country.Start, country.Start);
        double shown = UsualCountry.Start(session.Editor);
        return party.Until ?? (shown > from && shown < country.End ? shown : Math.Round((from + country.End) / 2));
    }

    // A party as a button that goes to it, with its years; a cross to forget the link.
    private StackPanel PartyLine(Party party, Action? forget)
    {
        Button go = new Button { Name = "Go:" + party.Id, Content = PartyReplaceForm.Words(party), Classes = { "icon" }, Padding = new Thickness(6, 3) };
        ToolTip.SetTip(go, "Go to this party");
        go.Click += (sender, e) => Select(party.Id);
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        line.Children.Add(go);
        if (forget != null)
        {
            Button cross = Look.UiIcon.ButtonWith("Close", "Forget that it comes from this party", 11);
            cross.Click += (sender, e) => forget();
            line.Children.Add(cross);
        }

        return line;
    }

    private static List<string> WithMore(IReadOnlyList<string> ids, IReadOnlyList<string> more)
    {
        List<string> all = new List<string>(ids);
        all.AddRange(new List<string>(more).FindAll(id => !all.Contains(id)));
        return all;
    }

    private static TextBlock Heading(string words)
    {
        return new TextBlock { Text = words, Classes = { "heading" }, VerticalAlignment = VerticalAlignment.Center };
    }
}
