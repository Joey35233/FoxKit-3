using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Fox.Fx
{
    internal static class VfxFile
    {
        internal const ushort Version = 2;
        internal const byte UnknownPortValue = 2;
        internal static readonly UTF8Encoding Utf8 = new(false, true);

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct Header
        {
            public byte V, F, X;
            public ushort Version;
            public ushort NodeCount;
            public ushort EdgeCount;
            public ushort VariationCount;
            public uint Padding;

            // TPP fox::fx::BinaryParser::Read switches at 0xff, including exactly 255 nodes.
            public bool WideIndices => NodeCount >= byte.MaxValue;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct Ports
        {
            public byte Unknown1;
            public byte OutputSlot;
            public byte Unknown2;
            public byte InputSlot;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct VariationHeader
        {
            public StrCode32 NameId;
            public uint ReplacementCount;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct ReplacementEntry
        {
            public ushort OriginalNodeIndex;
            public ushort ReplacementNodeIndex;
        }

        // TPP stores only a 32-bit ID. Leave unknown or ambiguous IDs in round-trippable hex form.
        private static readonly IReadOnlyDictionary<StrCode32, string> VariationNames = new string[]
        {
            "Add", "Air", "AnimalLarge", "AnimalSmall", "Banana", "Bg", "Big", "Blue", "Break",
            "BreakTower", "Bright", "Broken", "Bug", "C4", "CastShadow", "Damage", "Decoy", "Demo", "Dirty",
            "Down", "Emblem", "Field", "Finish", "Flow", "Green", "Inner", "Lab", "Large", "LightOff",
            "LightStand", "LiquidDemo", "LowRef", "Mid", "MidRef", "Middle", "NVG", "NoFoam", "NoLeaf",
            "NoLight", "NoModel", "NoShadow", "Orange", "Outside", "PStrong", "Parasite", "Pc", "RStrong",
            "Radio", "Red", "Ride", "Rust", "Safety", "Shadow", "Shield", "Side", "Signal", "SingleLong",
            "SingleShort", "Slow", "Small", "Spark", "SparkBreak", "SparkSmall", "Start", "ThreeLong",
            "TwoLong", "TwoShort", "UtilityPole", "Variation1", "Variation2", "Variation3", "Variation4",
            "Vol", "VolDemo", "Vrtn01", "Vrtn02", "Vrtn03", "Vrtn04", "Vrtn05", "WalkerGear", "Water",
            "WaterWay", "Weak", "far"
        }.ToDictionary(name => new StrCode32(name));

        internal static string ResolveVariationName(StrCode32 id) =>
            VariationNames.TryGetValue(id, out string name) ? name : id.ToString();

        internal static void CheckIndices(int first, int second, int count, string context)
        {
            if ((uint)first >= count || (uint)second >= count)
                throw new InvalidDataException($"{context} references nodes {first} and {second} in a graph with {count} nodes.");
        }
    }
}
