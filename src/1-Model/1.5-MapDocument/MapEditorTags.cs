// MapEditorTags.cs
//
// WHAT: another part of the MapEditor class ("partial class"): "hide (or
// show) everything tagged X" as ONE undo step, reaching both the
// attributes and groups (HideByTagCommand, the attribute book) and the
// character attributes (HideCharacterAttributesByTagCommand, the book of
// characters, format 1.16).
//
// WHY A METHOD OF ITS OWN: the two books are changed by two kinds of
// command, and each kind alone makes its own undo step. Running both here
// and recording them together means one Ctrl+Z takes the whole tag back,
// as the message "Ctrl+Z to undo" promises.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Hiding and showing by tag (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>
    /// Hides or shows every attribute, group, state and character attribute
    /// with a tag, as one undo step. Example: <c>editor.HideOrShowTag("draft", true)</c>.
    /// </summary>
    /// <param name="tag">The tag (capitals ignored).</param>
    /// <param name="hidden">True to hide, false to show again.</param>
    /// <returns>What happened; refused when nothing has the tag or all of it is already so.</returns>
    public CommandResult HideOrShowTag(string tag, bool hidden)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (ViewMode)
        {
            return RefusedInViewMode(hidden ? "Hide by tag" : "Show by tag");
        }

        HideByTagCommand onAttributes = new HideByTagCommand(tag, hidden);
        AttributeEdit attributeEdit = onAttributes.Apply(Attributes, Map);
        CharacterEdit characterEdit = new HideCharacterAttributesByTagCommand(tag, hidden).Apply(Characters);
        bool attributesChange = attributeEdit.Book != null && !ReferenceEquals(attributeEdit.Book, Attributes);
        bool charactersChange = characterEdit.Book != null && !ReferenceEquals(characterEdit.Book, Characters);
        if (!attributesChange && !charactersChange)
        {
            return CommandResult.Refused(onAttributes.Name,
                "Nothing has the tag '" + tag.Trim() + "', or it is already " + (hidden ? "hidden." : "shown."));
        }

        if (!attributesChange)
        {
            // Only character attributes carry the tag: an ordinary character step, under the same name.
            return Execute(new RenamedCharacterCommand(onAttributes.Name, characterEdit.Book!));
        }

        CharacterBook? people = charactersChange ? characterEdit.Book : null;
        return RecordAttributeStep(onAttributes.Name, Timed.WithEdit(Attributes, attributeEdit.Book!, ShownDateId), attributeEdit.Book, people);
    }

    // A character "command" that gives an already worked-out book (used above only).
    private sealed class RenamedCharacterCommand : ICharacterCommand
    {
        private readonly CharacterBook book;

        public RenamedCharacterCommand(string name, CharacterBook book)
        {
            Name = name;
            this.book = book;
        }

        public string Name { get; }

        public CharacterEdit Apply(CharacterBook current)
        {
            return CharacterEdit.Done(book);
        }
    }
}
