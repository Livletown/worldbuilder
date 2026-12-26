// WikiPiece.cs (subset 3.8 Wiki)
//
// WHAT: a few words of a wiki page that are written in one way: plain,
// bold, a key of the keyboard, a link...
//
// WHY: a line such as "Press <kbd>S</kbd> in **View**" is cut into pieces
// once; the window then only has to write them one after the other.

namespace Worldbuilder.Presentation.Wiki;

/// <summary>How a piece of text is written.</summary>
public enum WikiStyle
{
    /// <summary>Ordinary words.</summary>
    Plain,

    /// <summary>Words that are on the screen of the app, exactly so: **Save**.</summary>
    Bold,

    /// <summary>The usual keys of a command: &lt;kbd&gt;Ctrl+S&lt;/kbd&gt;.</summary>
    Key,

    /// <summary>A file name or an ending: `.worldmap`.</summary>
    Code,

    /// <summary>A link to another page or to a web page: [words](target).</summary>
    Link,
}

/// <summary>A piece of text (see the file header).</summary>
/// <param name="Text">The words, without their marks.</param>
/// <param name="Style">How they are written.</param>
/// <param name="Target">For a link, what was written in its round brackets; else "".</param>
public sealed record WikiPiece(string Text, WikiStyle Style = WikiStyle.Plain, string Target = "");
