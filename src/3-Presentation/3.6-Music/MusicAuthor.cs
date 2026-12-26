// MusicAuthor.cs (subset 3.6 Music)
//
// WHAT: a composer or performer: the name shown in the player, the credit to write for
// each piece, and the licence of the pieces.
//
// WHY A PATTERN FOR THE CREDIT: composers ask for different words. In the
// pattern, {0} stands for the title of the piece.

namespace Worldbuilder.Presentation.Music;

/// <summary>Someone who made music of the app.</summary>
/// <param name="Name">The name, for example "Kevin MacLeod".</param>
/// <param name="CreditPattern">The credit, with {0} in place of the title.</param>
/// <param name="Licence">The licence of all the pieces by this author, one of those in <see cref="MusicLicences"/>.</param>
public sealed record MusicAuthor(string Name, string CreditPattern, string Licence);
