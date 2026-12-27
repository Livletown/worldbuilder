// FamilyFilterTests.cs
//
// WHAT: the filter of the lists of people by marriage, children and office
// (FamilyFilterLine), in the real Characters window, on the small family of
// CharacterSelectionTests: each list keeps the right people, and Clear
// shows everyone again.

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FamilyFilterTests
{
    [AvaloniaFact]
    public void The_lists_keep_the_married_the_parents_and_the_holders()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            FamilyFilterLine line = characters.GetLogicalDescendants().OfType<FamilyFilterLine>().First();
            ComboBox[] boxes = line.GetLogicalDescendants().OfType<ComboBox>().ToArray();
            CharacterBook book = editor.Characters;

            Choose(boxes[0], 1);
            Assert.Equal(Names(book, person => book.MarriagesOf(person.Id).Count > 0), CharacterSelectionTests.Shown(characters));
            Choose(boxes[0], 2);
            Assert.Equal(Names(book, person => book.MarriagesOf(person.Id).Count == 0), CharacterSelectionTests.Shown(characters));
            Choose(boxes[1], 1);
            Assert.Equal(Names(book, person => book.MarriagesOf(person.Id).Count == 0 && book.ChildrenOf(person.Id, false).Count > 0), CharacterSelectionTests.Shown(characters));
            Choose(boxes[0], 0);
            Choose(boxes[1], 0);
            Choose(boxes[2], 1);
            Assert.Empty(CharacterSelectionTests.Shown(characters));

            Button clear = characters.GetLogicalDescendants().OfType<Button>().First(button => button.Content as string == "Clear");
            Assert.True(clear.IsEnabled);
            clear.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, boxes[2].SelectedIndex);
            Assert.Equal(6, CharacterSelectionTests.Shown(characters).Length);
        });
    }

    private static void Choose(ComboBox box, int index)
    {
        box.SelectedIndex = index;
        Dispatcher.UIThread.RunJobs();
    }

    private static string[] Names(CharacterBook book, System.Func<Character, bool> keep)
    {
        return book.Characters.Where(keep).Select(person => person.Id).OrderBy(id => id, System.StringComparer.Ordinal).ToArray();
    }
}
