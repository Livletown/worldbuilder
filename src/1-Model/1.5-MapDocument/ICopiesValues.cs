// ICopiesValues.cs
//
// WHAT: an extra promise a map command can make (step 10c): "after Apply,
// these new provinces should get the values of those provinces", with
// their whole history (dated values, step 9).
//
// WHY: a map command only changes shapes (ProvinceMap, 1.1), which know
// nothing of attributes. Pasted copies of provinces, and pieces of a moved
// province that landed in two separate places, are NEW provinces: without
// this, they would lose their culture, owner and every other value.
// MapEditor reads the list after Apply and copies the values in the same
// undo step (AttributeInheritance.CopyAsked).

using System.Collections.Generic;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A command whose new provinces copy other provinces' values (see the file header).</summary>
public interface ICopiesValues
{
    /// <summary>After Apply: new province ID -> the province whose values it gets. Empty before Apply.</summary>
    IReadOnlyDictionary<string, string> ValuesFrom { get; }
}
