// FamiliesMakerPart.cs (subset 3.3 Interface)
//
// WHAT: two of the ways of "Generate people" (IPeopleMaker.cs), which share their
// boxes and their generators (this was the window "Generate families"):
//   - "Families married at random": new families only;
//   - "Their descendants": the descendants of people of the map, and new
//     families to marry them if one wants.
// Its parts, one for each question:
//       Families / Ancestors  who begins the families  (FamiliesMakerPartAncestors.cs)
//       Marriages             who marries whom         (FamiliesMakerPartMarriages.cs)
//
// TWO GENERATORS: with one ancestor and no new family, the
// descendants of one couple are made (LineageGenerator), and each person can
// be locked (FamiliesMakerPartOne.cs). Else the families advance
// together and marry each other (FamilySetGenerator,
// FamiliesMakerPartSeveral.cs); there are no locks then, because each
// person is tied to the forebears of both spouses: keeping one would soon
// keep almost everyone. Seeds noted in earlier versions stay valid in both.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes families and descendants (see the file header).</summary>
internal sealed partial class FamiliesMakerPart : IPeopleMaker
{
    private readonly EditingSession session;
    private readonly Window window;
    private readonly LineageNumbersPanel numbers;
    private readonly bool atRandom;

    // What the preview shows: one family or several (the other is null).
    private GeneratedFamily? family;
    private FamilySet? families;
    private bool giveDynastyBefore = true;  // see Read

    /// <summary>Creates the maker.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    /// <param name="numbers">The numbers of "Lives", shared by every maker.</param>
    /// <param name="ancestors">The people of the map who each begin a family; this list is changed by the user.</param>
    /// <param name="atRandom">True for new families only, false to begin with people of the map.</param>
    public FamiliesMakerPart(EditingSession session, Window window, LineageNumbersPanel numbers, List<string> ancestors, bool atRandom)
    {
        this.session = session;
        this.window = window;
        this.numbers = numbers;
        this.atRandom = atRandom;
        ancestorIds = ancestors;
        ancestorPicker = new PeoplePicker(session, window, ancestors, DescribeAncestor, "Nobody yet: add the people whose descendants you want.");
        ancestorPicker.Changed += (sender, e) => AncestorsChanged();
        mapFamilies = new MapFamilyPicker(session.Editor.Characters);
        picture = new PeoplePicture(session, null, MakePreviewArea(), treeFirst: false);  // FamiliesMakerPartOne.cs
        Parts = new (string Name, Control[] Content)[]
        {
            (atRandom ? "Families" : "Ancestors", MakeAncestorsPart()),  // FamiliesMakerPartAncestors.cs
            ("Marriages", MakeMarriagesPart()),                          // FamiliesMakerPartMarriages.cs
        };
        SuggestForAncestors();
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
        get { return atRandom ? "Generate families" : "Generate descendants"; }
    }

    /// <summary>The descendants of the one ancestor in the preview, or null when it shows several families.</summary>
    internal GeneratedFamily? Family
    {
        get { return family; }
    }

    /// <summary>The several families in the preview, or null when it shows one ancestor's.</summary>
    internal FamilySet? Families
    {
        get { return families; }
    }

    // What the work gives: one family or several, and a remark about the names of the dynasties founded.
    private sealed record MadeFamilies(BookAdditions Additions, CharacterBook Preview, GeneratedFamily? One, FamilySet? Several, string DynastyNote)
        : PeopleMade(Additions, Preview);

    /// <inheritdoc />
    public PeopleWork? Read(SharedChoices shared, long seed, out string? problem)
    {
        FamilySetRequest? request = ReadRequest(shared, seed, out problem);  // FamiliesMakerPartMarriages.cs
        if (request == null)
        {
            return null;
        }

        mapFamilies.ShowFree(session.Editor.Characters, request.Settings.Checked().MarriageAgeMin);

        // Locked people already belong to the dynasties of the try before.
        bool give = giveDynasty.IsChecked == true;
        if (give != giveDynastyBefore)
        {
            locked.Clear();
            giveDynastyBefore = give;
        }

        List<FoundedDynasty>? founded = locked.Count > 0 && give ? new List<FoundedDynasty>(foundedBefore) : null;
        double shown = CharactersWindow.ShownNumber(session.Editor) ?? 0;
        GeneratedFamily? previous = family;
        List<string> kept = new List<string>(locked);
        return stop => Make(request, founded, give, shown, previous, kept);
    }

    // Runs beside the app: reads nothing of the window.
    private static MadeFamilies Make(FamilySetRequest request, List<FoundedDynasty>? founded, bool give, double shown, GeneratedFamily? previous, List<string> kept)
    {
        List<FoundedDynasty> dynasties = founded ?? new List<FoundedDynasty>();
        string note = "";
        if (give && founded == null)
        {
            (_, dynasties, note) = AncestorCouples.FoundDynasties(request);
        }

        request = request.On(FoundedDynasty.AddTo(request.Book, dynasties));
        List<AncestorCouple> couples = AncestorCouples.Of(request.Book, request.AncestorIds);
        if (couples.Count == 1 && request.Families == 0)
        {
            GeneratedFamily one = LineageGenerator.Generate(OneFamilyRequest(request, couples[0].Founder.Id, shown, previous, kept));  // FamiliesMakerPartOne.cs
            BookAdditions made = new BookAdditions { Founded = dynasties, Lineages = one.Lineages, People = one.People, Marriages = one.Marriages };
            return new MadeFamilies(made, one.Preview, one, null, note) { FirstPersonId = one.FounderId };
        }

        FamilySet set = FamilySetGenerator.Generate(request);
        BookAdditions all = new BookAdditions { Founded = dynasties, Lineages = set.Lineages(), People = set.People, Marriages = set.Marriages };
        return new MadeFamilies(all, set.Preview, null, set, note) { FirstPersonId = set.Families[0].FounderId };
    }

    /// <inheritdoc />
    public string Show(PeopleMade made)
    {
        MadeFamilies shown = (MadeFamilies)made;
        family = shown.One;
        families = shown.Several;
        foundedBefore = shown.Additions.Founded;
        if (family != null)
        {
            ShowOne(family);
        }
        else
        {
            ShowSeveral(families!);
        }

        string note = family?.Note ?? families!.Note;
        return (note + " " + shown.DynastyNote).Trim();
    }

    /// <inheritdoc />
    public void Follow()
    {
        ancestorPicker.Follow();
        ShowUndatedLine();  // FamiliesMakerPartAncestors.cs
        SuggestForAncestors();
    }

    /// <inheritdoc />
    public void Remember(bool kept)
    {
        // Nothing of its own: the numbers are remembered by the window.
    }
}
