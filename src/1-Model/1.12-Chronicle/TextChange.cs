// TextChange.cs
//
// WHAT: one change to make to a text: at a position, remove some
// characters and put others in their place (BulletEditing.cs works out
// such changes; the history panel makes them in its text box).
//
// WHY A SEPARATE RECORD: the bullet rules (what Enter, Tab or Backspace
// does on a bullet line) are pure text arithmetic. Giving the answer as a
// change, instead of doing it, lets tests check the rules without a
// screen, and lets the panel make the change the editor's own way.

using System;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// A change to make to a text (see the file header).
/// Example: <c>new TextChange(10, 0, "\n• ", 13)</c> adds a new bullet line after position 10.
/// </summary>
/// <param name="Offset">Where the change starts, from 0.</param>
/// <param name="RemovedLength">How many characters are removed there.</param>
/// <param name="Inserted">The text put in their place ("" for none).</param>
/// <param name="CaretAfter">Where the text cursor goes after the change.</param>
public sealed record TextChange(int Offset, int RemovedLength, string Inserted, int CaretAfter)
{
    /// <summary>The text after the change.</summary>
    /// <param name="text">The text before the change.</param>
    /// <returns>The changed text.</returns>
    public string ApplyTo(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Substring(0, Offset) + Inserted + text.Substring(Offset + RemovedLength);
    }
}
