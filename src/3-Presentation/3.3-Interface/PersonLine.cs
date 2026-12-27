// PersonLine.cs (subset 3.3 Interface)
//
// WHAT: one line of words about a person who was generated, for the lists and
// under the family tree of "Generate people":
//   "Edwin Alding (1034 – 1090), King of Runios 1060 to 1090, married Wenna"

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Words about a person (see the file header).</summary>
internal static class PersonLine
{
    /// <summary>The line.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="person">The person.</param>
    /// <returns>The words.</returns>
    public static string Of(CharacterBook book, Character person)
    {
        List<string> parts = new List<string> { book.WholeNameOf(person) + (person.YearsText.Length > 0 ? " (" + person.YearsText + ")" : "") };
        Lineage? dynasty = book.FindLineage(person.LineageId);
        if (dynasty != null)
        {
            parts.Add(dynasty.FullName);
        }

        if (person.OutOfWedlock)
        {
            parts.Add("born out of wedlock");
        }

        foreach (Holding holding in book.HoldingsOfCharacter(person.Id))
        {
            StateFunction? office = book.FindFunction(holding.FunctionId);
            if (office != null)
            {
                parts.Add(office.ShownName + " " + holding.NumbersInWords);
            }
        }

        foreach (Claim claim in book.Claims)
        {
            if (claim.CharacterId == person.Id)
            {
                parts.Add("claimed the throne " + claim.YearsInWords(person));
            }
        }

        foreach (Marriage marriage in book.MarriagesOf(person.Id))
        {
            Character? spouse = book.Find(marriage.OtherThan(person.Id));
            if (spouse != null)
            {
                parts.Add("married " + book.WholeNameOf(spouse) + (marriage.Married.Shown.Length > 0 ? " in " + marriage.Married.Shown : ""));
            }
        }

        return string.Join(", ", parts);
    }

    /// <summary>A list with one line for each person, by birth.</summary>
    /// <returns>The empty list; fill it with <see cref="Fill"/>.</returns>
    public static ListBox MakeList()
    {
        return new ListBox
        {
            ItemTemplate = new FuncDataTemplate<string>((words, scope) => new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap }),
        };
    }

    /// <summary>Fills such a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="book">The characters.</param>
    /// <param name="people">Who is listed.</param>
    public static void Fill(ListBox list, CharacterBook book, IReadOnlyList<Character> people)
    {
        List<Character> sorted = new List<Character>(people);
        sorted.Sort(CharacterBook.CompareByBirth);
        list.ItemsSource = sorted.ConvertAll(person => Of(book, person));
    }
}
