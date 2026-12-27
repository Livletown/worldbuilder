// ThroneMakerPart.cs (subset 3.3 Interface)
//
// WHAT: "Generate people > A throne" (IPeopleMaker.cs). Its two parts:
//   Throne  which office, between which years, who rules first, the law, and
//           how many relatives stand around the rulers (this file);
//   Events  what happens (ThroneMakerPartEvents.cs).
// Its picture: the reigns along the years (ReignBar.cs) above the family tree of
// the rulers. The work is done by ThroneMaker (subset 1.21).
//
// WHAT IT PROPOSES: the first years in which the office is free; the heir of the last
// holder when there is one, else a new dynasty; the law saved with the office.
// So with one click an office without rulers gets them.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the rulers of a throne (see the file header).</summary>
internal sealed partial class ThroneMakerPart : IPeopleMaker
{
    private static readonly string[] AroundWords = { "Nobody", "Husbands and wives", "Husbands, wives and children" };
    private static readonly string[] FirstWords = { "The founder of a new dynasty", "The heir of the last one", "A person of the map" };

    private readonly EditingSession session;
    private readonly Window window;
    private readonly GeneratorMemory memory;
    private readonly ComboBox officeBox = new ComboBox { Width = 250, IsTextSearchEnabled = true };
    private readonly TextBox titleBox = new TextBox { PlaceholderText = "Title of the ruler", Width = 160 };
    private readonly TextBox fromBox = new TextBox { PlaceholderText = "First year", Width = 80 };
    private readonly TextBox untilBox = new TextBox { PlaceholderText = "Last year", Width = 80 };
    private readonly ComboBox firstBox = new ComboBox { Width = 250, ItemsSource = FirstWords };
    private readonly TextBox dynastyBox = new TextBox { PlaceholderText = "A name from your lists", Width = 250 };
    private readonly PickButton personButton;
    private readonly ComboBox aroundBox = new ComboBox { Width = 250, ItemsSource = AroundWords };
    private readonly CheckBox stillRulesBox = new CheckBox { Content = "The last one still rules" };
    private readonly SuccessionLawBoxes lawBoxes;
    private readonly CheckBox saveLawBox = new CheckBox { Content = "Save this law with the office", IsChecked = true };
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly ListBox list = PersonLine.MakeList();
    private readonly ReignBar bar;
    private readonly PeoplePicture picture;
    private readonly Button nextHolderButton = new Button { Content = "Only the next holder..." };
    private readonly Control titleLine;
    private readonly Control dynastyLine;
    private readonly Control personLine;
    private ThroneOffice? office;  // the one shown, whose plan is in the boxes
    private ThroneRequest? asked;  // the last request read, for the events' suggestions
    private bool filling;

    /// <summary>Creates the maker, on the office used last or the first one.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    public ThroneMakerPart(EditingSession session, Window window)
    {
        this.session = session;
        this.window = window;
        memory = session.Generator;
        personButton = new PickButton("Choose a person...", ChoosePersonAsync);
        personButton.Changed += (sender, e) => Tell();
        lawBoxes = new SuccessionLawBoxes(() => LineageSettings.Medieval.MarriageAgeMin);
        lawBoxes.Changed += (sender, e) => Tell();
        bar = new ReignBar(id => picture!.GoTo(id), GoToEvent);
        picture = new PeoplePicture(session, bar, list);
        titleLine = LineageNumbersPanel.Line("Title of the ruler", titleBox, "This state has no head of state yet: this office is added with its rulers.");
        dynastyLine = LineageNumbersPanel.Line("Name of the dynasty", dynastyBox);
        personLine = LineageNumbersPanel.Line("Who", personButton);
        officeBox.SelectionChanged += (sender, e) => OnOfficeChosen();
        firstBox.SelectionChanged += (sender, e) => ShowWhatApplies();
        Parts = new (string Name, Control[] Content)[] { ("Throne", MakeThronePart()), ("Events", MakeEventsPart()) };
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
        get { return "Generate rulers"; }
    }

    /// <summary>The history shown, or null (for tests).</summary>
    internal ThroneHistory? History { get; private set; }

    /// <summary>The offices offered (for tests).</summary>
    internal ComboBox OfficeBox
    {
        get { return officeBox; }
    }

    /// <summary>The picture (for tests).</summary>
    internal PeoplePicture Picture
    {
        get { return picture; }
    }

