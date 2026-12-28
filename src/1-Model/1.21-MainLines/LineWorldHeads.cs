// LineWorldHeads.cs
//
// WHAT: another part of the LineWorld class ("partial class"): what is known about the
// heads of the lines: who is one, who already had their turn, whose family is made, and
// who must have children, or none.

namespace Worldbuilder.Model.MainLines;

/// <summary>The heads of the lines made so far (see the file header).</summary>
internal sealed partial class LineWorld
{
    /// <summary>
    /// Someone of the map without children there, who gets some when they are a head: a child then inherits,
    /// although a grown-up brother would do. Null for nobody.
    /// </summary>
    public string? NeedsChildren { get; set; }

    /// <summary>Someone of the map who must stay without children: a relative inherits. Null for nobody. An event about their child wins over this.</summary>
    public string? StaysChildless { get; set; }

    /// <summary>Notes that someone rules, or claims to rule, now: they are not in line again later (LineHeirs.cs).</summary>
    /// <param name="id">Their ID.</param>
    public void TakesTheirTurn(string id)
    {
        served.Add(id);
    }

    /// <summary>
    /// True for someone who already was a head in this run, of a throne or of the line that claims it:
    /// they inherit neither a second time, nor in both lines at once. Only an event can bring them back.
    /// </summary>
    /// <param name="id">Their ID.</param>
    /// <returns>True or false.</returns>
    public bool HadTheirTurn(string id)
    {
        return served.Contains(id);
    }

    /// <summary>Notes that someone is the head of a line, or will be: they may no longer die young.</summary>
    /// <param name="id">Their ID.</param>
    public void BecomesHead(string id)
    {
        heads.Add(id);
    }

    /// <summary>Notes that the family of a head is being made.</summary>
    /// <param name="id">Their ID.</param>
    /// <returns>False when it was made before.</returns>
    public bool Settles(string id)
    {
        return settled.Add(id);
    }

    /// <summary>True for someone who is, was or will be the head of a line.</summary>
    /// <param name="id">Their ID.</param>
    /// <returns>True or false.</returns>
    public bool IsHead(string id)
    {
        return heads.Contains(id);
    }
}
