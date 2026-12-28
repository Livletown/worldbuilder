// LinkMakerPart.cs (subset 3.3 Interface)
//
// WHAT: "Generate people > Two people" (IPeopleMaker.cs, 0.106.0, the project owner's request):
// the user picks two people of the map, the app lists the ways to link them (a wedding, a common
// ancestor, a child together, an adoption...), and the family tree shows the one chosen. The ways are
// found and made by subset 1.26; the list is LinkList.cs.
//
// THE LIST DOES NOT DEPEND ON THE SEED: "Try again" draws other people for the same link. It is
// therefore looked for again only when the two people, the map or how people live change.
//
// OLD SUCCESSIONS: a new common ancestor may give somebody a better right to a throne than the
// one who inherited it. The window says which successions become unlawful, and asks before "Keep"
// (the project owner's decision of 28 December 2026 for new children, applied here too).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.FamilyLinks;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Links two people (see the file header).</summary>
internal sealed class LinkMakerPart : IPeopleMaker
{
    private const int MostListed = 6;

    private readonly EditingSession session;
    private readonly Window window;
    private readonly PickButton firstButton;
    private readonly PickButton secondButton;
    private readonly TextBlock todayText = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly LinkList ways = new LinkList();
    private readonly ListBox changes = PersonLine.MakeList();
    private readonly PeoplePicture picture;
    private SearchDone? search;  // the last list found, and what it was found for

