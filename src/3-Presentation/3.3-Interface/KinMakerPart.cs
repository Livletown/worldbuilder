// KinMakerPart.cs (subset 3.3 Interface)
//
// WHAT: "Generate people > People > The family around them" (IPeopleMaker.cs): tick
// boxes for the relatives wanted around each person picked: husband or wife, children,
// brothers and sisters, uncles and aunts, cousins. The work is done by
// KinMaker (subset 1.23).
//
// WHY TICK BOXES AND NOT ALL AT ONCE: the project owner's choice. Most of the time a
// ruler needs a wife and two brothers, not forty cousins.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.Relatives;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the relatives around people (see the file header).</summary>
internal sealed class KinMakerPart : IPeopleMaker
{
    private static readonly string[] SideWords = { "Both sides", "The father's side", "The mother's side" };

    private readonly EditingSession session;
    private readonly GeneratorMemory memory;
    private readonly List<string> peopleIds;
    private readonly PeoplePicker picker;
    private readonly List<(KinKinds Kind, CheckBox Box)> kindBoxes = new List<(KinKinds Kind, CheckBox Box)>();
    private readonly ComboBox sideBox = new ComboBox { Width = 200, ItemsSource = SideWords };
    private readonly Control sideLine;
    private readonly ListBox list = PersonLine.MakeList();
    private readonly PeoplePicture picture;

    /// <summary>Creates the maker.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    /// <param name="people">The people around whom relatives are made; this list is changed by the user.</param>
    public KinMakerPart(EditingSession session, Window window, List<string> people)
    {
        this.session = session;
        memory = session.Generator;
        peopleIds = people;
        picker = new PeoplePicker(session, window, people, person => PersonLine.Of(session.Editor.Characters, person), "Nobody yet: add the people whose relatives you want.");
        picker.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
        picture = new PeoplePicture(session, null, list);
        sideBox.SelectedIndex = (int)memory.Side;
        sideLine = LineageNumbersPanel.Line("On", sideBox);
        Parts = new (string Name, Control[] Content)[] { ("People", MakePart()) };
        ShowWhatApplies();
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
        get { return "Generate relatives"; }
    }

    /// <summary>The picker (for tests).</summary>
    internal PeoplePicker Picker
    {
        get { return picker; }
    }

    private Control[] MakePart()
    {
        List<Control> part = new List<Control>
        {
            new TextBlock { Text = "Around whom", FontWeight = FontWeight.SemiBold },
            picker,
            InfoButton.Beside(new TextBlock { Text = "Which relatives", FontWeight = FontWeight.SemiBold, Margin = new Avalonia.Thickness(0, 8, 0, 0) },
                "Each couple gets as many children as Lives says, those already on the map included: doing it twice adds nobody. "
                + "Parents who are not on the map are made when a brother or an uncle needs them. The people already there keep their years, their marriages and their dynasty."),
        };
        AddKind(part, KinKinds.Spouse, "Husband or wife");
        AddKind(part, KinKinds.Children, "Children");
        AddKind(part, KinKinds.Siblings, "Brothers and sisters");
        AddKind(part, KinKinds.UnclesAndAunts, "Uncles and aunts");
        AddKind(part, KinKinds.Cousins, "Cousins");
        part.Add(sideLine);
        return part.ToArray();
    }

    private void AddKind(List<Control> part, KinKinds kind, string words)
    {
        CheckBox box = new CheckBox { Content = words, IsChecked = memory.Kinds.HasFlag(kind) };
        box.IsCheckedChanged += (sender, e) => ShowWhatApplies();
        kindBoxes.Add((kind, box));
        part.Add(box);
    }

    private KinKinds KindsNow()
    {
        KinKinds kinds = KinKinds.None;
        foreach ((KinKinds kind, CheckBox box) in kindBoxes)
        {
            kinds |= box.IsChecked == true ? kind : KinKinds.None;
        }

        return kinds;
    }

    // The side only counts for the parents' families.
    private void ShowWhatApplies()
    {
        sideLine.IsVisible = (KindsNow() & (KinKinds.UnclesAndAunts | KinKinds.Cousins)) != KinKinds.None;
    }

    /// <inheritdoc />
    public PeopleWork? Read(SharedChoices shared, long seed, out string? problem)
    {
        KinKinds kinds = KindsNow();
        problem = peopleIds.Count == 0 ? "Add at least one person." : kinds == KinKinds.None ? "Tick at least one kind of relative." : null;
        if (problem != null)
        {
            picture.ShowTree(null);
            picture.Summary = "";
            return null;
        }

        LineSettings settings = new LineSettings(shared.Numbers, session.Names.Library, session.Names.PickedList, new SuccessionLaw(), PeopleAround.Nobody) { HouseLabel = shared.HouseLabel };
        KinRequest request = new KinRequest(session.Editor.Characters, peopleIds.ToArray(), kinds, (KinSide)Math.Max(0, sideBox.SelectedIndex), settings, seed);
        return stop => new MadeKin(KinMaker.Make(request, stop), request.PersonIds[0]);
    }

    private sealed record MadeKin(KinResult Result, string AroundId) : PeopleMade(Result.Additions, Result.Preview);

    /// <inheritdoc />
    public string Show(PeopleMade made)
    {
        MadeKin kin = (MadeKin)made;
        Dictionary<string, string> marks = new Dictionary<string, string>();
        foreach (Character person in kin.Additions.People)
        {
            marks[person.Id] = "new";
        }

        foreach (string id in peopleIds)
        {
            marks[id] = "chosen";
        }

        // Two generations up and one down: enough for cousins, who stand beside the person.
        FamilyTreeGrowth growth = PeoplePicture.With(new FamilyTreeGrowth(kin.AroundId), kin.Additions.People);
        picture.ShowTree(new TreeToShow(kin.Preview, growth, 1, 1, marks, kin.AroundId));
        PersonLine.Fill(list, kin.Preview, kin.Additions.People);
        picture.Summary = kin.Additions.People.Count == 0
            ? "These families are full already: nobody to add."
            : PeoplePicture.PeopleWords(kin.Additions.People.Count) + " to add around " + PeoplePicture.PeopleWords(peopleIds.Count);
        return string.Join(" ", kin.Result.Notes);
    }

    /// <inheritdoc />
    public void Follow()
    {
        picker.Follow();
    }

    /// <inheritdoc />
    public void Remember(bool kept)
    {
        memory.Kinds = KindsNow();
        memory.Side = (KinSide)Math.Max(0, sideBox.SelectedIndex);
    }
}
