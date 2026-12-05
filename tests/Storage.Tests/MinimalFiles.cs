// MinimalFiles.cs
//
// WHAT: a tiny valid map file as text, which tests change in one place to
// produce exactly one mistake at a time.

namespace Worldbuilder.Storage.Tests;

internal static class MinimalFiles
{
    /// <summary>A triangle province (3 points, 3 straight borders), format 1.0.</summary>
    public const string Triangle = """
        {
          "format": "worldbuilder-map",
          "formatVersion": "1.0",
          "points": [
            { "id": "pt-a", "x": 0, "y": 0 },
            { "id": "pt-b", "x": 10, "y": 0 },
            { "id": "pt-c", "x": 0, "y": 10 }
          ],
          "borders": [
            { "id": "bd-ab", "start": "pt-a", "end": "pt-b", "line": [] },
            { "id": "bd-bc", "start": "pt-b", "end": "pt-c", "line": [5, 5],
              "recipe": { "guide": [10, 0, 0, 10], "style": "mountain", "styleVersion": 1, "roughness": 0.5, "seed": 1 } },
            { "id": "bd-ca", "start": "pt-c", "end": "pt-a", "line": [] }
          ],
          "provinces": [
            { "id": "pv-1", "name": "Triangle", "rings": [[
              { "border": "bd-ab", "reversed": false },
              { "border": "bd-bc", "reversed": false },
              { "border": "bd-ca", "reversed": false }
            ]] }
          ]
        }
        """;
}
