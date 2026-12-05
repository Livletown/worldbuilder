// INodeTool.cs
//
// WHAT: an extra promise a tool can make (step 10c): "I build a line node
// by node, click after click". The map view then passes it two keys:
//   - Enter finishes the line;
//   - Backspace (or Delete) takes back the last node.
//
// WHY HERE, IN 3.1: as for IMapTool, the tools live in 3.2, which may use
// 3.1 but not the other way round; MapView only knows this interface.

namespace Worldbuilder.Presentation.Rendering;

/// <summary>A tool that builds a line node by node (see the file header).</summary>
public interface INodeTool
{
    /// <summary>True while at least one node has been placed.</summary>
    bool HasNodes { get; }

    /// <summary>Finishes the line with the nodes placed so far (Enter key).</summary>
    void FinishNodes();

    /// <summary>Takes back the last node placed (Backspace key).</summary>
    void RemoveLastNode();
}
