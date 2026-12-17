using System;
using System.IO;
using System.Text;
using static Fox.Fx.VfxFile;
using Debug = UnityEngine.Debug;

namespace Fox.Fx
{
    public unsafe class VfxFileReader
    {
        internal ref struct Cursor
        {
            private readonly byte* start;
            private readonly byte* end;
            private byte* current;
            public int Offset => (int)(current - start);

            public Cursor(byte* data, int length)
            {
                start = current = data;
                end = data + length;
            }

            private byte* Take(int size)
            {
                if (size < 0 || end - current < size)
                    throw new InvalidDataException($"Truncated VFX at 0x{Offset:X}, expected {size} more bytes.");
                byte* result = current;
                current += size;
                return result;
            }

            public T Read<T>() where T : unmanaged => *(T*)Take(sizeof(T));

            private void RequireScalar(string property)
            {
                byte count = Read<byte>();
                if (count != 1)
                    throw new InvalidDataException($"Expected one value for {property} at 0x{Offset - 1:X}, got {count}.");
            }

            public T ReadProperty<T>(string property) where T : unmanaged
            {
                RequireScalar(property);
                return Read<T>();
            }

            public bool ReadBoolean(string property) => ReadProperty<byte>(property) != 0;

            public string ReadText(string property)
            {
                RequireScalar(property);
                return ReadString();
            }

            public T[] ReadArray<T>() where T : unmanaged
            {
                int count = Read<byte>();
                return new ReadOnlySpan<T>(Take(count * sizeof(T)), count).ToArray();
            }

            public string[] ReadStrings()
            {
                string[] values = new string[Read<byte>()];
                for (int i = 0; i < values.Length; i++)
                    values[i] = ReadString();
                return values;
            }

            private string ReadString()
            {
                int length = Read<ushort>();
                byte* text = Take(length + 1);
                if (text[length] != 0 || new ReadOnlySpan<byte>(text, length).IndexOf((byte)0) >= 0)
                    throw new InvalidDataException($"Invalid VFX string terminator at 0x{Offset - 1:X}.");
                try
                {
                    return Utf8.GetString(text, length);
                }
                catch (DecoderFallbackException e)
                {
                    throw new InvalidDataException($"Invalid VFX string at 0x{Offset - length - 1:X}.", e);
                }
            }
        }

        public Document Read(ReadOnlySpan<byte> data)
        {
            fixed (byte* ptr = data)
            {
                Cursor cursor = new(ptr, data.Length);
                Header header = cursor.Read<Header>();
                if (header.V != 'v' || header.F != 'f' || header.X != 'x')
                    throw new InvalidDataException("Missing vfx signature.");
                if (header.Version != VfxFile.Version)
                    throw new InvalidDataException($"Unsupported VFX version {header.Version}. Expected TPP version 2.");
                if (header.NodeCount == 0)
                    throw new InvalidDataException("The VFX file has no nodes.");

                Document graph = new();
                for (int i = 0; i < header.NodeCount; i++)
                {
                    StrCode classId = cursor.Read<StrCode>();
                    if (!Catalog.Nodes.TryGetValue(classId, out Func<NodeData> create))
                        throw new InvalidDataException($"Unknown VFX node {i} ({classId}) at 0x{cursor.Offset - sizeof(StrCode):X}.");

                    NodeData node = create();
                    try
                    {
                        node.Read(ref cursor);
                    }
                    catch (InvalidDataException e)
                    {
                        throw new InvalidDataException($"Node {i} ({node.ClassName}): {e.Message}", e);
                    }
                    graph.Nodes.Add(node);
                }

                for (int i = 0; i < header.EdgeCount; i++)
                {
                    int source = header.WideIndices ? cursor.Read<ushort>() : cursor.Read<byte>();
                    int target = header.WideIndices ? cursor.Read<ushort>() : cursor.Read<byte>();
                    CheckIndices(source, target, header.NodeCount, $"Edge {i}");
                    Ports ports = cursor.Read<Ports>();
                    Debug.Assert(ports.Unknown1 == UnknownPortValue, "Unexpected byte before VFX output slot.");
                    Debug.Assert(ports.Unknown2 == UnknownPortValue, "Unexpected byte before VFX input slot.");
                    NodeData from = graph.Nodes[source];
                    NodeData to = graph.Nodes[target];
                    if (ports.OutputSlot >= from.Definition.Outputs.Count ||
                        (!to.Definition.HasEffectInput && ports.InputSlot >= to.Definition.Inputs.Count))
                        throw new InvalidDataException($"Edge {i} references an invalid slot from {from.ClassName}[{ports.OutputSlot}] to {to.ClassName}[{ports.InputSlot}].");
                    graph.Edges.Add(new Edge(from.Output(ports.OutputSlot), to.Input(ports.InputSlot)));
                }

                for (int i = 0; i < header.VariationCount; i++)
                {
                    VariationHeader entry = cursor.Read<VariationHeader>();
                    if (entry.ReplacementCount > (data.Length - cursor.Offset) / sizeof(ReplacementEntry))
                        throw new InvalidDataException($"Invalid replacement count {entry.ReplacementCount} in variation {i}.");
                    Variation variation = new() { Name = ResolveVariationName(entry.NameId) };
                    for (int j = 0; j < entry.ReplacementCount; j++)
                    {
                        ReplacementEntry replacement = cursor.Read<ReplacementEntry>();
                        CheckIndices(replacement.OriginalNodeIndex, replacement.ReplacementNodeIndex, header.NodeCount,
                            $"Variation {i}, replacement {j}");
                        variation.Replacements.Add(new NodeReplacement(
                            graph.Nodes[replacement.OriginalNodeIndex], graph.Nodes[replacement.ReplacementNodeIndex]));
                    }
                    graph.Variations.Add(variation);
                }

                if (cursor.Offset != data.Length)
                    throw new InvalidDataException($"Unexpected trailing data at VFX offset 0x{cursor.Offset:X}.");
                return graph;
            }
        }
    }
}