    private Control[] MakeThronePart()
    {
        StackPanel years = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        years.Children.Add(fromBox);
        years.Children.Add(new TextBlock { Text = "to", VerticalAlignment = VerticalAlignment.Center });
        years.Children.Add(untilBox);
        ToolTip.SetTip(nextHolderButton, "Choose the next holder yourself, in the line of succession.");
        nextHolderButton.Click += (sender, e) =>
        {
            if (office is { IsNew: false })
            {
                NextHolderWindow.Open(window, session, office.Office.Id, message => { });
            }
        };
        return new Control[]
        {
            LineageNumbersPanel.Line("Office", officeBox, "The throne whose rulers are made. A state without a head of state is offered too: its office is then added."),
            titleLine,
            LineageNumbersPanel.Line("Years", years, "The first ruler begins in the first year. Several rulers follow each other until the last one, by the law below, unless an event says otherwise."),
            problemText,
            LineageNumbersPanel.Line("The first ruler", firstBox),
            dynastyLine,
            personLine,
            LineageNumbersPanel.Line("People around rulers", aroundBox, "Who is made besides the rulers. The events add the relatives they need. For more relatives of one ruler, start from People."),
            InfoButton.Beside(stillRulesBox, "Ticked: the last ruler goes on after the last year. Not ticked: they die in it."),
            new TextBlock { Text = "Succession law", FontWeight = FontWeight.SemiBold, Margin = new Avalonia.Thickness(0, 6, 0, 0) },
            lawBoxes,
            InfoButton.Beside(saveLawBox, "Next holder and Succession risks then use this law for this office."),
            nextHolderButton,
        };
    }

    /// <inheritdoc />
    public void Follow()
    {
        List<ThroneOffice> offices = ThroneOffices.Of(session.Editor.Attributes, session.Editor.Characters);
        string? before = office?.Office.Id ?? memory.OfficeId;
        filling = true;
        officeBox.ItemsSource = offices;
        int place = offices.FindIndex(one => one.Office.Id == before);
        officeBox.SelectedIndex = place >= 0 ? place : offices.Count > 0 ? 0 : -1;
        filling = false;
        ThroneOffice? now = officeBox.SelectedItem as ThroneOffice;
        if (now?.Office.Id != office?.Office.Id)
        {
            ShowOffice(now);
        }
        else
        {
            office = now;  // its name or its law may have changed
        }

        personButton.Follow(NameOfPerson);
        FollowEvents();  // ThroneMakerPartEvents.cs
        ShowWhatApplies();
    }

    private string? NameOfPerson(string id)
    {
        CharacterBook book = session.Editor.Characters;
        return book.Find(id) is Character person ? book.WholeNameOf(person) : null;
    }

    private void OnOfficeChosen()
    {
        if (!filling)
        {
            Remember(kept: false);
            ShowOffice(officeBox.SelectedItem as ThroneOffice);
        }
    }

    // Puts the plan of an office in the boxes: the one remembered, or a new one.
    private void ShowOffice(ThroneOffice? shown)
    {
        office = shown;
        if (shown == null)
        {
            return;
        }

        ThronePlan plan = memory.Thrones.GetValueOrDefault(shown.Office.Id) ?? UsualPlan(shown);
        filling = true;
        titleBox.Text = plan.NewOffice?.Name ?? shown.Office.Name;
        fromBox.Text = plan.From.ToString(CultureInfo.InvariantCulture);
        untilBox.Text = plan.Until.ToString(CultureInfo.InvariantCulture);
        firstBox.SelectedIndex = (int)plan.First;
        dynastyBox.Text = plan.FirstDynastyName;
        personButton.PickedId = plan.FirstPersonId;
        personButton.Follow(NameOfPerson);
        aroundBox.SelectedIndex = (int)memory.Around;
        stillRulesBox.IsChecked = plan.LastStillRules;
        lawBoxes.Show(shown.Office.Law);
        saveLawBox.IsChecked = plan.SaveLaw;
        ShowEvents(plan.Events);
        filling = false;
        ShowWhatApplies();
    }

    private ThronePlan UsualPlan(ThroneOffice shown)
    {
        CharacterBook book = session.Editor.Characters;
        double? date = CharactersWindow.ShownNumber(session.Editor);
        (double from, double until) = ThroneYears.Propose(book, shown.Office.Id, date);
        bool heir = book.HoldingsOf(shown.Office.Id).Any(holding => holding.Start < from);
        return new ThronePlan(shown.Office.Id, from, until)
        {
            First = heir ? FirstRuler.HeirOfTheLast : FirstRuler.NewDynasty,
            LastStillRules = until == date,  // the history reaches the present of the map
            SaveLaw = true,
        };
    }

    private void ShowWhatApplies()
    {
        titleLine.IsVisible = office?.IsNew == true;
        nextHolderButton.IsVisible = office?.IsNew == false;
        dynastyLine.IsVisible = firstBox.SelectedIndex == (int)FirstRuler.NewDynasty;
        personLine.IsVisible = firstBox.SelectedIndex == (int)FirstRuler.PersonOfMap;
    }

