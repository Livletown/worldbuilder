// BulletEditingTests.cs
//
// WHAT: the automatic bullets of the history editor (subset 1.12,
// BulletEditing.cs), as in a word processor: "- " makes a bullet; Enter
// continues the list, or ends it on an empty bullet (one step left first
// when indented); Backspace after a bullet removes it; Tab and Shift+Tab
// move a bullet line; the bullet button on one or several lines.

using System.Collections.Generic;
using Worldbuilder.Model.Chronicle;
using Xunit;

namespace Worldbuilder.Model.Tests.ChronicleTests;

public sealed class BulletEditingTests
{
    // Makes the changes one after the other, as the editor does.
    private static string Apply(string text, IEnumerable<TextChange> changes)
    {
        foreach (TextChange change in changes)
        {
            text = change.ApplyTo(text);
        }

        return text;
    }

    [Fact]
    public void A_dash_and_a_space_at_the_start_of_a_line_make_a_bullet()
    {
        TextChange? change = BulletEditing.AfterSpaceTyped("Intro\n  - ", 10);
        Assert.NotNull(change);
        Assert.Equal("Intro\n  • ", change!.ApplyTo("Intro\n  - "));
        Assert.Equal("* ".Length, change.RemovedLength);
        Assert.NotNull(BulletEditing.AfterSpaceTyped("* ", 2));

        Assert.Null(BulletEditing.AfterSpaceTyped("a - ", 4));  // a dash inside a sentence stays a dash
        Assert.Null(BulletEditing.AfterSpaceTyped("ab ", 3));
        Assert.Null(BulletEditing.AfterSpaceTyped(" ", 1));
    }

    [Fact]
    public void Enter_on_a_bullet_line_starts_the_next_bullet_with_the_same_indent()
    {
        string text = "    • Riots";
        TextChange change = BulletEditing.OnEnter(text, text.Length)!;
        Assert.Equal("    • Riots\n    • ", change.ApplyTo(text));
        Assert.Equal(change.ApplyTo(text).Length, change.CaretAfter);

        Assert.Null(BulletEditing.OnEnter("Plain line", 10));
        Assert.Null(BulletEditing.OnEnter("• Riots", 1));  // inside the bullet itself: an ordinary Enter
    }

    [Fact]
    public void Enter_on_an_empty_bullet_moves_it_left_then_ends_the_list()
    {
        string indented = "• A\n    • ";
        TextChange left = BulletEditing.OnEnter(indented, indented.Length)!;
        string once = left.ApplyTo(indented);
        Assert.Equal("• A\n• ", once);
        Assert.Equal(once.Length, left.CaretAfter);

        TextChange end = BulletEditing.OnEnter(once, once.Length)!;
        Assert.Equal("• A\n", end.ApplyTo(once));
        Assert.Equal(4, end.CaretAfter);
    }

    [Fact]
    public void Backspace_just_after_a_bullet_removes_the_bullet_and_keeps_the_indent()
    {
        string text = "x\n    • Text";
        TextChange change = BulletEditing.OnBackspace(text, 8)!;
        Assert.Equal("x\n    Text", change.ApplyTo(text));
        Assert.Equal(6, change.CaretAfter);
        Assert.Null(BulletEditing.OnBackspace(text, 9));
        Assert.Null(BulletEditing.OnBackspace("abc", 2));
    }

    [Fact]
    public void Tab_and_Shift_Tab_move_a_bullet_line_one_step()
    {
        string text = "• Text";
        TextChange right = BulletEditing.OnTab(text, 4, false)!;
        string moved = right.ApplyTo(text);
        Assert.Equal("    • Text", moved);
        Assert.Equal(8, right.CaretAfter);

        TextChange back = BulletEditing.OnTab(moved, 8, true)!;
        Assert.Equal(text, back.ApplyTo(moved));
        Assert.Equal(4, back.CaretAfter);

        Assert.Equal(text, BulletEditing.OnTab(text, 3, true)!.ApplyTo(text));  // already at the left: unchanged
        Assert.Null(BulletEditing.OnTab("plain", 2, false));  // an ordinary Tab elsewhere
    }

    [Fact]
    public void The_bullet_button_adds_bullets_to_the_selected_lines_then_takes_them_away()
    {
        string text = "One\n\n  Two\n• Three\nFour";
        // From "One" to "Three": the empty line is skipped, "• Three" keeps its bullet.
        string added = Apply(text, BulletEditing.ToggleBullets(text, 0, 14));
        Assert.Equal("• One\n\n  • Two\n• Three\nFour", added);

        string removed = Apply(added, BulletEditing.ToggleBullets(added, 0, 20));
        Assert.Equal("One\n\n  Two\nThree\nFour", removed);

        // The cursor alone on an empty line: that line gets a bullet.
        Assert.Equal("a\n• \nb", Apply("a\n\nb", BulletEditing.ToggleBullets("a\n\nb", 2, 2)));
        // A selection ending at the very start of a line does not take that line.
        Assert.Equal("• a\nb", Apply("a\nb", BulletEditing.ToggleBullets("a\nb", 0, 2)));
    }
}
