// ModelsTwentieth.cs
//
// WHAT: the models from 1914 to 1990 (see HistoricalModel.cs). The rules follow the pages
// named in ReadMore; the shares and the likings are rough estimates. The sources of
// the ages are in docs/steps/version-0.102.1.md.

using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using static Worldbuilder.Model.HistoricalElections.ModelParts;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Models from 1914 to 1990 (see the file header).</summary>
internal static class ModelsTwentieth
{
    /// <summary>The models, the oldest first.</summary>
    /// <returns>The list.</returns>
    public static List<HistoricalModel> All()
    {
        return new List<HistoricalModel> { Weimar(), Acerbo(), Spain(), SovietUnion(), SouthAfrica(), Lebanon() };
    }

    private static HistoricalModel Weimar()
    {
        return new HistoricalModel("weimar", "Germany, Weimar Republic", HistoricalEra.Twentieth, HistoricalPlace.Europe, 1928, "1919 to 1933")
        {
            Summary = "Women and men from the age of 20, one seat for 60,000 votes, and no threshold: up to fifteen parties sat in the Reichstag, and no majority lasted. The president, elected by all for seven years, could rule by decree.",
            Simplified = "The number of seats followed the number of votes: here, 500. In the second round of a presidential election, new candidates could still come.",
            ReadMore = Page("Reichstag_(Weimar_Republic)"),
            People = 63_000_000, Turnout = 78, Swings = 8,
            Traits = new[]
            {
                Trait(TraitRole.Wealth, "Work", ("Workers", 45), ("Unemployed", 7), ("Middle class", 28), ("Farmers", 20)), Trait(TraitRole.Religion, "Religion", ("Protestants", 65), ("Catholics", 35)), Ages(20, 25, 35, 60),
            },
            Parties = new[]
            {
                Party("Communists", 1, (Everybody, -0.5), ("Unemployed", 2), ("Workers", 1), ("Farmers", -1)), Party("Social Democrats", 6, (Everybody, 0.5), ("Workers", 1), ("Farmers", -1.5)),
                Party("Democrats", 2, (Everybody, -0.5), ("Middle class", 0.5)), Party("Centre", 5, ("Catholics", 2), ("Protestants", -3)), Party("People's Party", 3, (Everybody, -0.5), ("Middle class", 1)),
                Party("Nationalists", 0, ("Farmers", 1), ("Protestants", 0.5), ("Workers", -1)), Party("National Socialists", 8, (Everybody, -1), ("Unemployed", 0.5), ("Middle class", 0.5), ("Protestants", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("Reichstag", VotingSystem.Proportional, 500, 4) { VotingAge = 20, SittingAge = 25, Governs = true },
                new ModelOffice("President", VotingSystem.OneWinnerTwoRounds, 1, 7) { VotingAge = 20, SittingAge = 35 },
            },
        };
    }

    private static HistoricalModel Acerbo()
    {
        return new HistoricalModel("italy-1924", "Italy, Acerbo law", HistoricalEra.Twentieth, HistoricalPlace.Europe, 1924, "1923 to 1928")
        {
            Summary = "The list that came first, with a quarter of the votes, received two thirds of the seats: 356 of 535. The Fascists wrote this law, won with it amid violence, and no free election followed for twenty years.",
            Simplified = "Under a quarter of the votes, there was no bonus: here, the first list always has it. Violence and fraud are not simulated.",
            ReadMore = Page("Acerbo_Law"),
            People = 39_000_000, Turnout = 64, Swings = 7,
            Traits = new[] { Trait(TraitRole.Region, "Region", ("North", 45), ("Centre", 18), ("South and islands", 37)), Trait(TraitRole.Wealth, "Work", ("Workers and labourers", 55), ("Small farmers", 25), ("Middle class", 20)), Sexes(), Ages(21, 25, 60) },
            Parties = new[]
            {
                Party("Communists", 1, (Everybody, -1), ("Workers and labourers", 1)), Party("Socialists", 6, ("Workers and labourers", 1), ("South and islands", -1)), Party("People's Party", 5, ("Small farmers", 1)),
                Party("Liberals", 3, ("South and islands", 0.5), ("Middle class", 0.5)), Party("Fascists", 8, (Everybody, 2), ("Middle class", 1), ("Workers and labourers", -0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("Chamber of Deputies", VotingSystem.ProportionalWithBonus, 535, 5) { Bonus = 66.5, VotingAge = 21, SittingAge = 25, Governs = true, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Spain()
    {
        return new HistoricalModel("spain-1933", "Spain, Second Republic", HistoricalEra.Twentieth, HistoricalPlace.Europe, 1933, "1931 to 1939")
        {
            Summary = "The vote of women, from 1933, and a law that rewards alliances: in each province, the list that came first took most of the seats. A small change of the votes turned the whole parliament, three times in five years.",
            Simplified = "The reward was counted province by province: here, once for the whole country, for a single party instead of an alliance.",
            ReadMore = Page("1933_Spanish_general_election"),
            People = 24_000_000, Turnout = 67, Swings = 8,
            Traits = new[] { Trait(TraitRole.Religion, "Religion", ("Goes to church", 50), ("Seldom goes", 50)), Trait(TraitRole.Wealth, "Work", ("Labourers", 50), ("Small owners", 35), ("Rich", 15)), Trait(TraitRole.Region, "Region", ("Castile", 45), ("Andalusia", 25), ("Catalonia", 15), ("Basque Country", 5), ("Valencia", 10)), Ages(23, 60) },
            Parties = new[]
            {
                Party("Socialists", 1, ("Labourers", 1), ("Rich", -3), ("Goes to church", -1)), Party("Left Republicans", 4, ("Seldom goes", 1), ("Catalonia", 1)), Party("Radicals", 3, ("Small owners", 0.5), ("Valencia", 0.5)),
                Party("Catholic right", 0, ("Goes to church", 1.5), ("Seldom goes", -2), ("Rich", 1), ("Castile", 0.5)),
            },
            Offices = new[] { new ModelOffice("Congress of Deputies", VotingSystem.ProportionalWithBonus, 473, 4) { Bonus = 40, VotingAge = 23, Governs = true } },
        };
    }

    private static HistoricalModel SovietUnion()
    {
        return new HistoricalModel("soviet-union", "Soviet Union, 1937", HistoricalEra.Twentieth, HistoricalPlace.Europe, 1937, "1937 to 1989")
        {
            Summary = "One candidate per seat, chosen by the party. Everybody could vote, nearly everybody had to come, and 99 votes in 100 said yes. It shows what an election is without a choice.",
            Simplified = "A second party, liked by nobody, stands for the votes against. The chamber of the nationalities gave each republic as many seats; here, 25 each. One could be elected at 18 by the law of 1936, as here, then at 23 from 1945 and at 21 from 1977.",
            ReadMore = Page("1937_Soviet_Union_legislative_election"),
            People = 162_000_000, Turnout = 97, Swings = 0,
            Traits = new[]
            {
                Trait(TraitRole.Region, "Republic", ("Russia", 64), ("Ukraine", 18), ("Belarus", 3), ("Uzbekistan", 4), ("Kazakhstan", 4), ("Georgia", 2), ("Azerbaijan", 2), ("Armenia", 1), ("Turkmenistan", 1), ("Tajikistan", 1), ("Kyrgyzstan", 1)), Ages(18, 60),
            },
            Parties = new[] { Party("Communists and non-party people", 1, (Everybody, 3)), Party("Against", 11, (Everybody, -3)) },
            Offices = new[]
            {
                new ModelOffice("Soviet of the Union", VotingSystem.DistrictsOneRound, 569, 4) { VotingAge = 18, Governs = true, Compulsory = true },
                new ModelOffice("Soviet of Nationalities", VotingSystem.RegionsFirst, 0, 4) { SeatsEach = 25, SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, VotingAge = 18, Compulsory = true },
            },
        };
    }

    private static HistoricalModel SouthAfrica()
    {
        return new HistoricalModel("south-africa-1948", "South Africa, white vote", HistoricalEra.Twentieth, HistoricalPlace.Africa, 1948, "1910 to 1994")
        {
            Summary = "Four people in five had almost no voice: the voters were nearly all white. In 1948, the National Party won more seats with fewer votes, 70 against 65, and built apartheid.",
            Simplified = "In the Cape, some Coloured and Black men still voted in 1948; here, nobody but the Whites. The country districts were smaller than those of the towns, which helped the National Party. Whites voted from the age of 21, as here, and from 18 after 1958.",
            ReadMore = Page("1948_South_African_general_election"),
            People = 11_400_000, Turnout = 80, Swings = 1,
            Traits = new[]
            {
                Trait(TraitRole.Origin, "Origin", ("Black", 68.6), ("Afrikaans-speaking White", 12), ("English-speaking White", 8.8), ("Coloured", 8.1), ("Indian", 2.5)), Trait(TraitRole.Region, "Province", ("Cape", 39), ("Transvaal", 37), ("Natal", 17), ("Orange Free State", 7)), Ages(21, 60),
            },
            Parties = new[]
            {
                Party("Labour", 1, (Everybody, -2)), Party("United Party", 3, (Everybody, 0.5), ("English-speaking White", 1.5)), Party("National Party", 0, ("Afrikaans-speaking White", 2), ("English-speaking White", -3), ("Orange Free State", 0.5), ("Natal", -1)),
            },
            Offices = new[]
            {
                new ModelOffice("House of Assembly", VotingSystem.DistrictsOneRound, 150, 5) { SeatsBy = TraitRole.Region, VotingAge = 21, Governs = true, Franchise = Franchise.ByBirth, Voters = new[] { Only(TraitRole.Origin, "Afrikaans-speaking White", "English-speaking White") } },
            },
        };
    }

    private static HistoricalModel Lebanon()
    {
        return new HistoricalModel("lebanon", "Lebanon", HistoricalEra.Twentieth, HistoricalPlace.Asia, 1990, "since 1989")
        {
            Summary = "Every seat belongs to a religious community: 64 for the Christians, 64 for the Muslims and the Druze. The agreement that ended the civil war fixed the numbers, whatever the size of each community.",
            Simplified = "People vote in their district for candidates of every community: here, each community elects its own. The last census is from 1932, so the shares of the people are guesses.",
            ReadMore = Page("Parliament_of_Lebanon"),
            People = 3_500_000, Turnout = 48, Swings = 3,
            Traits = new[]
            {
                Trait(TraitRole.Religion, "Community", ("Sunni", 28), ("Shia", 29), ("Druze", 5), ("Alawite", 1), ("Maronite", 21), ("Greek Orthodox", 7), ("Greek Catholic", 4), ("Armenian Orthodox", 3), ("Other Christians", 2)), Ages(21, 25, 60),
            },
            Parties = new[]
            {
                Party("Christian parties", 3, (Everybody, -3), ("Maronite", 3), ("Greek Orthodox", 2), ("Greek Catholic", 2), ("Armenian Orthodox", 2), ("Other Christians", 2)), Party("Sunni lists", 0, (Everybody, -3), ("Sunni", 3)),
                Party("Shia lists", 5, (Everybody, -3), ("Shia", 3), ("Alawite", 2)), Party("Druze lists", 1, (Everybody, -3), ("Druze", 3)), Party("Independents", 11, (Everybody, -2)),
            },
            Offices = new[]
            {
                new ModelOffice("Parliament", VotingSystem.Proportional, 128, 4)
                {
                    SeatsBy = TraitRole.Religion, Sharing = SeatSharing.Chosen, VotingAge = 21, SittingAge = 25, Governs = true,
                    SeatsOf = new[] { ("Sunni", 27), ("Shia", 27), ("Druze", 8), ("Alawite", 2), ("Maronite", 34), ("Greek Orthodox", 14), ("Greek Catholic", 8), ("Armenian Orthodox", 5), ("Other Christians", 3) },
                },
            },
        };
    }
}