    private async Task<(string Id, string Words)?> ChoosePersonAsync()
    {
        string? id = await CharacterChooserWindow.ChooseAsync(window, "Who rules first?", CharacterList.MakeChooser(session, null));
        Character? person = session.Editor.Characters.Find(id);
        return person == null ? null : (person.Id, session.Editor.Characters.WholeNameOf(person));
    }

    // The plan in the boxes, or null with a problem.
    private ThronePlan? ReadPlan(out string? problem)
    {
        problem = null;
        if (office == null)
        {
            problem = "This map has no state yet: make one with World > States..., then its rulers here.";
            return null;
        }

        if (!TypedYear.TryRead(fromBox, out double from) || !TypedYear.TryRead(untilBox, out double until))
        {
            problem = "The years must be numbers, for example 1032.";
            return null;
        }

        StateFunction? made = office.IsNew ? ThroneOffices.Made(office, titleBox.Text ?? "") : null;
        return new ThronePlan(made?.Id ?? office.Office.Id, from, until)
        {
            NewOffice = made,
            First = (FirstRuler)Math.Max(0, firstBox.SelectedIndex),
            FirstDynastyName = (dynastyBox.Text ?? "").Trim(),
            FirstPersonId = personButton.PickedId,
            LastStillRules = stillRulesBox.IsChecked == true,
            SaveLaw = saveLawBox.IsChecked == true,
            Events = EventsNow(),
        };
    }

    /// <inheritdoc />
    public PeopleWork? Read(SharedChoices shared, long seed, out string? problem)
    {
        ThronePlan? plan = ReadPlan(out problem);
        if (plan != null)
        {
            PeopleAround around = (PeopleAround)Math.Max(0, aroundBox.SelectedIndex);
            LineSettings settings = new LineSettings(shared.Numbers, session.Names.Library, session.Names.PickedList, lawBoxes.Law, around) { HouseLabel = shared.HouseLabel };
            asked = new ThroneRequest(session.Editor.Characters, plan, settings, seed);
            problem = ThroneCheck.Problem(asked);
            ShowEventProblems(asked);
        }

        problemText.Text = problem;
        problemText.IsVisible = problem != null;
        if (problem != null)
        {
            return null;
        }

        ThroneRequest request = asked!;
        return stop => new MadeThrone(ThroneMaker.Make(request, stop), request.Plan);
    }

    // What the work gives: the history, with the plan it was made for.
    private sealed record MadeThrone(ThroneHistory History, ThronePlan Plan) : PeopleMade(History.Additions, History.Preview);

    /// <inheritdoc />
    public string Show(PeopleMade made)
    {
        MadeThrone throne = (MadeThrone)made;
        ThroneHistory history = throne.History;
        ThronePlan plan = throne.Plan;
        History = history;
        ShowOutcomes(history.Outcomes);
        bar.Show(history, plan.From, plan.Until);
        PersonLine.Fill(list, history.Preview, history.Additions.People);
        string? first = history.Spans.FirstOrDefault(span => span.Rules)?.PersonId;
        picture.ShowTree(first == null ? null : new TreeToShow(history.Preview, PeoplePicture.With(FamilyTreeGrowth.OfOffice(plan.OfficeId), history.Additions.People), 0, 0,
            SuccessionFamilies.MarksOf(history.Preview, plan.OfficeId), first));
        int rulers = history.Spans.Where(span => span.Rules).Select(span => span.PersonId).Distinct().Count();
        int claimants = history.Spans.Where(span => !span.Rules).Select(span => span.PersonId).Distinct().Count();
        picture.Summary = CountWords.Of(rulers, "ruler") + (claimants == 0 ? "" : ", " + CountWords.Of(claimants, "claimant"))
            + ", " + PeoplePicture.PeopleWords(history.Additions.People.Count) + " to add";
        int failed = history.Outcomes.Count(outcome => !outcome.Worked);
        string events = failed == 0 ? "" : CountWords.Of(failed, "event") + " could not happen: see Events. ";
        return events + string.Join(" ", history.Notes);
    }

    /// <inheritdoc />
    public void Remember(bool kept)
    {
        if (office == null)
        {
            return;
        }

        memory.OfficeId = office.Office.Id;
        memory.Around = (PeopleAround)Math.Max(0, aroundBox.SelectedIndex);
        ThronePlan? plan = ReadPlan(out _);
        if (kept || plan == null)
        {
            memory.Thrones.Remove(office.Office.Id);
        }
        else
        {
            memory.Thrones[office.Office.Id] = plan;
        }
    }

    private void Tell()
    {
        if (!filling)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
