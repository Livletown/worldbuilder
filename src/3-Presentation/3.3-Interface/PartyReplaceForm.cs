// PartyReplaceForm.cs (subset 3.3 Interface)
//
// WHAT: the form "Replace, split or merge" of the Parties window: in a year, these
// parties end and those follow them. What it means is written in one sentence that
// changes with the form ("In 1950, Labour splits into Left and Far Left"), and what
// prevents it is said at once (PartyReplacement, subset 1.18, does the work).
//
// WHY ONE FORM and not five buttons: a new name, a split, a merger and a party that
// joins another only differ by how many parties are on each side.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The form that replaces parties by others (see the file header).</summary>
internal sealed class PartyReplaceForm : UserControl
{
    private readonly Window window;
    private readonly EditingSession session;
    private readonly string countryId;
    private readonly Action<PartyReplacement?> finished;
    private readonly List<string> oldIds;
    private readonly List<string> newNames = new List<string> { "" };
    private readonly StackPanel olds = new StackPanel { Spacing = 2 };
    private readonly StackPanel news = new StackPanel { Spacing = 4 };
    private readonly TextBlock sentence = new TextBlock { Name = "ReplaceSentence", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
    private readonly Button done = new Button { Name = "ReplaceDo", Content = "Replace" };
    private string? intoId;
    private double year;
    private bool oldGoOn;

    /// <summary>Creates the form.</summary>
    /// <param name="window">The window it is in.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="party">The party it was opened for: the first that ends.</param>
    /// <param name="country">Its country.</param>
    /// <param name="year">The year proposed.</param>
    /// <param name="finished">Called with what is wanted, or null when the user gives up.</param>
    public PartyReplaceForm(Window window, EditingSession session, Party party, Society country, double year, Action<PartyReplacement?> finished)
    {
        this.window = window;
        this.session = session;
        this.finished = finished;
        this.year = year;
        countryId = country.Id;
        oldIds = new List<string> { party.Id };
        Content = new Border { Classes = { "card" }, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 8), Margin = new Thickness(0, 10, 0, 0), Child = MakeContent() };
        ShowAll();
    }

    /// <summary>What the form says it will do (for tests).</summary>
    internal string Sentence
    {
        get { return sentence.Text ?? ""; }
    }

    /// <summary>The map has changed: the parties shown, and what the form can do, are those of now. What was typed stays.</summary>
    public void Follow()
    {
        oldIds.RemoveAll(id => oldIds.Count > 1 && Country?.FindParty(id) == null);
        if (intoId != null && Country?.FindParty(intoId) == null)
        {
            intoId = null;
            newNames.AddRange(newNames.Count == 0 ? new[] { "" } : Array.Empty<string>());
            ShowNews();
        }

        ShowOlds();
        ShowSentence();
    }

