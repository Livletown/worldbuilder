// Position.cs
//
// WHAT: one place on the map, written as two numbers, X and Y.
//
// WHY: almost every shape in the app is a list of positions. A tiny type with
// a clear name reads better than two loose numbers passed around everywhere.
//
// Map units: X grows to the RIGHT and Y grows DOWNWARDS, like screen pixels
// and SVG images, so drawing and SVG export need no flipping.
//
// "record struct" (C# 10): the compiler writes the constructor, the X and Y
// properties and the equality check for us. Two positions are equal when
// their X are equal and their Y are equal.

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// A position on the map. Example: <c>new Position(12.5, 40)</c> is 12.5 units
/// to the right of the map's origin and 40 units below it.
/// </summary>
/// <param name="X">Horizontal coordinate, growing to the right.</param>
/// <param name="Y">Vertical coordinate, growing downwards.</param>
public readonly record struct Position(double X, double Y);
