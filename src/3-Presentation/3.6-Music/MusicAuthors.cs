// MusicAuthors.cs (subset 3.6 Music)
//
// WHAT: the composers of the app's music. Two old works are by others: the
// Canon in D (Johann Pachelbel) and If My Complaints (John Dowland, 1597);
// the author here is the one who made the recording.
//
// WHERE THE LICENCES WERE READ (December 2026): Kevin MacLeod's FAQ,
// https://incompetech.com/music/royalty-free/faq.html; the page of each
// piece at https://www.scottbuckley.com.au/library/; and, for all the
// others, the page of each piece at https://opengameart.org (the addresses
// are in music/README.md).

namespace Worldbuilder.Presentation.Music;

/// <summary>The composers of the app's music.</summary>
public static class MusicAuthors
{
    /// <summary>Kevin MacLeod.</summary>
    public static readonly MusicAuthor KevinMacLeod = new MusicAuthor(
        "Kevin MacLeod", "\"{0}\" Kevin MacLeod (incompetech.com)", MusicLicences.Attribution);

    /// <summary>Scott Buckley.</summary>
    public static readonly MusicAuthor ScottBuckley = new MusicAuthor(
        "Scott Buckley", "'{0}' by Scott Buckley - released under CC-BY 4.0. www.scottbuckley.com.au", MusicLicences.Attribution);

    /// <summary>The Cynic Project.</summary>
    public static readonly MusicAuthor CynicProject = new MusicAuthor(
        "The Cynic Project", "\"{0}\" by The Cynic Project (cynicmusic.com, pixelsphere.org)", MusicLicences.PublicDomain);

    /// <summary>RandomMind.</summary>
    public static readonly MusicAuthor RandomMind = FromOpenGameArt("RandomMind");

    /// <summary>Cethiel.</summary>
    public static readonly MusicAuthor Cethiel = FromOpenGameArt("Cethiel");

    /// <summary>Deeppixel.</summary>
    public static readonly MusicAuthor Deeppixel = FromOpenGameArt("Deeppixel");

    /// <summary>DST.</summary>
    public static readonly MusicAuthor Dst = FromOpenGameArt("DST");

    /// <summary>Écrivain.</summary>
    public static readonly MusicAuthor Ecrivain = FromOpenGameArt("Écrivain");

    /// <summary>HaelDB.</summary>
    public static readonly MusicAuthor HaelDb = FromOpenGameArt("HaelDB");

    /// <summary>Joth.</summary>
    public static readonly MusicAuthor Joth = FromOpenGameArt("Joth");

    /// <summary>Komiku.</summary>
    public static readonly MusicAuthor Komiku = FromOpenGameArt("Komiku");

    /// <summary>nene.</summary>
    public static readonly MusicAuthor Nene = FromOpenGameArt("nene");

    /// <summary>Of Far Different Nature.</summary>
    public static readonly MusicAuthor OfFarDifferentNature = new MusicAuthor(
        "Of Far Different Nature", "\"{0}\" by John Dowland, played by Of Far Different Nature (opengameart.org)", MusicLicences.PublicDomain);

    /// <summary>pauliuw.</summary>
    public static readonly MusicAuthor Pauliuw = FromOpenGameArt("pauliuw");

    /// <summary>Samza.</summary>
    public static readonly MusicAuthor Samza = FromOpenGameArt("Samza");

    /// <summary>Tsorthan Grove.</summary>
    public static readonly MusicAuthor TsorthanGrove = FromOpenGameArt("Tsorthan Grove");

    /// <summary>yd.</summary>
    public static readonly MusicAuthor Yd = FromOpenGameArt("yd");

    private static MusicAuthor FromOpenGameArt(string name)
    {
        return new MusicAuthor(name, "\"{0}\" by " + name + " (opengameart.org)", MusicLicences.PublicDomain);
    }
}
