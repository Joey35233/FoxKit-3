# TPP VFX graphs

In Unity 6.7 or later, use **FoxKit > Import > VFX** to convert a TPP version 2 `.vfx` into a native Unity Graph Toolkit `.foxvfx` asset. The graph contains the effect data and layout and can be edited without the source binary. Double-click the graph to reopen it, or use **FoxKit > VFX Editor**.

- **Assets > Create > FoxKit > VFX Graph** starts a graph with one `FxModuleGraph`.
- The collapsible **FX Tree** browser lists all 110 TPP nodes by category. Search by title or engine class name, then drag a node onto the canvas or double-click to add it at the center. Graph Toolkit’s creation menu uses the same titles. The vector operators are **+**, **-** and **x**. Searching for Add, Subtract or Multiply also finds them.
- Point to an entry in **FX Tree** to read its description underneath the lists. Selecting a node on the canvas or in **Properties** also updates this panel. For example, PointLight explains how to connect the components of its incandescence and range vectors.
- The canvas follows the Unity editor theme. Node stripes and port circles match the category swatches in the FX Tree. Each input shows the category it accepts. The root’s shared **Effects** input uses the System color. **Arrange** groups branches by input slot, with the root on the right.
- Click a node or choose its number and title in **Properties** on the right to edit its fields. Expand an array field to edit its size and elements. The FX Tree and Properties columns collapse independently.
- Hash fields accept a literal to hash or a hexadecimal value beginning with `0x`. Unresolved property names appear as hexadecimal IDs.
- You can also edit **effectName** and **playMode** on the root. Shape nodes expose **enable** and **localSpace** when supported. Material nodes show texture previews when the referenced texture is available in the Unity project, including imported DDS files for Fox texture paths.
- Edit connections on the canvas. Connect shapes, program effects and controls to the module graph’s **Effects** input. It accepts multiple wires.
- In **Variations** at the bottom right, name a variation and choose which node replaces each original node. Deleting a node omits its wires and replacements from export. Graph Toolkit IDs preserve surviving references and file order.
- Import and **Arrange** stack unwired replacements below their original in variation order. Captions show the same node numbers as **Properties**. Hover a caption to see every relationship if a node is shared. Shared replacements sit with the first original, and wired nodes retain their place in the connection layout. Editing a variation updates captions immediately. Click **Arrange** to regroup after editing.
- Save the graph in Unity to persist edits. **VFX > Export VFX** writes a separate binary from the open graph, omitting layout. **FoxKit > Export > VFX** exports the selected asset. Effect behavior and engine-specific parameter constraints still need testing in game.

## Typed nodes

[`nodes.json`](nodes.json) defines all 110 classes, their ordered ports and their fields in binary order. Each `description` supplies FX Tree help. An optional `title` overrides the editor name without changing the engine class or its ID. Run the generator from the repository root with Python 3.9 or later. It uses the standard library and checks the JSON against the extracted port layouts.

The [property type review](type_review.md) lists candidate mode values, sample counts and supporting evidence. Proposed enums are pending review.

```sh
python3 Tools/Vfx/generate.py
python3 Tools/Vfx/generate.py --check
python3 Tools/Vfx/crack.py --check
```

The first command generates the concrete classes in `Fox.Fx.Nodes`, the node hash lookup and the Graph Toolkit classes in `Fox.EdFx.Nodes`. The second checks that the generated files are current. The third checks the property names and order against the TPP executable tables and runs the hash tests. Run the `Fox.Fx.Tests` and `Fox.EdFx.Tests` EditMode suites after changing the schema.

```csharp
using Fox.Fx;
using Fox.Fx.Nodes;

FxConstVectorNode normal = new() { force = 1f };
FxConstVectorNode strong = new() { force = 2f };
FxMultiplyVectorNode product = new();
Document effect = new()
{
    Nodes = { normal, strong, product },
    Edges = { new Edge(normal.Output(), product.Input(1)) },
    Variations =
    {
        new Variation
        {
            Name = "Large",
            Replacements = { new NodeReplacement(normal, strong) }
        }
    }
};
byte[] data = new VfxFileWriter().Write(effect);
```

