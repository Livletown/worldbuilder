// MusicTracks.cs (subset 3.6 Music)
//
// WHAT: the list of the tracks that come with the app, and their credits.
//
// THE MOODS are inferred from the titles and the words of the authors.
// Inside a mood, the composers alternate, for variety.
//
// THE LOUDNESS NUMBERS were measured with ffmpeg's "ebur128" filter (the
// broadcasting standard EBU R128, in LUFS). All tracks are brought down to
// the level of Ethereal Relaxation, -18.4 LUFS: a track at -13.0 is 5.4
// decibels louder, so its factor is 10 to the power (-5.4 / 20) = 0.54.
// Tracks more than 1 decibel quieter were made louder in the file itself, as
// far as their loudest moment allows (Lord of the Land stays 4.6 lower).

using System;
using System.Collections.Generic;
using System.Linq;

namespace Worldbuilder.Presentation.Music;

/// <summary>The tracks that come with the app, in the order they play.</summary>
public static class MusicTracks
{
    private const string Calm = "Calm";
    private const string Medieval = "Medieval";
    private const string Adventure = "Adventure";

    /// <summary>Every track. The tracks of one mood follow each other.</summary>
    public static readonly IReadOnlyList<MusicTrack> All = new[]
    {
        // Calm.
        new MusicTrack("ethereal-relaxation.mp3", "Ethereal Relaxation", MusicAuthors.KevinMacLeod, Calm, new TimeSpan(0, 28, 6), 1),
        new MusicTrack("permafrost.mp3", "Permafrost", MusicAuthors.ScottBuckley, Calm, new TimeSpan(0, 7, 28), 0.69),
        new MusicTrack("another-august.mp3", "Another August", MusicAuthors.CynicProject, Calm, new TimeSpan(0, 3, 27), 1),
        new MusicTrack("glow.mp3", "Glow", MusicAuthors.ScottBuckley, Calm, new TimeSpan(0, 3, 11), 0.67),
        new MusicTrack("lost-in-the-meadows.mp3", "Lost in the Meadows", MusicAuthors.HaelDb, Calm, new TimeSpan(0, 1, 48), 1),
        new MusicTrack("aurora.mp3", "Aurora", MusicAuthors.ScottBuckley, Calm, new TimeSpan(0, 8, 19), 0.71),
        new MusicTrack("meadow-thoughts.mp3", "Meadow Thoughts", MusicAuthors.Ecrivain, Calm, new TimeSpan(0, 2, 30), 0.69),
        new MusicTrack("midvinter.mp3", "Midvinter", MusicAuthors.ScottBuckley, Calm, new TimeSpan(0, 4, 34), 0.68),
        new MusicTrack("contemplation.mp3", "Contemplation", MusicAuthors.Joth, Calm, new TimeSpan(0, 2, 0), 1),
        new MusicTrack("angevin.mp3", "Angevin", MusicAuthors.KevinMacLeod, Calm, new TimeSpan(0, 4, 41), 0.73),
        new MusicTrack("memories-of-stone.mp3", "Memories Of Stone", MusicAuthors.ScottBuckley, Calm, new TimeSpan(0, 5, 30), 0.68),
        new MusicTrack("peaceful-forest.mp3", "Peaceful Forest", MusicAuthors.Samza, Calm, new TimeSpan(0, 1, 3), 1),
        new MusicTrack("november-snow.mp3", "November Snow", MusicAuthors.CynicProject, Calm, new TimeSpan(0, 5, 50), 0.85),

        // Medieval.
        new MusicTrack("village-consort.mp3", "Village Consort", MusicAuthors.KevinMacLeod, Medieval, new TimeSpan(0, 3, 35), 0.37),
        new MusicTrack("the-old-tower-inn.mp3", "The Old Tower Inn", MusicAuthors.RandomMind, Medieval, new TimeSpan(0, 1, 45), 0.89),
        new MusicTrack("the-britons.mp3", "The Britons", MusicAuthors.KevinMacLeod, Medieval, new TimeSpan(0, 5, 7), 0.52),
        new MusicTrack("harvest-season.mp3", "Harvest Season", MusicAuthors.RandomMind, Medieval, new TimeSpan(0, 3, 34), 0.46),
        new MusicTrack("canon-in-d-for-two-renaissance-harps.mp3", "Canon in D for Two Renaissance Harps", MusicAuthors.KevinMacLeod, Medieval, new TimeSpan(0, 5, 40), 0.70),
        new MusicTrack("the-bards-tale.mp3", "The Bard's Tale", MusicAuthors.RandomMind, Medieval, new TimeSpan(0, 2, 39), 0.91),
        new MusicTrack("a-new-town.mp3", "A New Town", MusicAuthors.CynicProject, Medieval, new TimeSpan(0, 1, 2), 0.72),
        new MusicTrack("teller-of-the-tales.mp3", "Teller of the Tales", MusicAuthors.KevinMacLeod, Medieval, new TimeSpan(0, 3, 32), 1),
        new MusicTrack("minstrel-dance.mp3", "Minstrel Dance", MusicAuthors.RandomMind, Medieval, new TimeSpan(0, 2, 19), 0.56),
        new MusicTrack("if-my-complaints.mp3", "If My Complaints Could Passions Move", MusicAuthors.OfFarDifferentNature, Medieval, new TimeSpan(0, 2, 42), 0.48),
        new MusicTrack("folk-round.mp3", "Folk Round", MusicAuthors.KevinMacLeod, Medieval, new TimeSpan(0, 3, 4), 1),
        new MusicTrack("market-day.mp3", "Market Day", MusicAuthors.RandomMind, Medieval, new TimeSpan(0, 2, 20), 0.32),
        new MusicTrack("town-theme.mp3", "Town Theme", MusicAuthors.CynicProject, Medieval, new TimeSpan(0, 1, 37), 0.54),
        new MusicTrack("suonatore-di-liuto.mp3", "Suonatore di Liuto", MusicAuthors.KevinMacLeod, Medieval, new TimeSpan(0, 2, 25), 1),
        new MusicTrack("kings-feast.mp3", "King's Feast", MusicAuthors.RandomMind, Medieval, new TimeSpan(0, 2, 10), 0.64),
        new MusicTrack("laments-of-the-war.mp3", "Laments of the War", MusicAuthors.Cethiel, Medieval, new TimeSpan(0, 3, 48), 0.44),
        new MusicTrack("tavern.mp3", "Tavern", MusicAuthors.Yd, Medieval, new TimeSpan(0, 1, 2), 1),

        // Adventure.
        new MusicTrack("path-through-the-mountains.mp3", "Path Through The Mountains", MusicAuthors.ScottBuckley, Adventure, new TimeSpan(0, 5, 21), 0.70),
        new MusicTrack("rising-moon.mp3", "Rising Moon", MusicAuthors.RandomMind, Adventure, new TimeSpan(0, 3, 45), 0.58),
        new MusicTrack("adventures-in-adventureland.mp3", "Adventures in Adventureland", MusicAuthors.KevinMacLeod, Adventure, new TimeSpan(0, 4, 21), 0.54),
        new MusicTrack("grasslands.mp3", "GrassLands Theme", MusicAuthors.Dst, Adventure, new TimeSpan(0, 2, 44), 0.56),
        new MusicTrack("hymn-to-the-dawn.mp3", "Hymn To The Dawn", MusicAuthors.ScottBuckley, Adventure, new TimeSpan(0, 6, 58), 0.65),
        new MusicTrack("exploration.mp3", "Exploration", MusicAuthors.RandomMind, Adventure, new TimeSpan(0, 3, 56), 1),
        new MusicTrack("skye-cuillin.mp3", "Skye Cuillin", MusicAuthors.KevinMacLeod, Adventure, new TimeSpan(0, 3, 13), 0.60),
        new MusicTrack("echoes-of-home.mp3", "Echoes Of Home", MusicAuthors.ScottBuckley, Adventure, new TimeSpan(0, 4, 52), 0.68),
        new MusicTrack("forest-exploration.mp3", "Forest Exploration", MusicAuthors.TsorthanGrove, Adventure, new TimeSpan(0, 1, 35), 0.74),
        new MusicTrack("a-dragons-lullaby.mp3", "A Dragon's Lullaby", MusicAuthors.ScottBuckley, Adventure, new TimeSpan(0, 2, 48), 0.67),
        new MusicTrack("balance.mp3", "Balance", MusicAuthors.Komiku, Adventure, new TimeSpan(0, 3, 26), 1),
        new MusicTrack("lord-of-the-land.mp3", "Lord of the Land", MusicAuthors.KevinMacLeod, Adventure, new TimeSpan(0, 3, 7), 1),
        new MusicTrack("wanderlust.mp3", "Wanderlust", MusicAuthors.ScottBuckley, Adventure, new TimeSpan(0, 2, 48), 0.65),
        new MusicTrack("beautiful-forest.mp3", "Beautiful Forest", MusicAuthors.Nene, Adventure, new TimeSpan(0, 1, 10), 0.72),
        new MusicTrack("the-inner-world.mp3", "The Inner World", MusicAuthors.Deeppixel, Adventure, new TimeSpan(0, 2, 20), 1),
        new MusicTrack("winter-waltz.mp3", "Winter Waltz", MusicAuthors.ScottBuckley, Adventure, new TimeSpan(0, 3, 20), 0.64),
        new MusicTrack("field-of-dreams.mp3", "The Field of Dreams", MusicAuthors.Pauliuw, Adventure, new TimeSpan(0, 1, 25), 1),
        new MusicTrack("journey-to-ascend.mp3", "Journey To Ascend", MusicAuthors.KevinMacLeod, Adventure, new TimeSpan(0, 3, 39), 0.42),
    };

    /// <summary>The credits, licence by licence, in the words the authors ask for.</summary>
    public static string CreditsText
    {
        get
        {
            List<string> parts = new List<string>();
            foreach (string licence in MusicLicences.All)
            {
                IEnumerable<string> credits = All
                    .Where(track => track.Author.Licence == licence)
                    .OrderBy(track => track.Author.Name, StringComparer.Ordinal)
                    .Select(track => track.Credit);
                parts.Add(licence + "\n" + MusicLicences.ChangesText(licence) + "\n\n" + string.Join("\n", credits));
            }

            return string.Join("\n\n", parts);
        }
    }
}
