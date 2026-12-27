// LineSettings.cs
//
// WHAT: the choices shared by everything that makes a line of heads: the
// numbers of the people (lifespans, marriage ages), their names, the law that
// says who inherits, and how many relatives stand around each head.
//
// WHY SO FEW RELATIVES: the project owner's wish: people AROUND the rulers,
// not hundreds of cousins. A brother of a ruler is made, his own family is not.

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>Who is made around each head of a line.</summary>
public enum PeopleAround
{
    /// <summary>Only the heads themselves (and the few relatives an event needs).</summary>
    Nobody,

    /// <summary>Their husbands and wives too.</summary>
    Spouses,

    /// <summary>Their husbands and wives, and all their children.</summary>
    SpousesAndChildren,
}

/// <summary>What a line of heads is made from (see the file header).</summary>
/// <param name="Numbers">Lifespans, marriage ages, children... (the settings of "Generate descendants").</param>
/// <param name="Names">The name lists of this computer.</param>
/// <param name="PickedList">The name list picked by hand, or null to let the app choose for each person.</param>
/// <param name="Law">Who inherits.</param>
/// <param name="Around">Who is made around each head.</param>
public sealed record LineSettings(LineageSettings Numbers, NameLibrary Names, NameList? PickedList, SuccessionLaw Law, PeopleAround Around)
{
    /// <summary>The word in front of the name of a new dynasty, for example "House" ("" for none).</summary>
    public string HouseLabel { get; init; } = "House";

    /// <summary>Whether husbands and wives come from a dynasty, and which one.</summary>
    public SpouseChoices Spouses { get; init; } = SpouseChoices.WithoutDynasty;

    /// <summary>How new dynasties are named, and whose dynasty their children join: the mother's where women come first.</summary>
    internal DynastyNaming Naming
    {
        get { return new DynastyNaming(Names, PickedList, HouseLabel, PreferredSex == Sex.Female ? LineageRule.Mother : LineageRule.Father); }
    }

    /// <summary>The age from which an heir is a grown-up: the youngest marriage age, or the law's own age when it is higher.</summary>
    public int GrownUpAge
    {
        get { return Math.Max(Numbers.MarriageAgeMin, Law.YoungestAge); }
    }

    /// <summary>
    /// A "few years" for these people: a quarter of childhood, so 4 years for
    /// humans and 25 for elves. A reign shorter than this looks odd.
    /// </summary>
    public int FewYears
    {
        get { return Math.Max(1, Numbers.MarriageAgeMin / 4); }
    }

    /// <summary>The sex the law puts first, or null when men and women are alike.</summary>
    public Sex? PreferredSex
    {
        get
        {
            return Law.Sexes switch
            {
                SuccessionSexes.MenFirst or SuccessionSexes.MenOnly => Sex.Male,
                SuccessionSexes.WomenFirst or SuccessionSexes.WomenOnly => Sex.Female,
                _ => null,
            };
        }
    }
}
