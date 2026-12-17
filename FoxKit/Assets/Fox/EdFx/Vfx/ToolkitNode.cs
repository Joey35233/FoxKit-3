using System;
using System.Collections.Generic;
using System.IO;
using Fox.Fx;
using Unity.GraphToolkit.Editor;

namespace Fox.EdFx
{
    [Serializable]
    public abstract partial class ToolkitNode : Node
    {
        internal abstract NodeClass Definition { get; }
        internal IReadOnlyList<PortDefinition> Inputs => Definition.Inputs;
        internal IReadOnlyList<PortDefinition> Outputs => Definition.Outputs;
        internal abstract NodeData ToNode();
        internal virtual void LoadValues(NodeData source) { }
        internal virtual void InsertArrays(GraphProperties editor) { }

        internal PortDefinition GetPortDefinition(IPort port)
        {
            IReadOnlyList<PortDefinition> ports = port.Direction == PortDirection.Input ? Inputs : Outputs;
            for (int i = 0; i < ports.Count; i++)
            {
                if (ports[i].Name == port.Name)
                    return ports[i];
            }
            throw new InvalidDataException($"Unknown {port.Direction} port {Definition.Name}.{port.Name}.");
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            foreach (PortDefinition port in Inputs)
            {
                context.AddInputPort(port.Name).WithDisplayName(port.Name)
                    .WithTooltip($"{port.Kind} input · slot {port.Slot}")
                    .WithConnectorUI(PortConnectorUI.Circle)
                    .WithCapacity(port.Kind == PortKind.Effect ? PortCapacity.Multi : PortCapacity.Single).Build();
            }
            foreach (PortDefinition port in Outputs)
            {
                context.AddOutputPort(port.Name).WithDisplayName(port.Name)
                    .WithTooltip($"{port.Kind} output · slot {port.Slot}")
                    .WithConnectorUI(PortConnectorUI.Circle)
                    .WithCapacity(PortCapacity.Multi).Build();
            }
        }

        protected static void DefineInline<T>(IOptionDefinitionContext context, string name, T initial)
        {
            context.AddOption<T>(name).WithDisplayName(name).WithDefaultValue(initial).Build();
        }

        protected static void Define<T>(IOptionDefinitionContext context, string name, T initial)
        {
            context.AddOption<T>(name).WithDisplayName(name).WithDefaultValue(initial).ShowInInspectorOnly().Build();
        }

        protected void Set<T>(string name, T value)
        {
            if (GetNodeOptionByName(name)?.TrySetValue(value) != true)
                throw new InvalidDataException($"Cannot set {Definition.Name}.{name}.");
        }

        protected T Get<T>(string name)
        {
            INodeOption option = GetNodeOptionByName(name);
            if (option == null || !option.TryGetValue(out T value))
                throw new InvalidDataException($"Cannot read {Definition.Name}.{name}.");
            return value;
        }
    }
}
