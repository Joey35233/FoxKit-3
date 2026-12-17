using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Fox.Fx;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fox.EdFx
{
    internal sealed class NodeBrowser : VisualElement
    {
        private const string StylePath = "Assets/Fox/EdFx/Vfx/EffectTree.uss";
        private static readonly ConditionalWeakTable<VisualElement, NodeBrowser> Browsers = new();
        private static readonly string[] Categories =
        {
            "System", "Shape", "Emit", "Life", "Material", "Vector", "ProgramEffect", "Control"
        };

        private readonly ToolkitGraph graph;
        private readonly VisualElement canvas;
        private readonly GraphProperties properties;
        private readonly ScrollView types = new();
        private readonly ToolbarSearchField search = new();
        private readonly Label heading = new();
        private readonly Label description = new() { enableRichText = false };
        private readonly ScrollView help = new();
        private Label highlighted;
        private Dictionary<Hash128, string> captions = new();
        private Button active;
        private string category;

        internal event Action CaptionsChanged;

        internal string Caption(Hash128 id) => captions.TryGetValue(id, out string text) ? text : null;

        internal static string Category(NodeClass schema) => schema.HasEffectInput ? "System" : schema.Outputs[0].Kind.ToString();

        internal void Inspect(ToolkitNode node) => properties.Select(node);

        internal static NodeBrowser Install(VisualElement canvas, ToolkitGraph graph)
        {
            if (canvas?.parent?.name != "graphContainer")
                return null;
            if (Browsers.TryGetValue(canvas, out NodeBrowser existing))
            {
                if (existing.graph == graph)
                    return existing;
                existing.Uninstall();
            }

            NodeBrowser browser = new(canvas, graph);
            Browsers.Add(canvas, browser);
            canvas.RegisterCallback<DetachFromPanelEvent>(browser.OnCanvasDetached);
            // Keep both columns outside the viewport so framing and culling use its actual bounds.
            canvas.schedule.Execute(() =>
            {
                if (!Browsers.TryGetValue(canvas, out NodeBrowser current) || current != browser)
                    return;
                VisualElement host = canvas.parent.parent;
                host.AddToClassList("fox-tree");
                StyleSheet style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
                if (!host.styleSheets.Contains(style))
                    host.styleSheets.Add(style);
                host.Add(browser);
                host.Add(browser.properties);
            });
            return browser;
        }

        private void OnCanvasDetached(DetachFromPanelEvent evt) => Uninstall();

        private void Uninstall()
        {
            canvas.UnregisterCallback<DetachFromPanelEvent>(OnCanvasDetached);
            Browsers.Remove(canvas);
            if (parent == null)
                return;
            VisualElement host = parent;
            host.schedule.Execute(() =>
            {
                RemoveFromHierarchy();
                properties.RemoveFromHierarchy();
                if (host.Q<NodeBrowser>() != null)
                    return;
                host.RemoveFromClassList("fox-tree");
                host.RemoveFromClassList("fox-browser-collapsed");
                host.RemoveFromClassList("fox-properties-collapsed");
            });
        }

        private NodeBrowser(VisualElement canvas, ToolkitGraph graph)
        {
            this.canvas = canvas;
            this.graph = graph;
            AddToClassList("fox-browser");
            Add(Header("FX Tree", "fox-browser-collapsed", "‹", "›"));

            search.tooltip = "Search all node classes";
            search.RegisterValueChangedCallback(_ => ShowNodes());
            Add(search);
            VisualElement columns = new();
            columns.AddToClassList("fox-columns");
            ScrollView groups = new();
            VisualElement bases = Column("Base", groups);
            bases.AddToClassList("fox-base-column");
            columns.Add(bases);
            columns.Add(Column("Node", types));
            Add(columns);
            foreach (string group in Categories)
            {
                Button button = new() { text = group };
                button.AddToClassList("fox-group");
                VisualElement chip = new();
                chip.AddToClassList("fox-chip");
                chip.AddToClassList(group);
                button.Insert(0, chip);
                button.clicked += () => Select(group, button);
                groups.Add(button);
                if (group == "Vector")
                    Select(group, button);
            }

            VisualElement panel = new();
            panel.AddToClassList("fox-selection");
            panel.Add(heading);
            help.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            help.Add(description);
            panel.Add(help);
            Add(panel);
            properties = new GraphProperties(graph);
            properties.SelectionChanged += DescribeSelection;
            properties.VariationsChanged += nodes =>
            {
                captions = VariationCaptions(nodes, graph.Variations);
                CaptionsChanged?.Invoke();
            };
            properties.Insert(0, Header("Properties", "fox-properties-collapsed", "›", "‹"));
            VisualElement commands = new();
            commands.AddToClassList("fox-commands");
            commands.Add(new Button(() => Menu.Arrange(graph)) { text = "Arrange" });
            commands.Add(new Button(() => GraphDatabase.SaveGraph(graph)) { text = "Save" });
            commands.Add(new Button(() => Menu.Export(graph)) { text = "Export VFX" });
            Add(commands);
        }

        // Use the same node numbers as the Properties picker, even after deletion or undo.
        internal static Dictionary<Hash128, string> VariationCaptions(
            IReadOnlyList<ToolkitNode> nodes, IReadOnlyList<GraphVariation> variations)
        {
            Dictionary<Hash128, string> result = new();
            if (variations.Count == 0)
                return result;
            Dictionary<Hash128, int> numbers = new();
            for (int i = 0; i < nodes.Count; i++)
                numbers.Add(nodes[i].ID, i);
            for (int i = 0; i < variations.Count; i++)
            {
                GraphVariation variation = variations[i];
                string name = string.IsNullOrWhiteSpace(variation.Name) ? $"Variation {i + 1}" : variation.Name;
                foreach (GraphReplacement pair in variation.Replacements)
                {
                    if (!numbers.TryGetValue(pair.OriginalNode, out int index) ||
                        !numbers.ContainsKey(pair.ReplacementNode) || pair.OriginalNode == pair.ReplacementNode)
                        continue;
                    string original = $"Original #{index}";
                    string replacement = $"{name} replaces #{index}";
                    Append(pair.OriginalNode, original);
                    Append(pair.ReplacementNode, replacement);
                }
            }
            return result;

            void Append(Hash128 id, string caption)
            {
                if (!result.TryGetValue(id, out string previous))
                    result[id] = caption;
                else if (!previous.Split('\n').Contains(caption))
                    result[id] = previous + "\n" + caption;
            }
        }

        private VisualElement Header(string title, string collapsedClass, string collapse, string expand)
        {
            VisualElement header = new();
            header.AddToClassList("fox-header");
            header.Add(new Label(title));
            Button toggle = new() { text = collapse, tooltip = "Toggle " + title };
            toggle.clicked += () =>
            {
                parent.ToggleInClassList(collapsedClass);
                toggle.text = parent.ClassListContains(collapsedClass) ? expand : collapse;
            };
            header.Add(toggle);
            return header;
        }

        private static VisualElement Column(string title, ScrollView list)
        {
            VisualElement column = new();
            column.AddToClassList("fox-column");
            column.Add(new Label(title));
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            column.Add(list);
            return column;
        }

        private void Select(string group, Button button)
        {
            active?.RemoveFromClassList("fox-active");
            active = button;
            active.AddToClassList("fox-active");
            category = group;
            search.SetValueWithoutNotify("");
            ShowNodes();
        }

        private static bool Matches(string filter, string title, string className)
        {
            if (filter is "x" or "X")
                return title == "x";
            return title.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                   className.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                   (title == "+" && "Add".Contains(filter, StringComparison.OrdinalIgnoreCase));
        }

        private void DescribeSelection(ToolkitNode node)
        {
            NodeClass schema = node?.Definition;
            Label row = types.Children().OfType<Label>().FirstOrDefault(entry => entry.userData == schema);
            Describe(schema, row);
        }

        private void Describe(NodeClass schema, Label row = null)
        {
            highlighted?.RemoveFromClassList("fox-active");
            highlighted = row;
            highlighted?.AddToClassList("fox-active");
            heading.text = schema == null ? "Node help" : ToolkitNode.Library[schema].Title;
            heading.tooltip = schema?.Name;
            description.text = schema == null
                ? "Point to a node to see its description. Drag it to the canvas or double-click to add it."
                : ToolkitNode.Library[schema].Description;
            help.scrollOffset = Vector2.zero;
        }

        private void ShowNodes()
        {
            types.Clear();
            types.scrollOffset = Vector2.zero;
            string filter = search.value?.Replace(" ", "");
            bool searching = !string.IsNullOrEmpty(filter);
            active.EnableInClassList("fox-active", !searching);
            Describe(null);
            foreach (NodeClass schema in ToolkitNode.Library.Keys.OrderBy(key => ToolkitNode.Library[key].Title.Length != 1)
                         .ThenBy(key => ToolkitNode.Library[key].Title, StringComparer.Ordinal))
            {
                string group = Category(schema);
                string title = ToolkitNode.Library[schema].Title;
                if (searching ? !Matches(filter, title, schema.Name) : group != category)
                    continue;

                Label row = new(searching ? $"{title} · {group}" : title) { tooltip = schema.Name, userData = schema };
                row.AddToClassList("fox-entry");
                row.RegisterCallback<PointerEnterEvent>(_ => Describe(schema, row));
                row.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 0)
                        return;
                    if (evt.clickCount == 2)
                        InsertNode(schema, canvas.worldBound.center);
                    else
                        row.CapturePointer(evt.pointerId);
                    evt.StopPropagation();
                });
                row.RegisterCallback<PointerUpEvent>(evt =>
                {
                    if (!row.HasPointerCapture(evt.pointerId))
                        return;
                    row.ReleasePointer(evt.pointerId);
                    if (canvas.worldBound.Contains(evt.position))
                        InsertNode(schema, evt.position);
                    evt.StopPropagation();
                });
                types.Add(row);
            }
            if (types.childCount == 0)
                types.Add(new Label("No matches"));
        }

        private void InsertNode(NodeClass schema, Vector2 pointer)
        {
            VisualElement content = canvas.Q("content-view-container");
            ToolkitNode node = ToolkitNode.Library[schema].Create();
            graph.UndoBeginRecordGraph("Add " + ToolkitNode.Library[schema].Title);
            try
            {
                graph.AddNode(node);
                node.Position = content.WorldToLocal(pointer) - new Vector2(Layout.Width(node) / 2, 15);
            }
            finally
            {
                graph.UndoEndRecordGraph();
            }
            Inspect(node);
        }
    }
}
