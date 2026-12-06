// NameKind.cs
//
// WHAT: the five kinds of names a name list holds (spec 5.1): male first
// names, female first names, lineage names, state names, province names.
//
// WHY AN ENUM: the windows, the file and the picker all speak of "which
// part of a list"; one enum keeps them from mixing the parts up.

namespace Worldbuilder.Model.Generators;

/// <summary>Which part of a name list (see the file header).</summary>
public enum NameKind
{
    /// <summary>First names for men and boys.</summary>
    MaleFirstName,

    /// <summary>First names for women and girls.</summary>
    FemaleFirstName,

    /// <summary>Names of dynasties and houses.</summary>
    LineageName,

    /// <summary>Names of states (kingdoms, duchies...).</summary>
    StateName,

    /// <summary>Names of provinces (and cities).</summary>
    ProvinceName,
}
