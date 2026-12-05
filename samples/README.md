# Sample maps

Small map files that show what the file format looks like, readable in any
text editor. Every sample here is checked automatically on every change: it
must open without problems, and saving it again must give exactly the same
text (see `tests/Storage.Tests/SampleFileTests.cs`).

- `two-kingdoms.map.json`: two provinces split by a river (a border shared by
  both, walked forwards by one and backwards by the other), and a lake drawn
  as a hole in the western province. Two borders carry a terrain-style recipe.
  Four attributes (format 1.2): Culture (a category with two choices),
  Population (a number), Notes (text) and Coastal (yes/no), with values.

The IDs here are readable names ("bd-river") to make the sample easy to
follow. Maps made by the app use random IDs such as "bd-7k2m9q4x1c0z".
The format itself is described in `docs/file-format.md`.