Each node exposes its engine class name as `ClassName` and its `StrCode` as `ClassId`. Edges connect an `OutputPort` to an `InputPort`. Activating the example variation substitutes `strong` for `normal`. The document holds node references, so you can reorder `Nodes` without renumbering anything. The writer converts references to indices and rejects missing or duplicate nodes.

Variation names are strings in FK3. The file stores only a 32-bit ID. The reader displays known spellings and keeps unresolved or ambiguous IDs as `0x` strings. The writer accepts either representation. A newly entered name stays readable in the graph, but reimporting the binary requires a matching dictionary entry to recover its spelling.

Graph Toolkit uses the property name as the scalar option key. Array fields are serialized on their corresponding editor nodes. Reimport source files to create fresh graphs after schema changes. The graph format has no migration layer.

## Binary format

`VfxFileReader` and `VfxFileWriter` use the packed layout in `FoxEngineTemplates/vfx.bt`. FK3 skips the four padding bytes at offset `0x0B` on import and writes zeros on export. In the TPP executable examined with Ghidra, `fox::fx::BinaryParser::Read` at `0x1419A9190` starts reading nodes at offset 15 and uses one-byte edge indices only for node counts below 255. Variation indices are always 16-bit. Unknown node hashes stop import because the binary has no per-node lengths.

The four bytes after the node indices are `Unknown1`, output slot, `Unknown2` and input slot. The TPP `EdgeBin` accessors at `0x1419A8BC0` and `0x1419A8CF0` read the slot bytes separately. All 57,758 sampled edges had `2` in both unknown bytes. The reader asserts that value and the writer emits it. Port kinds come from the node schema.

Each property begins with a one-byte element count. A scalar requires a count of one. Booleans use one byte per value. Like VfxTool, FK3 reads nonzero as true and writes only `0` or `1`. Arrays have a `[]` type and a `defaultCount` for newly created nodes. The binary count determines their length on import.

Of 1,030 fields, 12 had multiple elements in the 1,188 samples. The schema also marks the six graph emitter curve arrays, old material parameters and lens flare offsets based on indexed access or length checks in the executable. The unsampled light probe shape uses the same nine-vector coefficient default as the light probe program effect. Other unobserved fields default to scalar. Review these assumptions if a new sample fails the count check.