    /// <summary>Creates the maker.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    /// <param name="people">The people selected when the window opened: the first two are taken.</param>
    public LinkMakerPart(EditingSession session, Window window, IReadOnlyList<string> people)
    {
        this.session = session;
        this.window = window;
        firstButton = new PickButton("Choose a person...", () => ChooseAsync(secondButton!));
        secondButton = new PickButton("Choose a person...", () => ChooseAsync(firstButton));
        IReadOnlyList<string> start = people.Count > 0 ? people : session.Generator.Linked;
        firstButton.PickedId = start.ElementAtOrDefault(0);
        secondButton.PickedId = start.ElementAtOrDefault(1);
        firstButton.Changed += (sender, e) => OnPeopleChanged();
        secondButton.Changed += (sender, e) => OnPeopleChanged();
        picture = new PeoplePicture(session, null, changes);
        Parts = new (string Name, Control[] Content)[] { ("Link", MakePart()) };
        Follow();
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<(string Name, Control[] Content)> Parts { get; }

    /// <inheritdoc />
    public Control Preview
    {
        get { return picture; }
    }

    /// <inheritdoc />
    public string StepName
    {
        get { return "Link two people"; }
    }

    /// <summary>The ways to link them (for tests).</summary>
    internal LinkList Ways
    {
        get { return ways; }
    }

    /// <summary>The buttons of the two people (for tests).</summary>
    internal (PickButton First, PickButton Second) People
    {
        get { return (firstButton, secondButton); }
    }

    /// <summary>How they are linked on the map, in words (for tests).</summary>
    internal string TodayWords
    {
        get { return todayText.Text ?? ""; }
    }

    private Control[] MakePart()
    {
        return new Control[]
        {
            LineOf("Link", firstButton),
            LineOf("with", secondButton),
            todayText,
            InfoButton.Beside(new TextBlock { Text = "Ways to link them", Classes = { "heading" } },
                "The closest ones come first. The people already there keep their years, their marriages and their dynasty; they only receive a wedding, "
                + "or parents who were not known. A child belongs to a dynasty by its rule, so somebody of another dynasty is linked through a daughter who married into it."),
            ways,
        };
    }

    // The ways found for the others, and the year typed, no longer count.
    private void OnPeopleChanged()
    {
        ways.Fill(new List<LinkProposal>(), null);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static Control LineOf(string word, Control button)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(new TextBlock { Text = word, Width = 36, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(button);
        return line;
    }

    private async Task<(string Id, string Words)?> ChooseAsync(PickButton other)
    {
        string? taken = other.PickedId;
        string? id = await CharacterChooserWindow.ChooseAsync(window, "Link whom?", CharacterList.MakeChooser(session, person => person != taken));
        string? name = id == null ? null : NameOf(id);
        return name == null ? null : (id!, name);
    }

    // "Robert Ash (1032 – 1080)", or null for someone who is no longer on the map.
    private string? NameOf(string id)
    {
        CharacterBook book = session.Editor.Characters;
        Character? person = book.Find(id);
        return person == null ? null : book.WholeNameOf(person) + (person.YearsText.Length > 0 ? " (" + person.YearsText + ")" : "");
    }

    /// <inheritdoc />
    public PeopleWork? Read(SharedChoices shared, long seed, out string? problem)
    {
        CharacterBook book = session.Editor.Characters;
        problem = LinkFinder.ProblemWith(book, firstButton.PickedId, secondButton.PickedId);
        if (problem != null)
        {
            todayText.Text = "";
            ways.Fill(new List<LinkProposal>(), null);
            ShowNothing();
            search = null;
            return null;
        }

        LineSettings settings = new LineSettings(shared.Numbers, session.Names.Library, session.Names.PickedList, new SuccessionLaw(), PeopleAround.Nobody)
        {
            HouseLabel = shared.HouseLabel,
            Spouses = shared.Spouses,
        };
        LinkRequest request = new LinkRequest(book, firstButton.PickedId!, secondButton.PickedId!, settings, seed);
        SearchDone? known = search != null && search.IsFor(request) ? search : null;
        double? year = ways.ReadYear(known != null, out problem);
        if (problem != null)
        {
            ShowNothing();
            return null;
        }

        WhatIsChosen chosen = new WhatIsChosen(ways.Chosen, year, ways.Filter);
        TimedAttributes timed = session.Editor.Timed;
        return stop => Work(request, known, chosen, timed, stop);
    }

    // What the user chose in the list: read before the work, which runs beside the window.
    private sealed record WhatIsChosen(LinkIdea? Idea, double? Year, LinkFilter Filter);

    // Runs beside the app: the list when it is not known yet, the link chosen, and what it contradicts.
    private static MadeLink Work(LinkRequest request, SearchDone? known, WhatIsChosen chosen, TimedAttributes timed, CancellationToken stop)
    {
        SearchDone done = known ?? new SearchDone(request, LinkFinder.Find(request, stop));
        List<LinkProposal> shown = done.Found.Proposals.Where(chosen.Filter.Shows).ToList();
        bool stillThere = shown.Exists(proposal => proposal.Idea == chosen.Idea);
        LinkIdea? idea = stillThere ? chosen.Idea : shown.FirstOrDefault()?.Idea;
        LinkMade? link = idea == null ? null : LinkMaker.Make(request, idea, stillThere ? chosen.Year : null, stop);
        List<string> contradicted = link == null
            ? new List<string>()
            : ContradictedSuccessions.OfNewLink(request.Book, link.Preview, timed, new[] { request.FirstId, request.SecondId }, stop);
        return new MadeLink(done, idea, link, contradicted) { FirstPersonId = request.FirstId, Question = QuestionAbout(contradicted) };
    }

    // The list, and the people, settings and map it was made for.
    private sealed record SearchDone(LinkRequest Request, LinksFound Found)
    {
        // Compared without the seed. The name lists do not change what is possible.
        public bool IsFor(LinkRequest other)
        {
            return ReferenceEquals(Request.Book, other.Book) && Request.FirstId == other.FirstId && Request.SecondId == other.SecondId
                && Request.Settings.Numbers == other.Settings.Numbers;
        }
    }

    private sealed record MadeLink(SearchDone Search, LinkIdea? Idea, LinkMade? Link, IReadOnlyList<string> Contradicted)
        : PeopleMade(Link?.Additions ?? new BookAdditions(), Link?.Preview ?? Search.Request.Book);

    private static KeepQuestion? QuestionAbout(IReadOnlyList<string> contradicted)
    {
        if (contradicted.Count == 0)
        {
            return null;
        }

        int more = contradicted.Count - MostListed;
        return new KeepQuestion("This link contradicts the map",
            "With this link, somebody else should have inherited " + (contradicted.Count == 1 ? "this office:" : "these offices:") + "\n\n" + string.Join("\n", contradicted.Take(MostListed).Select(one => "• " + one))
            + (more > 0 ? "\n• and " + more + " more" : "") + "\n\nWhatever you choose, the holders on the map stay the same."
            + "\n\nKeep this link: it is added to the map. World > Succession risks can then show that somebody was passed over."
            + "\n\nCancel: nothing is added, and you can choose another way.",
            "Keep this link");
    }

    /// <inheritdoc />
    public string Show(PeopleMade made)
    {
        MadeLink link = (MadeLink)made;
        search = link.Search;
        LinksFound found = link.Search.Found;
        CharacterBook map = link.Search.Request.Book;
        todayText.Text = found.Today == null ? "Today: no link is known between them." : "Today: " + found.Today.Words + ".";
        ways.Fill(found.Proposals, link.Idea, found.WhyNoWedding.Length == 0 || found.Today?.Steps == 1 ? "" : "They cannot marry each other: " + found.WhyNoWedding);
        if (link.Link == null)
        {
            ShowNothing();
            return found.Proposals.Count == 0 ? NothingFound(found)
                : link.Idea == null ? "No way of this kind: change the filters."
                : "These people could not be made: try again, or choose another year.";
        }

        LinkMade done = link.Link;
        ways.ShowNewPeople(done.Idea, done.Additions.People.Count);
        Dictionary<string, string> marks = done.Additions.People.ToDictionary(person => person.Id, person => "new");
        marks[done.Link.PathIds[0]] = "chosen";
        marks[done.Link.PathIds[^1]] = "chosen";
        IEnumerable<Character> onTheWay = done.Link.PathIds.Select(id => done.Preview.Find(id)!);
        FamilyTreeGrowth growth = PeoplePicture.With(new FamilyTreeGrowth(done.Link.PathIds[0]), onTheWay.Concat(done.Additions.People));
        picture.ShowTree(new TreeToShow(done.Preview, growth, 1, 1, marks, done.Link.PathIds[0]));
        picture.Summary = done.Sentence;
        changes.ItemsSource = LinkChanges.InWords(map, done.Preview, done.Additions);
        string warning = link.Contradicted.Count == 0 ? "" : "This link contradicts " + CountWords.Of(link.Contradicted.Count, "succession") + " of the map. ";
        return warning + string.Join(" ", done.Notes);
    }

    private static string NothingFound(LinksFound found)
    {
        return found.Today != null ? "No closer link was found: they are close relatives already, or their years or dynasties allow none."
            : "No way to link them was found: their years or their dynasties allow none.";
    }

    private void ShowNothing()
    {
        picture.ShowTree(null);
        picture.Summary = "";
        changes.ItemsSource = null;
    }

    /// <inheritdoc />
    public void Follow()
    {
        firstButton.Follow(NameOf);
        secondButton.Follow(NameOf);
    }

    /// <inheritdoc />
    public void Remember(bool kept)
    {
        session.Generator.Linked = new[] { firstButton.PickedId, secondButton.PickedId }.OfType<string>().ToList();
    }
}
