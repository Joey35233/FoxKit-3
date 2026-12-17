using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fox.Fx;
using Unity.GraphToolkit.Editor;
using UnityEngine;

namespace Fox.EdFx
{
    // Graph Toolkit owns the nodes. Only stable IDs are serialized in the graph's metadata.
    [Serializable]
    internal sealed class GraphVariation
    {
        public string Name = "";
        public List<GraphReplacement> Replacements = new();
    }

    [Serializable]
    internal sealed class GraphReplacement
    {
        public Hash128 OriginalNode;
        public Hash128 ReplacementNode;
    }

    [Serializable]
    internal sealed class Wire
    {
        public Hash128 SourceNode;
        public byte OutputSlot;
        public Hash128 TargetNode;
        public byte InputSlot;

        public (Hash128, byte, Hash128, byte) Key(bool effect) =>
            (SourceNode, OutputSlot, TargetNode, effect ? (byte)0 : InputSlot);
    }

    [Serializable, Graph(Extension)]
    public sealed class ToolkitGraph : Graph
    {
        public const string Extension = "foxvfx";

        [SerializeField] private List<Hash128> nodeOrder = new();
        [SerializeField] private List<Wire> wireOrder = new();
        [SerializeField] internal List<GraphVariation> Variations = new();

        internal event Action Changed;

        public override void OnGraphChanged(GraphLogger graphLogger)
        {
            base.OnGraphChanged(graphLogger);
            Changed?.Invoke();
        }

        // TPP graphs have no standalone constants or variables.
        protected override IEnumerable<Type> BuildAvailableConstantTypes(IReadOnlyCollection<Type> types) => Array.Empty<Type>();
        protected override IEnumerable<Type> BuildAvailableVariableTypes(IReadOnlyCollection<Type> types) => Array.Empty<Type>();

        public override bool IsConnectionAllowed(IPort output, IPort input)
        {
            if (output.GetNode() is not ToolkitNode source || input.GetNode() is not ToolkitNode target || source == target)
                return false;

            PortKind a = source.GetPortDefinition(output).Kind;
            PortKind b = target.GetPortDefinition(input).Kind;
            return a == b ||
                   (b == PortKind.Effect && a is PortKind.Shape or PortKind.ProgramEffect or PortKind.Control);
        }

        public void Populate(Document document)
        {
            if (NodeCount != 0)
                throw new InvalidOperationException("Import needs an empty graph.");

            Dictionary<NodeData, ToolkitNode> nodes = document.Nodes.ToDictionary(node => node, ToolkitNode.Create);
            foreach (NodeData data in document.Nodes)
            {
                ToolkitNode node = nodes[data];
                AddNode(node);
                node.LoadValues(data);
                nodeOrder.Add(node.ID);
            }
            foreach (Edge edge in document.Edges)
            {
                ToolkitNode source = nodes[edge.Source.Node];
                ToolkitNode target = nodes[edge.Target.Node];
                IPort output = source.GetOutputPortByName(edge.Source.Name);
                IPort input = target.GetInputPortByName(edge.Target.Name);
                if (!Connect(output, input))
                    throw new InvalidDataException($"Cannot connect {source.Definition.Name} to {target.Definition.Name}.");

                wireOrder.Add(new Wire
                {
                    SourceNode = source.ID, OutputSlot = edge.Source.Slot,
                    TargetNode = target.ID, InputSlot = edge.Target.Slot
                });
            }
            foreach (Variation variation in document.Variations)
            {
                GraphVariation saved = new() { Name = variation.Name };
                foreach (NodeReplacement replacement in variation.Replacements)
                {
                    saved.Replacements.Add(new GraphReplacement
                    {
                        OriginalNode = nodes[replacement.OriginalNode].ID,
                        ReplacementNode = nodes[replacement.ReplacementNode].ID
                    });
                }
                Variations.Add(saved);
            }
            Layout.Arrange(OrderedNodes(), wireOrder, Variations);
        }

        internal List<ToolkitNode> OrderedNodes()
        {
            Dictionary<Hash128, int> indices = nodeOrder.Select((id, index) => (id, index)).ToDictionary(p => p.id, p => p.index);
            return GetNodes().Select(n => n as ToolkitNode ??
                    throw new InvalidDataException($"Unsupported node '{n.Title}' in VFX graph."))
                .OrderBy(n => indices.TryGetValue(n.ID, out int index) ? index : int.MaxValue).ToList();
        }

        // Keep imported order for surviving wires, then append newly drawn connections.
        internal IEnumerable<Wire> OrderedWires(List<ToolkitNode> nodes)
        {
            Dictionary<(Hash128, byte, Hash128, byte), Wire> connected = new();
            HashSet<Hash128> roots = new();
            List<IPort> outputs = new();
            foreach (ToolkitNode target in nodes)
            {
                if (target.Definition.HasEffectInput)
                    roots.Add(target.ID);
                foreach (IPort input in target.GetInputPorts())
                {
                    if (!input.IsConnected)
                        continue;
                    byte inputSlot = target.GetPortDefinition(input).Slot;
                    outputs.Clear();
                    input.GetConnectedPorts(outputs);
                    foreach (IPort output in outputs)
                    {
                        ToolkitNode source = (ToolkitNode)output.GetNode();
                        Wire wire = new()
                        {
                            SourceNode = source.ID, OutputSlot = source.GetPortDefinition(output).Slot,
                            TargetNode = target.ID, InputSlot = inputSlot
                        };
                        connected.Add(wire.Key(target.Definition.HasEffectInput), wire);
                    }
                }
            }

            // All root wires share the Effects port. Keep their sparse file slots across edits.
            HashSet<(Hash128, byte)> occupied = new();
            foreach (Wire saved in wireOrder)
            {
                bool effect = roots.Contains(saved.TargetNode);
                if (!connected.Remove(saved.Key(effect)))
                    continue;
                if (effect)
                    occupied.Add((saved.TargetNode, saved.InputSlot));
                yield return saved;
            }
            foreach (Wire added in connected.Values)
            {
                if (roots.Contains(added.TargetNode))
                {
                    while (!occupied.Add((added.TargetNode, added.InputSlot)))
                    {
                        if (added.InputSlot == byte.MaxValue)
                            throw new InvalidDataException("A module graph can contain at most 256 effects.");
                        added.InputSlot++;
                    }
                }
                yield return added;
            }
        }

        public Document ToDocument()
        {
            List<ToolkitNode> nodes = OrderedNodes();
            Document document = new();
            Dictionary<Hash128, NodeData> data = new();
            foreach (ToolkitNode node in nodes)
            {
                NodeData value = node.ToNode();
                document.Nodes.Add(value);
                data.Add(node.ID, value);
            }
            foreach (Wire wire in OrderedWires(nodes))
            {
                document.Edges.Add(new Edge(
                    data[wire.SourceNode].Output(wire.OutputSlot),
                    data[wire.TargetNode].Input(wire.InputSlot)));
            }
            foreach (GraphVariation saved in Variations)
            {
                Variation variation = new() { Name = saved.Name };
                foreach (GraphReplacement replacement in saved.Replacements)
                {
                    if (data.TryGetValue(replacement.OriginalNode, out NodeData original) &&
                        data.TryGetValue(replacement.ReplacementNode, out NodeData substitute))
                        variation.Replacements.Add(new NodeReplacement(original, substitute));
                }
                document.Variations.Add(variation);
            }
            return document;
        }
    }
}
