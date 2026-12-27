// KinMakerTests.cs
//
// WHAT: the relatives made around people of the map (subset 1.24): each kind that is
// ticked, parents made only when needed, nothing taken from the map, and
// possible dates, for many seeds.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Relatives;
using Xunit;

namespace Worldbuilder.Model.Tests.RelativeTests;

public sealed class KinMakerTests
{
    private const KinKinds Everyone = KinKinds.Spouse | KinKinds.Children | KinKinds.Siblings | KinKinds.UnclesAndAunts | KinKinds.Cousins;

    private static Character Person(string id, Sex sex, double? birth, double? death)
    {
        return new Character(id, id)
        {
            Sex = sex,
            Birth = birth == null ? CharacterDate.Unknown : new CharacterDate(birth, ""),
            Death = death == null ? CharacterDate.Unknown : new CharacterDate(death, ""),
            LineageId = "ln-a",
        };
    }

    private static CharacterBook Map()
    {
        Character[] people =
        {
            Person("alone", Sex.Male, 1000, 1060),
            Person("undated", Sex.Male, null, null),
            Person("mother", Sex.Female, 1000, 1050),
            Person("halfknown", Sex.Female, 1025, null) with { MotherId = "mother" },
            Person("natural", Sex.Male, 1027, 1090) with { MotherId = "mother", OutOfWedlock = true },
        };
        return new CharacterBook(people, new List<Marriage>(), new[] { new Lineage("ln-a", "Ash", new MapColour(1, 2, 3)) });
    }

    private static KinResult Make(CharacterBook book, KinKinds kinds, long seed, KinSide side = KinSide.Both, params string[] ids)
    {
        LineSettings settings = new LineSettings(LineageSettings.Medieval, NameLibrary.Empty, null, new SuccessionLaw(), PeopleAround.Nobody);
        return KinMaker.Make(new KinRequest(book, ids, kinds, side, settings, seed), TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Each_kind_gives_its_relatives()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            CharacterBook spouse = Make(Map(), KinKinds.Spouse, seed, KinSide.Both, "alone").Preview;
            Assert.Single(spouse.MarriagesOf("alone"));
            Assert.Equal(Map().Characters.Count + 1, spouse.Characters.Count);

            Assert.NotEmpty(Make(Map(), KinKinds.Children, seed, KinSide.Both, "alone").Preview.ChildrenOf("alone", false));

            CharacterBook siblings = Make(Map(), KinKinds.Siblings, seed, KinSide.Both, "alone").Preview;
            Assert.NotEmpty(siblings.SiblingsOf("alone"));
            Character father = siblings.Find(siblings.Find("alone")!.FatherId)!;
            Assert.Null(father.FatherId);  // no grandparents when nobody needs them
            Assert.Equal("ln-a", father.LineageId);

            CharacterBook cousins = Make(Map(), KinKinds.Cousins, seed, KinSide.Father, "alone").Preview;
            Character alone = cousins.Find("alone")!;
            Assert.NotEmpty(cousins.SiblingsOf(alone.FatherId!));
            Assert.Empty(cousins.SiblingsOf(alone.MotherId!));
        }
    }

    [Fact]
    public void The_people_of_the_map_only_receive_unknown_parents()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            KinResult result = Make(Map(), Everyone, seed, KinSide.Both, "alone", "halfknown", "natural", "undated");
            Assert.Contains(result.Notes, note => note.StartsWith("undated has no year of birth", System.StringComparison.Ordinal));
            Assert.Null(result.Preview.Find("natural")!.FatherId);
            Assert.NotNull(result.Preview.Find("halfknown")!.FatherId);
            Assert.Equal("mother", result.Preview.Find("halfknown")!.MotherId);
            foreach (Character before in Map().Characters)
            {
                Character after = result.Preview.Find(before.Id)!;
                Assert.Equal((before.Name, before.YearsText, before.LineageId), (after.Name, after.YearsText, after.LineageId));
            }

            foreach (Character person in result.Additions.People)
            {
                Character? mother = result.Preview.Find(person.MotherId);
                Character? father = result.Preview.Find(person.FatherId);
                Assert.True(mother == null || (person.Birth.Number - mother.Birth.Number is >= 16 and <= 45 && !(person.Birth.Number > mother.Death.Number)));
                Assert.True(father == null || (person.Birth.Number - father.Birth.Number >= 16 && !(person.Birth.Number > father.Death.Number + 1)));
            }

            CharacterEdit edit = new AddGeneratedPeopleCommand(result.Additions, "Generate relatives").Apply(Map());
            Assert.Null(edit.RefusalReason);
        }
    }

    [Fact]
    public void A_second_run_adds_no_new_parents()
    {
        CharacterBook book = Make(Map(), Everyone, 5, KinSide.Both, "alone").Preview;
        KinResult again = Make(book, Everyone, 6, KinSide.Both, "alone");
        Assert.Empty(again.Additions.Parents);
        Assert.Equal(book.Find("alone")!.FatherId, again.Preview.Find("alone")!.FatherId);
    }
}
