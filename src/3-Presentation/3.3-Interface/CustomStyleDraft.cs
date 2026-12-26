// CustomStyleDraft.cs (subset 3.3 Interface)
//
// WHAT: the values of a custom border style while the user changes them in
// CustomStyleDialog: plain numbers and switches, turned into a WalkSettings
// (subset 1.2) when needed.
//
// WHY A SEPARATE DRAFT: a WalkSettings never changes once made (a style
// version never changes), but a window full of sliders changes one value at
// a time. The draft holds the current parts (each slider replaces its part
// with a changed copy, "Big with { PieceLength = 40 }"), and ToSettings puts
// them together.

using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Changeable values of a whole custom style (see the file header).</summary>
public sealed class CustomStyleDraft
{
    /// <summary>The name people see.</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>The big layer.</summary>
    public LayerSettings Big { get; set; } = new LayerSettings();

    /// <summary>The small layer.</summary>
    public LayerSettings Small { get; set; } = new LayerSettings();

    /// <summary>Round every corner into a curve.</summary>
    public bool RoundCorners { get; set; }

    /// <summary>River twist switched on.</summary>
    public bool UseTwist { get; set; }

    /// <summary>River twist values (kept even when switched off, so switching back restores them).</summary>
    public TwistSettings Twist { get; set; } = new TwistSettings();

    /// <summary>Fjords switched on.</summary>
    public bool UseFjords { get; set; }

    /// <summary>Fjord values (kept even when switched off).</summary>
    public FjordSettings Fjords { get; set; } = new FjordSettings();

    /// <summary>A draft with the values of an existing style.</summary>
    /// <param name="settings">The style's settings.</param>
    /// <param name="displayName">The name to start with.</param>
    /// <returns>A new draft.</returns>
    public static CustomStyleDraft From(WalkSettings settings, string displayName)
    {
        return new CustomStyleDraft
        {
            DisplayName = displayName,
            Big = settings.Big,
            Small = settings.Small,
            RoundCorners = settings.RoundCorners,
            UseTwist = settings.Twist != null,
            Twist = settings.Twist ?? new TwistSettings(),
            UseFjords = settings.Fjords != null,
            Fjords = settings.Fjords ?? new FjordSettings(),
        };
    }

    /// <summary>Makes the unchangeable settings (not checked: WalkSettings.Check does that).</summary>
    /// <returns>The settings.</returns>
    public WalkSettings ToSettings()
    {
        // The window hides twist and fjords for the other shapes, so they must do nothing there.
        bool onSquare = Big.Shape == LayerShape.Square;
        return new WalkSettings
        {
            Big = Big,
            Small = Small,
            RoundCorners = RoundCorners,
            Twist = UseTwist && onSquare ? Twist : null,
            Fjords = UseFjords && onSquare ? Fjords : null,
        };
    }
}