The initial class list came from the [VfxTool TPP definitions](https://github.com/youarebritish/VfxTool/tree/c777fa14f5549205458c1ce8bd09d1e5c6784ba0/VfxTool/Definitions/TPP). The four mode fields on `FxModuleGraph` use FK3 enums with 32-bit integer storage.

### Ports

Each port in [`nodes.json`](nodes.json) has a `name` and a `type`. Its position in the input or output list determines its binary slot. Graph Toolkit uses the name for both the port key and its label. The generator checks names for uniqueness within each direction and verifies the ordered types against the executable.

Port names describe the observed behavior. `Decal.reproject` requests another projection when X is positive on the collision-surface path. `LocusBlade.beginPosition` and `endPosition` track the two edges of a trail. For `PointLightOld`, `position` is inferred from other light nodes. Both TPP and Ground Zeroes have empty update functions for this node, so the roles of `unknown0` and `unknown1` remain unresolved.

[`port_layouts.txt`](port_layouts.txt) contains the input and output words at offsets `+4` and `+8` in all 110 `s_*_nodeLayoutInfo` records in the TPP executable. In Ghidra, `NodeCollector::GetNodeKindBins` at `0x14198DA60` copies these records. `BinaryParseUtility::SetupSlotOffset` at `0x1419F5EB0` and `GetSlotOffset` at `0x1419F5460` establish the slot order. Reading each word from the most significant nibble, the counts are total, shape, emit, life, material, vector, program effect and control. For example, `FxRopeLineShapeNode` has input word `B0111800`, giving it one emitter, one life, one material and eight vector inputs.

`FxModuleGraph` declares a single shape input (`11000000`). `TreeCreater::Build` at `0x1419F1B50` dispatches incoming shapes, program effects and controls. FK3 represents this as one multi-connection `Effect` input. Imported connections retain their original slot numbers, including gaps. New connections use the first available byte index. All other nodes have fixed slots.

### Property names

[`property_ids.txt`](property_ids.txt) records the ordered 32-bit IDs in each `s_*_name_table` from `Tpp_main_win64.exe` (MD5 `3bec8ce0e1888b14732b8486373a0093`). The 104 tables cover 1,030 slots. Six nodes have no properties.

[`property_names.txt`](property_names.txt) maps 507 of the 547 distinct IDs to case-sensitive names. The [property investigation](unresolved_properties.md#which-unknown-properties-affect-behavior) separates downstream value uses, length checks and setup reads. The [partial hash inversion guide](hash_inversion.md) includes runnable recovery examples for both supported length ranges. Unresolved properties appear as hexadecimal IDs in the editor and use C# field names such as `unknown_A4842DF8`.

- **12 hex digits** record a full 48-bit `Fox.Hashing.StringId` match in the executable. For example, `FxModuleGraph` slot 2 uses `boundingBoxSize` (0xF78C4BA61406) and `FxRopeLineShapeNode` slot 9 uses `polygonDensity` (0xFBA012FB992D). Slot indices start at zero.
- **8 hex digits** record a `Fox.Hashing.StringId32` match to the executable's name table. These 37 names fit the node and value type but remain susceptible to 32-bit collisions.

To extend the dictionary, check candidates from [mgsv-lookup-strings](https://github.com/kapuragu/mgsv-lookup-strings/tree/80fe7d3ef3d9f38ea44c26bf9ef8a016acfb32a4/vfx), engine symbols and related properties against the ordered IDs. Use the full ID in the module setup function whenever available. It takes precedence over any dictionary or definition. Sample files help check value ranges and types. They store values in schema order and omit property names.

### Searching for property names

Run from the repository root with Python 3.9+ and a C++17 compiler on a little-endian host. Set `CXX` to select a compiler. The executable and intermediate lists live in a temporary directory.

```sh
python3 Tools/Vfx/crack.py --check
python3 Tools/Vfx/crack.py
python3 Tools/Vfx/crack.py --node FxBulletLineProgramEffectNode --deep --full --jobs 6
python3 Tools/Vfx/crack.py --words /path/to/symbols.txt --words /path/to/shader.hlsl
```

The search checks every known hash, hides every fifth name and recombines its fragments to test recovery, then tests rejection of a wrong high word and a name outside the permitted range. `--check` stops there. Each unresolved ID inherits strict, case-sensitive bounds from its nearest known neighbors in every table where it occurs. The worker prunes prefixes outside those bounds and compares the full ID whenever one appears in [the investigation](unresolved_properties.md). For 12 unresolved TPP table entries, [Ground Zeroes](unresolved_properties.md#ground-zeroes-comparison) supplies the missing high bits. GZ addresses are labeled separately because the two games can use the same property differently.

The default search uses VFX properties, node names, TPP class properties and [pattern families](patterns.txt). Each pattern line contains a label, prefixes, middle terms and endings separated by vertical bars. Middle terms and endings can be empty. The search tries two middle terms and varies the position of the ending. `--deep` adds longer combinations and can take billions of hashes. Combining it with `--words` scales quadratically with the size of the added vocabulary. The worker supports ASCII identifiers up to 63 bytes. `--full` skips targets with only a 32-bit ID.

Standard output lists candidate IDs and names. Progress goes to standard error. The tool never edits the dictionary. Review each hit against the executable, especially eight-digit hits that can collide. For an accepted spelling, update every occurrence in `nodes.json`, add one line to the dictionary, move the corresponding slots from the unresolved tables to the recovered section of the investigation and rerun generation and validation. Keep the unresolved table columns in order because the search reads the slot, table ID and full ID from them.

For a short list of guesses inferred from runtime behavior, use `python3 Tools/Vfx/crack.py --full --spellings guesses.txt`. Supply whitespace-separated ASCII identifiers. This mode tries each spelling and all single-character insertions, deletions, substitutions and adjacent transpositions. It recovered the extra n in both spotlight properties. Only the exact EXE matches belong in the dictionary.
