// LookTests.cs (tests of subset 3.7 Look)
//
// WHAT: checks the rules written in the README of 3.7 Look: no window
// chooses a colour or types a symbol by itself, every colour has a value in
// every theme, and every icon asked for exists.
// WHY: one forgotten colour or symbol is an "intruder" as soon as the user
// picks another theme, and nobody would notice it before.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.LookTests;

/// <summary>Tests of the look (see the file header).</summary>
public sealed class LookTests
{
    // Files allowed to name a colour, and why.
    private static readonly string[] Exceptions =
    {
        "SplashWindow.cs",     // the picture shown at start is a painting, with the colours of the app's icon
        "TimelineColours.cs",  // lighter and darker versions of the user's own colours
    };

    // A colour written in code: Brushes.Gray, Color.Parse("..."), Color.FromRgb(0x1E, ...).
    // Brushes.Transparent is no colour, and Color.FromRgb(state.Colour.Red, ...) is one of the map.
    private static readonly Regex WrittenColour = new Regex(
        @"(?<!Ui)Brushes\.(?!Transparent)|Color\.Parse\(|Brush\.Parse\(|Color\.FromA?Rgb\((0x|\d)", RegexOptions.None, TimeSpan.FromSeconds(5));

    // A symbol typed as the text of a control.
    private static readonly Regex TypedSymbol = new Regex(
        "(Content|Text|Header) = [^;]*\"[^\"]*[×✕★☆⚄⚙◀▶▸▾−↔↕●✓✎]", RegexOptions.None, TimeSpan.FromSeconds(5));

    // A text drawn so pale that it is hard to read: on parchment, brown ink at 0.65 has a contrast under 4.5 to 1.
    private static readonly Regex PaleText = new Regex(@"new TextBlock.*Opacity = 0?\.[0-6]", RegexOptions.None, TimeSpan.FromSeconds(5));

    /// <summary>No window or control writes a colour or a symbol itself, nor a text too pale to read.</summary>
    [Fact]
    public void Windows_take_their_colours_and_symbols_from_the_theme()
    {
        List<string> problems = new List<string>();
        foreach (string folder in new[] { "3.3-Interface", "3.5-ObjectLists" })
        {
            string path = Path.Combine(MapImages.RepositoryFolder(), "src", "3-Presentation", folder);
            foreach (string file in Directory.GetFiles(path, "*.cs"))
            {
                if (Exceptions.Contains(Path.GetFileName(file)))
                {
                    continue;
                }

                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    bool isComment = lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal);
                    if (!isComment && (WrittenColour.IsMatch(lines[i]) || TypedSymbol.IsMatch(lines[i]) || PaleText.IsMatch(lines[i])))
                    {
                        problems.Add(Path.GetFileName(file) + ":" + (i + 1) + " " + lines[i].Trim());
                    }
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Every colour name of UiColours has a colour in every theme.</summary>
    [AvaloniaFact]
    public void Every_colour_exists_in_every_theme()
    {
        foreach (UiTheme theme in UiThemes.All.Where(theme => theme.Variant != ThemeVariant.Default))
        {
            foreach (FieldInfo field in typeof(UiColours).GetFields().Where(field => field.IsLiteral))
            {
                string name = (string)field.GetRawConstantValue()!;
                bool found = Application.Current!.TryGetResource(name, theme.Variant, out object? value);
                Assert.True(found && value is IBrush, name + " has no colour in the theme " + theme.Name);
            }
        }
    }

    /// <summary>Every icon named in the code or in a layout has a shape.</summary>
    [AvaloniaFact]
    public void Every_icon_used_has_a_shape()
    {
        Regex used = new Regex("(?:ButtonWith|WithWords|Small|new UiIcon|MakeCornerButton)\\(\"([A-Za-z]+)\"|UiIcon[^>]*Kind=\"([A-Za-z]+)\"", RegexOptions.None, TimeSpan.FromSeconds(5));
        string path = Path.Combine(MapImages.RepositoryFolder(), "src", "3-Presentation");
        int count = 0;
        foreach (string file in Directory.GetFiles(path, "*.*", SearchOption.AllDirectories))
        {
            bool isSource = (file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".axaml", StringComparison.Ordinal))
                && !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal);
            if (!isSource)
            {
                continue;
            }

            foreach (Match match in used.Matches(File.ReadAllText(file)))
            {
                string kind = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
                Assert.True(Application.Current!.TryGetResource(UiIcon.KeyStart + kind, null, out object? shape) && shape is Geometry or InkIcon, kind + " (" + Path.GetFileName(file) + ") has no shape");
                count++;
            }
        }

        Assert.True(count > 20, "Only " + count + " icons were found: the search no longer matches the code.");
    }

    /// <summary>Counts in words, singular and plural.</summary>
    /// <param name="count">How many.</param>
    /// <param name="noun">The noun.</param>
    /// <param name="expected">The words expected.</param>
    [Theory]
    [InlineData(1, "province", "1 province")]
    [InlineData(2, "province", "2 provinces")]
    [InlineData(0, "city", "0 cities")]
    [InlineData(1, "dynasty", "1 dynasty")]
    [InlineData(3, "day", "3 days")]
    public void Counts_are_written_in_the_singular_or_the_plural(int count, string noun, string expected)
    {
        Assert.Equal(expected, CountWords.Of(count, noun));
    }
}
