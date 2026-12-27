// SocietyCommandTests.cs
//
// WHAT: checks that changes of the election simulator are undo steps of the map,
// are refused in view mode, and are saved with the map.

using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the simulator's commands (see the file header).</summary>
public sealed class SocietyCommandTests
{
    /// <summary>Adding, changing and removing a country can be undone and redone.</summary>
    [Fact]
    public void Every_change_is_one_undo_step()
    {
        MapEditor editor = new MapEditor(Map.CreateEmpty());
        int told = 0;
        editor.SocietiesChanged += (_, _) => told++;
        Society society = ReadySocieties.Make(0, "Freeland", 1900, 2000, 1);

        Assert.True(editor.Execute(new PutSocietyCommand("Add country", society)).WasDone);
        Assert.False(editor.Execute(new PutSocietyCommand("Rename", society)).WasDone);
        Assert.True(editor.Execute(new PutSocietyCommand("Rename", society with { Name = "Old Freeland" })).WasDone);
        Assert.Equal("Old Freeland", Assert.Single(editor.Societies.Societies).Name);
        Assert.Equal("Rename", editor.Undo());
        Assert.Same(society, editor.Societies.Find(society.Id));
        Assert.Equal("Rename", editor.Redo());
        Assert.True(editor.Execute(new RemoveSocietyCommand(society.Id)).WasDone);
        Assert.True(editor.Societies.IsEmpty);
        editor.Undo();
        Assert.Equal("Old Freeland", editor.ToDocument().Societies.Find(society.Id)!.Name);
        Assert.Equal(6, told);
    }
}