    /// <summary>A party in a line: its colour, its names, its years.</summary>
    /// <param name="party">The party.</param>
    /// <returns>The line.</returns>
    public static StackPanel Words(Party party)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(ColourButton.Square(party.Colour, 12));
        line.Children.Add(new TextBlock { Text = party.BothNames, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(new TextBlock { Text = PartyList.YearsInWords(party), Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    private Society? Country
    {
        get { return session.Editor.Societies.Find(countryId); }
    }

    private StackPanel MakeContent()
    {
        StackPanel first = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        first.Children.Add(new TextBlock { Text = "In the year", VerticalAlignment = VerticalAlignment.Center });
        first.Children.Add(new NumberField("ReplaceYear", year, -1e6, 1e6, value =>
        {
            year = value;
            ShowSentence();
        }));
        CheckBox goOn = new CheckBox { Name = "ReplaceGoOn", Content = "They do not end: a group leaves them" };
        goOn.IsCheckedChanged += (sender, e) =>
        {
            oldGoOn = goOn.IsChecked == true;
            ShowSentence();
        };
        done.Click += (sender, e) => finished(Wanted());
        Button cancel = new Button { Content = "Cancel" };
        cancel.Click += (sender, e) => finished(null);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        buttons.Children.Add(done);
        buttons.Children.Add(cancel);

        StackPanel content = new StackPanel { Spacing = 6 };
        content.Children.Add(InfoButton.Beside(first, "The parties that follow take over the supporters of the old ones: together they are about as strong as before. You can then change who likes each of them, in Supporters.\n\n"
            + "One new name: the party is renamed or founded again. Several new names: it splits. Several parties that end: they merge."));
        content.Children.Add(new TextBlock { Text = "These parties end", Classes = { "heading" } });
        content.Children.Add(olds);
        content.Children.Add(goOn);
        content.Children.Add(new TextBlock { Text = "And these follow them", Classes = { "heading" } });
        content.Children.Add(news);
        content.Children.Add(sentence);
        content.Children.Add(buttons);
        return content;
    }

    private void ShowAll()
    {
        ShowOlds();
        ShowNews();
        ShowSentence();
    }

    private void ShowOlds()
    {
        olds.Children.Clear();
        foreach (string id in oldIds)
        {
            if (Country?.FindParty(id) is Party party)
            {
                olds.Children.Add(WithCross(Words(party), oldIds.Count > 1 ? () => oldIds.Remove(id) : null));
            }
        }

        Button more = new Button { Name = "ReplaceMoreOld", Content = "+ Merge with others..." };
        more.Click += async (sender, e) =>
        {
            oldIds.AddRange(await CharacterChooserWindow.ChooseSeveralAsync(window, "Which other parties end too?", PartyList.MakeChooser(session, countryId, true, NotOffered())));
            ShowAll();
        };
        olds.Children.Add(more);
    }

    private void ShowNews()
    {
        news.Children.Clear();
        for (int i = 0; i < newNames.Count; i++)
        {
            int which = i;  // each box needs its own number
            TextBox box = new TextBox { Name = "ReplaceNew:" + i, Text = newNames[i], PlaceholderText = "Name of the new party", Width = 280 };
            box.TextChanged += (sender, e) =>
            {
                newNames[which] = box.Text ?? "";
                ShowSentence();
            };
            news.Children.Add(WithCross(box, newNames.Count > 1 || intoId != null ? () => newNames.RemoveAt(which) : null));
        }

        if (Country?.FindParty(intoId) is Party into)
        {
            news.Children.Add(WithCross(Words(into), () =>
            {
                intoId = null;
                if (newNames.Count == 0)
                {
                    newNames.Add("");
                }
            }));
        }

        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        Button another = new Button { Name = "ReplaceMoreNew", Content = "+ Another new party" };
        another.Click += (sender, e) =>
        {
            newNames.Add("");
            ShowAll();
        };
        Button join = new Button { Name = "ReplaceInto", Content = "Join a party that exists...", IsVisible = intoId == null };
        join.Click += async (sender, e) =>
        {
            intoId = await CharacterChooserWindow.ChooseAsync(window, "Which party do they join?", PartyList.MakeChooser(session, countryId, false, NotOffered())) ?? intoId;
            newNames.RemoveAll(name => intoId != null && name.Trim().Length == 0);
            ShowAll();
        };
        buttons.Children.Add(another);
        buttons.Children.Add(join);
        news.Children.Add(buttons);
    }

    private List<string> NotOffered()
    {
        List<string> ids = new List<string>(oldIds);
        ids.Add(intoId ?? "");
        return ids;
    }

    private StackPanel WithCross(Control control, Action? remove)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        line.Children.Add(control);
        if (remove != null)
        {
            Button cross = UiIcon.ButtonWith("Close", "Take it out", 11);
            cross.Click += (sender, e) =>
            {
                remove();
                ShowAll();
            };
            line.Children.Add(cross);
        }

        return line;
    }

    private PartyReplacement Wanted()
    {
        List<string> names = newNames.ConvertAll(name => name.Trim()).FindAll(name => name.Length > 0);
        return new PartyReplacement(oldIds, names, year) { IntoId = intoId, OldGoOn = oldGoOn };
    }

    // What will happen, or what is missing; the button has the right verb.
    private void ShowSentence()
    {
        PartyReplacement wanted = Wanted();
        Society? country = Country;
        string? problem = country == null ? "This country is gone." : wanted.Problem(country);
        done.IsEnabled = problem == null;
        (string verb, string words) = InWords(wanted, country);
        done.Content = verb;
        sentence.Text = problem ?? "In " + NumberField.Write(year) + ", " + words + ".";
        sentence.Opacity = problem == null ? 1 : 0.75;
    }

    private static (string Verb, string Words) InWords(PartyReplacement wanted, Society? country)
    {
        List<string> follow = new List<string>(wanted.NewNames);
        if (country?.FindParty(wanted.IntoId) is Party into)
        {
            follow.Add(into.NameInShort);
        }

        List<string> ending = new List<string>(wanted.OldIds).ConvertAll(id => country?.FindParty(id)?.NameInShort ?? "");
        string old = Together(ending);
        string after = Together(follow);
        if (wanted.OldGoOn)
        {
            return ("Found", "a group leaves " + old + " and founds " + after);
        }

        if (follow.Count > 1)
        {
            return (ending.Count > 1 ? "Replace" : "Split", ending.Count > 1 ? old + " are replaced by " + after : old + " splits into " + after);
        }

        if (wanted.IntoId != null)
        {
            return ("Join", old + (ending.Count > 1 ? " join " : " joins ") + after);
        }

        return ending.Count > 1 ? ("Merge", old + " merge into " + after) : ("Replace", old + " becomes " + after);
    }

    // "A", "A and B", "A, B and C".
    private static string Together(List<string> names)
    {
        return names.Count < 2 ? string.Concat(names) : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[^1];
    }
}
