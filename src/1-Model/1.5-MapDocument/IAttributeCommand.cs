// IAttributeCommand.cs
//
// WHAT: what every attribute command looks like (step 7): a name, and one
// method that takes the current attribute book and gives the new one.
//
// WHY A SECOND KIND OF COMMAND: map commands (IMapCommand.cs) change shapes,
// and MapEditor records the touched shapes for undo. Attribute commands
// change only the attribute book, which is never changed in place
// (AttributeBook.cs): the command returns a new book, and undo simply puts
// the old book back. Both kinds go through MapEditor.Execute, so the rule
// "the map changes ONLY through commands" (CLAUDE.md, rule 6) still holds.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A named change of the attributes. Run it with <see cref="MapEditor.Execute(IAttributeCommand)"/>, never directly.
/// Example: <c>editor.Execute(new CreateAttributeCommand(culture))</c>.
/// </summary>
public interface IAttributeCommand
{
    /// <summary>A short name for menus and messages, for example "Create attribute".</summary>
    string Name { get; }

    /// <summary>Works out the change. Called only by MapEditor.</summary>
    /// <param name="book">The attributes and values as they are now.</param>
    /// <param name="map">The map, to read (for example to check that a province exists). Never change it here.</param>
    /// <returns>The new book, or why nothing was changed.</returns>
    AttributeEdit Apply(AttributeBook book, ProvinceMap map);
}

/// <summary>What an attribute command gives back: a new book, or a refusal.</summary>
public sealed class AttributeEdit
{
    private AttributeEdit(AttributeBook? book, string? refusal)
    {
        Book = book;
        RefusalReason = refusal;
    }

    /// <summary>The new book, or null when refused.</summary>
    public AttributeBook? Book { get; }

    /// <summary>Why nothing was changed, in plain words, or null when done.</summary>
    public string? RefusalReason { get; }

    /// <summary>The command worked out a new book.</summary>
    /// <param name="book">The new book (it may be the old one when nothing changed).</param>
    /// <returns>The result.</returns>
    public static AttributeEdit Done(AttributeBook book)
    {
        System.ArgumentNullException.ThrowIfNull(book);
        return new AttributeEdit(book, null);
    }

    /// <summary>The command refuses: nothing changes.</summary>
    /// <param name="reason">Why, in plain words.</param>
    /// <returns>The result.</returns>
    public static AttributeEdit Refused(string reason)
    {
        System.ArgumentNullException.ThrowIfNull(reason);
        return new AttributeEdit(null, reason);
    }
}
