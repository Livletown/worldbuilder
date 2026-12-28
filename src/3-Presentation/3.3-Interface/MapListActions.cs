// MapListActions.cs (subset 3.3 Interface)
//
// WHAT: what the lists of objects of the open map have in common when they
// change something (the kinds themselves: CharacterList.cs, LineageList.cs,
// StateList.cs, AttributeList.cs, FunctionList.cs, LeagueList.cs, DateList.cs):
//   - MapFolders: the lists' folders, changed by folder commands;
//   - MapListActions: runs a command and tells the result; pastes objects
//     and puts each copy in its folder, as one undo step.
//
// WHERE A COPY GOES: in the folder chosen (the one selected in the list),
// else in the folder of its original, when the map has it.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The folders of the open map (see the file header).</summary>
public sealed class MapFolders : IListFolders
{
    private readonly EditingSession session;

    /// <summary>Creates it.</summary>
    /// <param name="session">The open map's editing session.</param>
    public MapFolders(EditingSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        this.session = session;
    }

    /// <inheritdoc />
    public FolderBook Folders
    {
        get { return session.Editor.Folders; }
    }

    /// <inheritdoc />
    public string DoneNote
    {
        get { return "done (Ctrl+Z to undo)."; }
    }

    /// <inheritdoc />
    public ListMemory MemoryOf(string listKey)
    {
        return session.ListMemoryOf(listKey);
    }

    /// <inheritdoc />
    public string? Run(IFolderCommand command)
    {
        CommandResult result = session.Editor.Execute(command);
        return result.WasDone ? null : result.RefusalReason;
    }
}

/// <summary>The common part of the actions of the map's lists (see the file header).</summary>
public abstract class MapListActions : IObjectActions
{
    private readonly string folderKey;
    private readonly Action<string> report;
    private readonly Action beforeChange;
    private readonly Action afterChange;

    /// <summary>Creates the common part.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="folderKey">The list's key (FolderLists).</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <param name="beforeChange">Called before each change: a window saves there what was typed and not saved yet.</param>
    /// <param name="afterChange">Called after each change, done or refused: the window shows its details again.</param>
    protected MapListActions(EditingSession session, string folderKey, Action<string> report, Action? beforeChange, Action? afterChange)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(folderKey);
        ArgumentNullException.ThrowIfNull(report);
        Session = session;
        this.folderKey = folderKey;
        this.report = report;
        this.beforeChange = beforeChange ?? (() => { });
        this.afterChange = afterChange ?? (() => { });
    }

    /// <inheritdoc />
    public object Source
    {
        get { return Session.Editor; }
    }

    /// <summary>The open map's editing session.</summary>
    protected EditingSession Session { get; }

    /// <inheritdoc />
    public abstract object Copy(IReadOnlyList<string> ids);

    /// <inheritdoc />
    public abstract bool CanPaste(object copied);

    /// <inheritdoc />
    public abstract IReadOnlyCollection<string> Paste(object copied, string? folderId);

    /// <inheritdoc />
    public abstract void Remove(IReadOnlyList<string> ids);

    /// <summary>Gives or takes a tag; nothing for a kind of object without tags.</summary>
    /// <param name="ids">The objects' IDs.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="has">True to give it.</param>
    public virtual void SetTag(IReadOnlyList<string> ids, string tag, bool has)
    {
    }

    /// <summary>Runs a character command and tells the result.</summary>
    /// <param name="command">The command.</param>
    protected void Run(ICharacterCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        beforeChange();
        Tell(Session.Editor.Execute(command));
    }

    /// <summary>Runs an attribute command and tells the result.</summary>
    /// <param name="command">The command.</param>
    protected void Run(IAttributeCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        beforeChange();
        Tell(Session.Editor.Execute(command));
    }

    /// <summary>Runs a command on the history's dates and tells the result.</summary>
    /// <param name="command">The command.</param>
    protected void Run(ITimeCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        beforeChange();
        Tell(Session.Editor.Execute(command));
    }

    /// <summary>Runs a command on the countries of the election simulator and tells the result.</summary>
    /// <param name="command">The command.</param>
    protected void Run(ISocietyCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        beforeChange();
        Tell(Session.Editor.Execute(command));
    }

    /// <summary>Pastes copies and puts them in their folders, as one undo step (see the file header).</summary>
    /// <param name="add">Runs the command that adds the copies.</param>
    /// <param name="newIds">Gives, once it has run, each original's ID and the ID of its copy.</param>
    /// <param name="folderId">The folder chosen, or null.</param>
    /// <returns>The copies' IDs; empty when refused.</returns>
    protected IReadOnlyCollection<string> PasteInFolders(Func<CommandResult> add, Func<IReadOnlyDictionary<string, string>> newIds, string? folderId)
    {
        ArgumentNullException.ThrowIfNull(newIds);
        beforeChange();
        CommandResult result = Session.Editor.ExecuteThenPlace(add, folders => Placed(folders, newIds(), folderId));
        Tell(result);
        return result.WasDone ? new List<string>(newIds().Values) : Array.Empty<string>();
    }

    private FolderBook Placed(FolderBook folders, IReadOnlyDictionary<string, string> newIds, string? folderId)
    {
        // Gathered by folder first: each change of the folders copies them all.
        Dictionary<string, List<string>> copiesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> pair in newIds)
        {
            ListFolder? target = folders.Find(folderId ?? folders.PlaceOf(pair.Key));
            if (target != null && target.ListKey == folderKey)
            {
                copiesOf.TryAdd(target.Id, new List<string>());
                copiesOf[target.Id].Add(pair.Value);
            }
        }

        foreach (KeyValuePair<string, List<string>> copies in copiesOf)
        {
            folders = folders.WithPlaced(copies.Value, copies.Key);
        }

        return folders;
    }

    private void Tell(CommandResult result)
    {
        report(result.CommandName + ": " + (result.WasDone ? "done (Ctrl+Z to undo)." : result.RefusalReason));
        afterChange();
    }
}
