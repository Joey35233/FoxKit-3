using System;
using System.Collections.Generic;
using System.Linq;
using Fox.Fx;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fox.EdFx
{
    internal sealed class GraphProperties : VisualElement
    {
        private readonly ToolkitGraph graph;
        private readonly DropdownField nodePicker = new();
        private readonly ScrollView parameters = new();
        private readonly Foldout variations = new() { text = "Variations", value = true };
        private readonly ScrollView replacements = new();
        private List<ToolkitNode> nodes = new();
        private List<string> names = new();
        private ToolkitNode selected;
        private Action readValues;
        internal event Action<ToolkitNode> SelectionChanged;
        internal event Action<IReadOnlyList<ToolkitNode>> VariationsChanged;

        internal GraphProperties(ToolkitGraph graph)
        {
            this.graph = graph;
            AddToClassList("fox-properties");
            nodePicker.AddToClassList("fox-node-picker");
            nodePicker.RegisterValueChangedCallback(_ =>
            {
                if (nodePicker.index >= 0)
                    Select(nodes[nodePicker.index]);
            });
            Add(nodePicker);
            parameters.AddToClassList("fox-parameters");
            Add(parameters);

            variations.Add(replacements);
            Add(variations);
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                graph.Changed += Refresh;
                Undo.undoRedoPerformed += OnUndo;
                Rebuild();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                graph.Changed -= Refresh;
                Undo.undoRedoPerformed -= OnUndo;
            });
        }

        private void OnUndo() => schedule.Execute(Rebuild);

        private void Refresh()
        {
            if (nodes.Count != graph.NodeCount || (selected != null && selected.Graph != graph))
                Rebuild();
            else
                readValues?.Invoke();
        }

        private void Rebuild()
        {
            Hash128 previous = selected?.ID ?? default;
            nodes = graph.OrderedNodes();
            names = nodes.Select((node, index) => $"#{index}  {node.Title}").ToList();
            nodePicker.choices = names;
            nodePicker.SetEnabled(nodes.Count > 0);
            ShowParameters(nodes.Find(node => node.ID == previous) ?? nodes.FirstOrDefault());
            BuildVariations();
            VariationsChanged?.Invoke(nodes);
        }

        internal void Select(ToolkitNode node)
        {
            if (node == selected)
            {
                SelectionChanged?.Invoke(node);
                return;
            }
            selected = node;
            if (nodes.Contains(node))
                ShowParameters(node);
            else
                Rebuild();
        }

        private void ShowParameters(ToolkitNode node)
        {
            selected = node;
            int index = nodes.IndexOf(node);
            SelectionChanged?.Invoke(node);
            nodePicker.SetValueWithoutNotify(index < 0 ? "No nodes" : names[index]);
            nodePicker.tooltip = node?.Definition.Name;
            parameters.Clear();
            parameters.scrollOffset = Vector2.zero;
            readValues = null;
            if (node != null)
            {
                foreach (INodeOption option in node.NodeOptions)
                    AddOption(option);
                node.InsertArrays(this);
                readValues?.Invoke();
            }
            if (parameters.childCount == 0)
                parameters.Add(new Label("No properties"));
        }

        private void Edit(ToolkitNode node, Action change)
        {
            if (node == null)
                graph.UndoBeginRecordGraph("Edit VFX variations");
            else
                graph.UndoBeginRecordGraph("Edit " + node.Title, node);
            try
            {
                change();
            }
            finally
            {
                graph.UndoEndRecordGraph();
            }
            if (node == null)
                VariationsChanged?.Invoke(nodes);
        }

        private void AddOption(INodeOption option)
        {
            Type type = option.DataType;
            if (type == typeof(bool))
                Bind(option, new Toggle());
            else if (type == typeof(float))
                Bind(option, new FloatField { isDelayed = true });
            else if (type == typeof(int))
                Bind(option, new IntegerField { isDelayed = true });
            else if (type == typeof(uint))
                Bind(option, new UnsignedIntegerField { isDelayed = true });
            else if (type == typeof(string))
                Bind(option, new TextField { isDelayed = true });
            else if (type == typeof(Vector4))
                Bind(option, new Vector4Field());
            else if (type == typeof(FxPlayModeType))
                BindEnum<FxPlayModeType>(option);
            else if (type == typeof(FxBoundingBoxType))
                BindEnum<FxBoundingBoxType>(option);
            else if (type == typeof(FxExecutionPriorityType))
                BindEnum<FxExecutionPriorityType>(option);
            else if (type == typeof(FxUpdateType))
                BindEnum<FxUpdateType>(option);
            else
                throw new NotSupportedException($"Unsupported parameter {option.Name} ({type}).");
        }

        private void Bind<T>(INodeOption option, BaseField<T> field)
        {
            Bind<T, T>(option, field, value => value, value => value);
        }

        private void BindEnum<T>(INodeOption option) where T : struct, Enum
        {
            Bind<T, Enum>(option, new EnumField(default(T)), value => value, value => (T)value);
        }

        private void Bind<T, TField>(INodeOption option, BaseField<TField> field,
            Func<T, TField> display, Func<TField, T> store)
        {
            ToolkitNode node = selected;
            field.label = option.Name;
            field.tooltip = option.Name;
            field.name = option.Name;
            field.AddToClassList("fox-parameter");
            if (field is Vector4Field)
                field.AddToClassList("fox-vector");
            readValues += () =>
            {
                if (option.TryGetValue(out T value))
                    field.SetValueWithoutNotify(display(value));
            };
            field.RegisterValueChangedCallback(evt => Edit(node, () =>
            {
                if (!option.TrySetValue(store(evt.newValue)))
                    throw new InvalidOperationException($"Cannot set {node.Definition.Name}.{option.Name}.");
            }));
            parameters.Add(field);
        }

        internal void InsertArray(int position, string name, float[] values, Action<float[]> set) =>
            InsertArray(position, name, values, set, () => new FloatField { isDelayed = true });

        internal void InsertArray(int position, string name, Vector4[] values, Action<Vector4[]> set) =>
            InsertArray(position, name, values, set, () => new Vector4Field());

        internal void InsertArray(int position, string name, string[] values, Action<string[]> set) =>
            InsertArray(position, name, values, set, () => new TextField { isDelayed = true });

        private void InsertArray<T>(int position, string name, T[] values, Action<T[]> set, Func<BaseField<T>> makeField)
        {
            ToolkitNode node = selected;
            Foldout group = new() { name = name, text = $"{name} [{values.Length}]", value = false };
            group.AddToClassList("fox-array");
            VisualElement items = new();
            IntegerField length = new("Size") { value = values.Length, isDelayed = true };
            length.labelElement.AddToClassList("fox-array-label");
            length.RegisterValueChangedCallback(evt =>
            {
                int count = Mathf.Clamp(evt.newValue, 0, byte.MaxValue);
                length.SetValueWithoutNotify(count);
                if (count == values.Length)
                    return;
                Edit(node, () =>
                {
                    Array.Resize(ref values, count);
                    set(values);
                });
                group.text = $"{name} [{count}]";
                Populate();
            });
            group.Add(length);
            group.Add(items);
            group.RegisterValueChangedCallback(evt =>
            {
                if (evt.target == group && evt.newValue && items.childCount == 0)
                    Populate();
            });
            parameters.Insert(position, group);

            void Populate()
            {
                items.Clear();
                for (int i = 0; i < values.Length; i++)
                {
                    int index = i;
                    BaseField<T> element = makeField();
                    element.label = $"[{i}]";
                    element.labelElement.AddToClassList("fox-array-label");
                    element.SetValueWithoutNotify(values[i]);
                    element.RegisterValueChangedCallback(evt => Edit(node, () => values[index] = evt.newValue));
                    items.Add(element);
                }
            }
        }

        private void BuildVariations()
        {
            replacements.Clear();
            replacements.Add(new Button(() =>
            {
                Edit(null, () => graph.Variations.Add(new GraphVariation()));
                BuildVariations();
                replacements.schedule.Execute(() => replacements.ScrollTo(replacements[replacements.childCount - 1]));
            }) { text = "Add variation" });
            foreach (GraphVariation variation in graph.Variations)
            {
                Box box = new();
                VisualElement header = new();
                header.AddToClassList("fox-row");
                TextField name = new() { value = variation.Name, isDelayed = true, tooltip = "Variation name" };
                name.RegisterValueChangedCallback(evt => Edit(null, () => variation.Name = evt.newValue));
                header.Add(name);
                header.Add(Remove("variation", () => graph.Variations.Remove(variation)));
                box.Add(header);
                foreach (GraphReplacement replacement in variation.Replacements)
                {
                    VisualElement row = new();
                    row.AddToClassList("fox-row");
                    VisualElement fields = new();
                    fields.Add(Choose("Original", replacement.OriginalNode, id => replacement.OriginalNode = id));
                    fields.Add(Choose("Replace with", replacement.ReplacementNode, id => replacement.ReplacementNode = id));
                    row.Add(fields);
                    row.Add(Remove("replacement", () => variation.Replacements.Remove(replacement)));
                    box.Add(row);
                }
                Button add = new(() =>
                {
                    Edit(null, () => variation.Replacements.Add(new GraphReplacement
                    {
                        OriginalNode = nodes[0].ID,
                        ReplacementNode = nodes[1].ID
                    }));
                    BuildVariations();
                }) { text = "Add replacement" };
                add.SetEnabled(nodes.Count >= 2);
                box.Add(add);
                replacements.Add(box);
            }
        }

        private Button Remove(string kind, Action remove) => new(() =>
        {
            Edit(null, remove);
            BuildVariations();
        }) { text = "−", tooltip = "Remove " + kind };

        private DropdownField Choose(string label, Hash128 id, Action<Hash128> set)
        {
            int index = nodes.FindIndex(node => node.ID == id);
            DropdownField choice = new(label, names, index);
            if (index < 0)
                choice.SetValueWithoutNotify("Missing node");
            choice.RegisterValueChangedCallback(_ => Edit(null, () => set(nodes[choice.index].ID)));
            return choice;
        }
    }
}
