using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using static Fox.Fx.VfxFile;

namespace Fox.Fx
{
    public unsafe class VfxFileWriter
    {
        // Run the same generated writes once to measure and once into the exact-sized buffer.
        internal ref struct Cursor
        {
            private readonly byte* start;
            private readonly int capacity;
            public long Offset { get; private set; }

            public Cursor(byte* start, int capacity)
            {
                this.start = start;
                this.capacity = capacity;
                Offset = 0;
            }

            private byte* Reserve(int size)
            {
                long offset = Offset;
                Offset += size;
                if (start == null)
                    return null;
                if (Offset > capacity)
                    throw new InvalidDataException("Inconsistent VFX output size.");
                return start + offset;
            }

            public void Write<T>(T value) where T : unmanaged
            {
                byte* destination = Reserve(sizeof(T));
                if (destination != null)
                    *(T*)destination = value;
            }

            public void WriteProperty<T>(T value) where T : unmanaged
            {
                Write((byte)1);
                Write(value);
            }

            public void WriteProperty(bool value) => WriteProperty(value ? (byte)1 : (byte)0);

            public void WriteProperty(string value)
            {
                Write((byte)1);
                WriteString(value);
            }

            private void WriteString(string value)
            {
                value ??= "";
                int size = Utf8.GetByteCount(value);
                if (size > ushort.MaxValue || value.Contains('\0'))
                    throw new InvalidDataException("Invalid VFX string length or embedded NUL.");
                Write((ushort)size);
                byte* destination = Reserve(size);
                if (destination != null)
                    Utf8.GetBytes(value.AsSpan(), new Span<byte>(destination, size));
                Write((byte)0);
            }

            private void WriteCount(Array values)
            {
                if (values == null || values.Length > byte.MaxValue)
                    throw new InvalidDataException("VFX arrays must contain between 0 and 255 elements.");
                Write((byte)values.Length);
            }

            public void WriteArray<T>(T[] values) where T : unmanaged
            {
                WriteCount(values);
                int size = values.Length * sizeof(T);
                byte* destination = Reserve(size);
                if (destination != null)
                    MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(new Span<byte>(destination, size));
            }

            public void WriteArray(string[] values)
            {
                WriteCount(values);
                foreach (string value in values)
                    WriteString(value);
            }
        }

        public byte[] Write(Document graph)
        {
            // A header alone is 15 bytes. BinaryParser::Read rejects files shorter than 16.
            if (graph.Nodes.Count == 0)
                throw new InvalidDataException("Add a node before exporting a VFX graph.");
            if (graph.Nodes.Count > ushort.MaxValue || graph.Edges.Count > ushort.MaxValue || graph.Variations.Count > ushort.MaxValue)
                throw new InvalidDataException("VFX node, edge and variation counts must each fit in 16 bits.");

            Header header = new Header
            {
                V = (byte)'v', F = (byte)'f', X = (byte)'x', Version = VfxFile.Version,
                NodeCount = (ushort)graph.Nodes.Count,
                EdgeCount = (ushort)graph.Edges.Count,
                VariationCount = (ushort)graph.Variations.Count,
                Padding = 0
            };

            Dictionary<NodeData, ushort> indices = new(graph.Nodes.Count);
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                if (graph.Nodes[i] == null || !indices.TryAdd(graph.Nodes[i], (ushort)i))
                    throw new InvalidDataException($"Missing or duplicate VFX node at index {i}.");
            }

            Cursor measure = new();
            WriteGraph(ref measure, graph, header, indices);
            if (measure.Offset > int.MaxValue)
                throw new InvalidDataException("VFX exceeds the maximum supported buffer length.");
            byte[] data = new byte[(int)measure.Offset];
            fixed (byte* ptr = data)
            {
                Cursor writer = new(ptr, data.Length);
                WriteGraph(ref writer, graph, header, indices);
                if (writer.Offset != data.Length)
                    throw new InvalidDataException("Inconsistent VFX output size.");
            }
            return data;
        }

        private static void WriteGraph(ref Cursor writer, Document graph, Header header,
            Dictionary<NodeData, ushort> indices)
        {
            ushort IndexOf(NodeData node)
            {
                if (node == null || !indices.TryGetValue(node, out ushort index))
                    throw new InvalidDataException("A VFX edge or variation references a node outside the document.");
                return index;
            }

            writer.Write(header);
            foreach (NodeData node in graph.Nodes)
            {
                writer.Write(node.ClassId);
                node.Write(ref writer);
            }

            foreach (Edge edge in graph.Edges)
            {
                ushort source = IndexOf(edge.Source.Node);
                ushort target = IndexOf(edge.Target.Node);
                if (header.WideIndices)
                {
                    writer.Write(source);
                    writer.Write(target);
                }
                else
                {
                    writer.Write((byte)source);
                    writer.Write((byte)target);
                }
                writer.Write(new Ports
                {
                    Unknown1 = UnknownPortValue,
                    OutputSlot = edge.Source.Slot,
                    Unknown2 = UnknownPortValue,
                    InputSlot = edge.Target.Slot
                });
            }

            foreach (Variation variation in graph.Variations)
            {
                writer.Write(new VariationHeader
                {
                    NameId = new StrCode32(variation.Name),
                    ReplacementCount = (uint)variation.Replacements.Count
                });
                foreach (NodeReplacement replacement in variation.Replacements)
                {
                    writer.Write(new ReplacementEntry
                    {
                        OriginalNodeIndex = IndexOf(replacement.OriginalNode),
                        ReplacementNodeIndex = IndexOf(replacement.ReplacementNode)
                    });
                }
            }
        }
    }
}
