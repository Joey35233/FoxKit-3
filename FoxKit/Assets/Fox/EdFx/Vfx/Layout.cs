using System.Collections.Generic;
using System.Linq;
using Fox.Fx;
using UnityEngine;

namespace Fox.EdFx
{
    internal static class Layout
    {
        private const float Gap = 44;
        private const float RowGap = 16;

        public static void Arrange(IReadOnlyList<ToolkitNode> nodes, IEnumerable<Wire> wires,
            IReadOnlyList<GraphVariation> variations)
        {
            int count = nodes.Count;
            if (count == 0)
                return;

            Dictionary<Hash128, int> indices = new();
            List<int>[] sources = new List<int>[count];
            int[] consumers = new int[count];
            int[] depth = new int[count];
            for (int i = 0; i < count; i++)
            {
                indices.Add(nodes[i].ID, i);
                sources[i] = new List<int>();
            }
            foreach (Wire wire in wires.OrderBy(w => w.InputSlot))
            {
                int source = indices[wire.SourceNode];
                sources[indices[wire.TargetNode]].Add(source);
                consumers[source]++;
            }

            // Replacements in shipped files are unwired. Keep any explicitly wired
            // alternatives in the dependency graph so their connections still flow right.
            List<int>[] alternatives = new List<int>[count];
            bool[] grouped = new bool[count];
            bool[] labeled = new bool[count];
            foreach (GraphVariation variation in variations)
            {
                foreach (GraphReplacement pair in variation.Replacements)
                {
                    if (!indices.TryGetValue(pair.OriginalNode, out int original) ||
                        !indices.TryGetValue(pair.ReplacementNode, out int replacement) || original == replacement)
                        continue;
                    labeled[original] = labeled[replacement] = true;
                    if (grouped[replacement] || consumers[replacement] != 0 || sources[replacement].Count != 0)
                        continue;
                    grouped[replacement] = true;
                    (alternatives[original] ??= new List<int>()).Add(replacement);
                }
            }

            // A shared source belongs to the left of its deepest consumer.
            int[] sinks = Enumerable.Range(0, count).Where(i => consumers[i] == 0 && !grouped[i])
                .OrderByDescending(i => nodes[i].Definition.HasEffectInput).ToArray();
            Queue<int> queue = new(sinks);
            while (queue.Count > 0)
            {
                int target = queue.Dequeue();
                foreach (int source in sources[target])
                {
                    depth[source] = Mathf.Max(depth[source], depth[target] + 1);
                    if (--consumers[source] == 0)
                        queue.Enqueue(source);
                }
            }

            // A replacement can itself be the original in another variation.
            for (int i = 0; i < count; i++)
            {
                if (!grouped[i] && alternatives[i] != null)
                    queue.Enqueue(i);
            }
            while (queue.Count > 0)
            {
                int original = queue.Dequeue();
                foreach (int replacement in alternatives[original])
                {
                    depth[replacement] = depth[original];
                    if (alternatives[replacement] != null)
                        queue.Enqueue(replacement);
                }
            }

            float[] left = new float[depth.Max() + 1];
            for (int i = 0; i < count; i++)
            {
                int column = depth[i];
                left[column] = Mathf.Max(left[column], Width(nodes[i], labeled[i]));
            }
            left[0] = 0;
            for (int i = 1; i < left.Length; i++)
                left[i] = left[i - 1] - left[i] - Gap;

            // Visit each branch in port order, centering consumers on their inputs.
            // Use an explicit stack so cycles and very long chains are safe.
            float[] bottom = new float[left.Length];
            bool[] visited = new bool[count];
            Stack<(int Index, bool Place)> stack = new();
            foreach (int sink in sinks.Concat(Enumerable.Range(0, count)))
            {
                if (visited[sink])
                    continue;
                stack.Push((sink, false));
                while (stack.Count > 0)
                {
                    (int index, bool place) = stack.Pop();
                    if (!place)
                    {
                        if (visited[index])
                            continue;
                        visited[index] = true;
                        if (alternatives[index] != null)
                        {
                            for (int i = alternatives[index].Count - 1; i >= 0; i--)
                                stack.Push((alternatives[index][i], false));
                        }
                        stack.Push((index, true));
                        for (int i = sources[index].Count - 1; i >= 0; i--)
                            stack.Push((sources[index][i], false));
                        continue;
                    }

                    ToolkitNode node = nodes[index];
                    int column = depth[index];
                    float top = bottom[column];
                    if (sources[index].Count > 0)
                    {
                        float first = float.MaxValue;
                        float last = float.MinValue;
                        foreach (int input in sources[index])
                        {
                            if (depth[input] <= column)
                                continue;
                            float center = nodes[input].Position.y + Height(nodes[input], labeled[input]) / 2;
                            first = Mathf.Min(first, center);
                            last = Mathf.Max(last, center);
                        }
                        if (first <= last)
                            top = Mathf.Max(top, (first + last - Height(node, labeled[index])) / 2);
                    }
                    node.Position = new Vector2(left[column], top);
                    bottom[column] = top + Height(node, labeled[index]) + RowGap;
                }
            }

            Vector2 origin = nodes[sinks.Length > 0 ? sinks[0] : 0].Position;
            foreach (ToolkitNode node in nodes)
                node.Position -= origin;
        }

        internal static float Width(ToolkitNode node, bool labeled = false)
        {
            if (node.Definition.HasEffectInput)
                return 250;
            // Leave room for the collapse button that appears on selection.
            float title = 48 + 9f * ToolkitNode.Library[node.Definition].Title.Length;
            float minimum = node.Definition.Outputs[0].Kind == PortKind.Shape ? 124 : 98;
            return Mathf.Max(title, labeled ? 140 : minimum);
        }

        private static float Height(ToolkitNode node, bool labeled)
        {
            float caption = labeled ? 20 : 0;
            if (node.Definition.HasEffectInput)
                return 150 + caption;
            float height = 48 + 19 * (node.InputPortCount + node.OutputPortCount);
            if (node.Definition.Outputs[0].Kind == PortKind.Shape)
                height += 56;
            if (node.Definition.Outputs[0].Kind == PortKind.Material)
                height += 80;
            return height + caption;
        }
    }
}
