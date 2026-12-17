using System;
using System.Collections.Generic;

namespace Fox.Fx
{
    public class Document
    {
        public List<NodeData> Nodes = new();
        public List<Edge> Edges = new();
        public List<Variation> Variations = new();
    }

    public enum PortKind
    {
        Effect, Vector, Emit, Life, Material, Shape, ProgramEffect, Control
    }

    public readonly struct PortDefinition
    {
        public readonly byte Slot;
        public readonly string Name;
        public readonly PortKind Kind;

        internal PortDefinition(byte slot, string name, PortKind kind)
        {
            Slot = slot;
            Name = name;
            Kind = kind;
        }
    }

    public sealed class NodeClass
    {
        public string Name { get; }
        public StrCode Id { get; }
        public IReadOnlyList<PortDefinition> Inputs { get; }
        public IReadOnlyList<PortDefinition> Outputs { get; }

        // The module graph accepts a list of effects. Each edge carries its own list index.
        public bool HasEffectInput => Inputs.Count == 1 && Inputs[0].Kind == PortKind.Effect;

        internal NodeClass(string name, PortDefinition[] inputs, PortDefinition[] outputs)
        {
            Name = name;
            Id = new StrCode(name);
            Inputs = inputs;
            Outputs = outputs;
        }
    }

    public abstract class NodeData
    {
        public abstract NodeClass Definition { get; }
        public string ClassName => Definition.Name;
        public StrCode ClassId => Definition.Id;

        public OutputPort Output(byte slot = 0) => new(this, slot);
        public InputPort Input(byte slot = 0) => new(this, slot);

        internal virtual void Read(ref VfxFileReader.Cursor reader) { }
        internal virtual void Write(ref VfxFileWriter.Cursor writer) { }
    }

    public readonly struct OutputPort
    {
        public readonly NodeData Node;
        public readonly byte Slot;
        public PortDefinition Definition => Node.Definition.Outputs[Slot];
        public string Name => Definition.Name;
        public PortKind Kind => Definition.Kind;

        internal OutputPort(NodeData node, byte slot)
        {
            if (slot >= node.Definition.Outputs.Count)
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"{node.ClassName} has no such output.");
            Node = node;
            Slot = slot;
        }
    }

    public readonly struct InputPort
    {
        public readonly NodeData Node;
        public readonly byte Slot;
        public PortDefinition Definition => Node.Definition.Inputs[Node.Definition.HasEffectInput ? 0 : Slot];
        public string Name => Definition.Name;
        public PortKind Kind => Definition.Kind;

        internal InputPort(NodeData node, byte slot)
        {
            if (!node.Definition.HasEffectInput && slot >= node.Definition.Inputs.Count)
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"{node.ClassName} has no such input.");
            Node = node;
            Slot = slot;
        }
    }

    public sealed class Edge
    {
        public OutputPort Source { get; }
        public InputPort Target { get; }

        public Edge(OutputPort source, InputPort target)
        {
            Source = source;
            Target = target;
        }
    }

    public sealed class Variation
    {
        public string Name = "";
        public List<NodeReplacement> Replacements = new();
    }

    // When this variation is active, the replacement takes the original node's place in the graph.
    public sealed class NodeReplacement
    {
        public NodeData OriginalNode { get; }
        public NodeData ReplacementNode { get; }

        public NodeReplacement(NodeData originalNode, NodeData replacementNode)
        {
            OriginalNode = originalNode ?? throw new ArgumentNullException(nameof(originalNode));
            ReplacementNode = replacementNode ?? throw new ArgumentNullException(nameof(replacementNode));
        }
    }
}
