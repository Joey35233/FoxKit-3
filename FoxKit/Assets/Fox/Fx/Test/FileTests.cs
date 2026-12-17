using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fox.Fx.Nodes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fox.Fx.Tests
{
    public class FileTests
    {
        private readonly VfxFileReader reader = new();
        private readonly VfxFileWriter writer = new();

        // Independently packed FxAddPoolVectorNode with a UTF-8 name and signed zero.
        private static readonly byte[] Example =
        {
            0x76, 0x66, 0x78, 2, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0x65, 0xd0, 0x5, 0x8b, 0xce, 0xc5, 0x0, 0x0,
            1, 0, 0, 128, 63, 1, 0, 0, 0, 0, 1, 0, 0, 0, 128, 1, 0xff, 0xff, 0xff, 0xff,
            1, 2, 0, 0xc3, 0xa9, 0
        };

        [Test]
        public void PackedPropertiesRoundTrip()
        {
            Document graph = reader.Read(Example);
            FxAddPoolVectorNode node = (FxAddPoolVectorNode)graph.Nodes.Single();
            Assert.AreEqual(1f, node.lengthClampMax);
            Assert.AreEqual(uint.MaxValue, node.outputType);
            Assert.AreEqual("é", node.vectorName);
            CollectionAssert.AreEqual(Example, writer.Write(graph));
        }

        [Test]
        public void HeaderPaddingIsIgnoredOnReadAndZeroedOnWrite()
        {
            byte[] data = (byte[])Example.Clone();
            data.AsSpan(0x0B, 4).Fill(0xff);
            CollectionAssert.AreEqual(Example, writer.Write(reader.Read(data)));
        }

        [Test]
        public void ChangesAreReencodedWithoutSourceBytes()
        {
            Document graph = reader.Read(Example);
            FxAddPoolVectorNode node = (FxAddPoolVectorNode)graph.Nodes.Single();
            node.lengthClampMaxAlphaOut = -1.25f;
            node.vectorName = "霧";
            byte[] result = writer.Write(graph);
            Assert.AreEqual(Example.Length + 1, result.Length);
            FxAddPoolVectorNode edited = (FxAddPoolVectorNode)reader.Read(result).Nodes.Single();
            Assert.AreEqual(-1.25f, edited.lengthClampMaxAlphaOut);
            Assert.AreEqual("霧", edited.vectorName);
            node.vectorName = new string('é', 32768);
            Assert.Throws<InvalidDataException>(() => writer.Write(graph));
        }

        [Test]
        public void BooleanPropertiesUseOneBytePerValue()
        {
            FxOscillateVector2Node node = new() { periodicity = true };
            byte[] data = writer.Write(new Document { Nodes = { node } });
            CollectionAssert.AreEqual(new byte[] { 1, 1 }, data.Skip(23));
            data[24] = byte.MaxValue;
            Document decoded = reader.Read(data);
            FxOscillateVector2Node copy = (FxOscillateVector2Node)decoded.Nodes.Single();
            Assert.IsTrue(copy.periodicity);
            copy.periodicity = false;
            Assert.AreEqual(0, writer.Write(decoded)[24]);
        }

        [Test]
        public void TypedArraysKeepTheirCountsAndContents()
        {
            FxKeyframeVectorNode keys = new() { xTimes = Array.Empty<float>(), yValues = new float[255] };
            keys.yValues[254] = 42;
            TppWeatherScrollAnimationMaterialNode weather = new() { scrollTextureFile = new[] { "", "霧" } };
            FxMultipleVectorNode vectors = new() { defaultVectors = new[] { Vector4.one, Vector4.zero } };
            Document graph = new() { Nodes = { keys, weather, vectors } };
            Document copy = reader.Read(writer.Write(graph));
            FxKeyframeVectorNode edited = (FxKeyframeVectorNode)copy.Nodes[0];
            Assert.IsEmpty(edited.xTimes);
            CollectionAssert.AreEqual(keys.yValues, edited.yValues);
            CollectionAssert.AreEqual(weather.scrollTextureFile, ((TppWeatherScrollAnimationMaterialNode)copy.Nodes[1]).scrollTextureFile);
            CollectionAssert.AreEqual(vectors.defaultVectors, ((FxMultipleVectorNode)copy.Nodes[2]).defaultVectors);
            keys.xTimes = new float[256];
            Assert.Throws<InvalidDataException>(() => writer.Write(graph));
            keys.xTimes = null;
            Assert.Throws<InvalidDataException>(() => writer.Write(graph));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void ScalarCountMustBeOne(int count)
        {
            byte[] data = (byte[])Example.Clone();
            data[23] = (byte)count;
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => reader.Read(data));
            StringAssert.Contains(nameof(FxAddPoolVectorNode), error.Message);
            StringAssert.Contains(nameof(FxAddPoolVectorNode.lengthClampMax), error.Message);
        }

        [TestCase(254, 6)]
        [TestCase(255, 8)]
        [TestCase(257, 8)]
        public void EdgeWidthAndVariationLayout(int count, int edgeSize)
        {
            Document graph = new();
            for (int i = 0; i < count; i++)
                graph.Nodes.Add(new FxFirstLoopOnlyEmitNode());
            NodeData last = graph.Nodes[count - 1];
            graph.Edges.Add(new Edge(last.Output(), graph.Nodes[1].Input()));
            graph.Variations.Add(new Variation
            {
                Name = "Small",
                Replacements = { new NodeReplacement(graph.Nodes[2], last) }
            });
            byte[] data = writer.Write(graph);
            Assert.AreEqual(15 + count * 8 + edgeSize + 12, data.Length);
            Document copy = reader.Read(data);
            Assert.AreSame(copy.Nodes[count - 1], copy.Edges[0].Source.Node);
            Assert.AreSame(copy.Nodes[1], copy.Edges[0].Target.Node);
            int ports = 15 + count * 8 + edgeSize - 4;
            CollectionAssert.AreEqual(new byte[] { 2, 0, 2, 0 }, data.Skip(ports).Take(4));
            Assert.AreEqual("Small", copy.Variations[0].Name);
            Assert.AreSame(copy.Nodes[2], copy.Variations[0].Replacements[0].OriginalNode);
            Assert.AreSame(copy.Nodes[count - 1], copy.Variations[0].Replacements[0].ReplacementNode);
            CollectionAssert.AreEqual(data, writer.Write(copy));

            data[data.Length - 8] = 0xff;
            Assert.Throws<InvalidDataException>(() => reader.Read(data));
        }

        [TestCase(4, "output")]
        [TestCase(2, "input")]
        public void UnknownEdgeBytesAreAssertedAndWrittenAsTwo(int offsetFromEnd, string direction)
        {
            FxFirstLoopOnlyEmitNode source = new();
            FxFirstLoopOnlyEmitNode target = new();
            byte[] data = writer.Write(new Document
            {
                Nodes = { source, target },
                Edges = { new Edge(source.Output(), target.Input()) }
            });
            int index = data.Length - offsetFromEnd;
            data[index] = 7;
            LogAssert.Expect(LogType.Assert, $"Unexpected byte before VFX {direction} slot.");
            Document decoded = reader.Read(data);
            Assert.AreEqual(2, writer.Write(decoded)[index]);
        }

        [Test]
        public void EdgeSlotsFollowNodeLayouts()
        {
            WindFxWindFlowVectorNode vector = new();
            FxRopeLineShapeNode rope = new();
            Assert.AreEqual(PortKind.Vector, vector.Input(1).Kind);
            Assert.AreEqual("initialPosition", vector.Input(1).Name);
            Assert.AreEqual(PortKind.Material, rope.Input(2).Kind);
            Assert.AreEqual(PortKind.Vector, rope.Input(10).Kind);
            Assert.AreEqual("middleWidth", rope.Input(7).Name);
            Assert.AreEqual("color", rope.Input(10).Name);
            Assert.AreEqual("Effects", new FxModuleGraph().Input(37).Name);
            Assert.Throws<ArgumentOutOfRangeException>(() => vector.Output(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => rope.Input(11));
            Document graph = new()
            {
                Nodes = { vector, rope },
                Edges = { new Edge(vector.Output(), rope.Input(10)) }
            };
            byte[] data = writer.Write(graph);
            CollectionAssert.AreEqual(new byte[] { 2, 0, 2, 10 }, data.Skip(data.Length - 4));
            Assert.AreEqual(10, reader.Read(data).Edges.Single().Target.Slot);
            data[data.Length - 1] = 11;
            Assert.Throws<InvalidDataException>(() => reader.Read(data));
            data[data.Length - 1] = 10;
            data[data.Length - 3] = 1;
            Assert.Throws<InvalidDataException>(() => reader.Read(data));
        }

        [Test]
        public void ReorderingNodesKeepsPortAndReplacementReferences()
        {
            FxConstVectorNode original = new() { force = 1f };
            FxConstVectorNode substitute = new() { force = 2f };
            FxMultiplyVectorNode product = new();
            Document graph = new()
            {
                Nodes = { original, substitute, product },
                Edges = { new Edge(original.Output(), product.Input(1)) },
                Variations =
                {
                    new Variation
                    {
                        Name = "0xfedcba98",
                        Replacements = { new NodeReplacement(original, substitute) }
                    }
                }
            };
            graph.Nodes.Reverse();
            Document copy = reader.Read(writer.Write(graph));
            Edge edge = copy.Edges.Single();
            Assert.AreSame(copy.Nodes[2], edge.Source.Node);
            Assert.AreSame(copy.Nodes[0], edge.Target.Node);
            Assert.AreEqual(PortKind.Vector, edge.Source.Kind);
            Assert.AreEqual(PortKind.Vector, edge.Target.Kind);
            Assert.AreEqual(1, edge.Target.Slot);
            Assert.AreEqual("0xfedcba98", copy.Variations.Single().Name);
            NodeReplacement replacement = copy.Variations.Single().Replacements.Single();
            Assert.AreSame(edge.Source.Node, replacement.OriginalNode);
            Assert.AreSame(copy.Nodes[1], replacement.ReplacementNode);

            graph.Nodes.Remove(substitute);
            Assert.Throws<InvalidDataException>(() => writer.Write(graph));
            graph.Nodes.Add(original);
            Assert.Throws<InvalidDataException>(() => writer.Write(graph));
        }

        [Test]
        public void PropertyNamesMatchTppExecutable()
        {
            Assert.AreEqual(0xF78C4BA61406UL, Hashing.StringId(nameof(FxModuleGraph.boundingBoxSize)));
            Assert.AreEqual(0xC787D791673FUL, Hashing.StringId(nameof(FxAddPoolVectorNode.lengthClampMaxAlphaOut)));
            Assert.AreEqual(0xFBA012FB992DUL, Hashing.StringId(nameof(FxRopeLineShapeNode.polygonDensity)));
            Assert.AreEqual(0x6675E5014C1BUL, Hashing.StringId(nameof(FxSpriteRotShapeNode.rotationByParticleDirection)));
            Assert.AreEqual(0x49F72642E962UL, Hashing.StringId(nameof(FxOldVersionMaterialNode.luminousTemperature)));
            Assert.AreEqual(nameof(FxOldVersionMaterialNode.luminousTemperature), nameof(TppLensFlareProgramEffectNode.luminousTemperature));
            Assert.AreEqual(0xE5ACF62Au, Hashing.StringId32(nameof(FxBulletLineProgramEffectNode.maskTextureScrollDragCurve)));
            Assert.AreEqual(0xC9F2328263C6UL, Hashing.StringId(nameof(FxBulletLineProgramEffectNode.smokeScatterSinCurveStartRandom)));
        }

        [TestCase(nameof(FxSpotLightShapeNode.enableIrradiantionPoint), 0xF63EB0704C46UL)]
        [TestCase(nameof(FxSpotLightShapeNode.irradiantionOffset), 0x1F776293603FUL)]
        [TestCase(nameof(FxDistanceNumEmitNode.numOneDistanceBuffer), 0x2F0E996A1E16UL)]
        [TestCase(nameof(FxLightVectorNode.dotCameraAxisZ), 0xC7EB4E931E9AUL)]
        [TestCase(nameof(WindFxWindFlowVectorNode.ignoreTurbulence), 0x548D13226820UL)]
        [TestCase(nameof(FxCameraCorrectionVectorNode.rotateDirectionAxisEnablePriorityCut), 0x5D9D22D34390UL)]
        [TestCase(nameof(FxCameraCorrectionVectorNode.rotateDirectionAxisScaleLookUp), 0x1AD1B4A484CBUL)]
        [TestCase(nameof(FxCameraCorrectionVectorNode.rotateDirectionAxisScaleSideTurned), 0x804556C2B781UL)]
        [TestCase(nameof(FxCameraCorrectionVectorNode.rotateDirectionMoveScaleSideMax), 0x0E8C8C3C9820UL)]
        [TestCase(nameof(FxCameraCorrectionVectorNode.rotateDirectionMoveScaleZMax), 0xAC4778176DC8UL)]
        [TestCase(nameof(FxSpreadVectorNode.outerIsUniformInterval), 0x363AD8F07EBDUL)]
        [TestCase(nameof(FxConstantMaterialNode.scrollTurbulanceSpeed), 0xA59CFBFFDA19UL)]
        [TestCase(nameof(FxScrollAnimationMaterialNode.scrollTurbulanceSpeed), 0xA59CFBFFDA19UL)]
        [TestCase(nameof(TppWeatherScrollAnimationMaterialNode.scrollTurbulanceSpeed), 0xA59CFBFFDA19UL)]
        [TestCase(nameof(TppLensFlareProgramEffectNode.useLimitDistanceOfShapes), 0x164A32CA14ECUL)]
        [TestCase(nameof(TppLensFlareShapeNode.useLimitDistanceOfShapes), 0x164A32CA14ECUL)]
        [TestCase(nameof(FxBulletLineProgramEffectNode.lineOrbitType), 0x9444ECCE68E7UL)]
        [TestCase(nameof(FxBulletLineProgramEffectNode.smokeScreenShaftDelayFrame), 0xD4A8781AAC2CUL)]
        [TestCase(nameof(FxBulletLineProgramEffectNode.smokeScreenShaftRandomRange), 0x48E5AE8F8BA3UL)]
        [TestCase(nameof(FxTrailShapeNode.alphaExpandingScale), 0xA2B96A15D311UL)]
        [TestCase(nameof(TppFireMaterialNode.alphaTextureFile), 0x851678D2B2EBUL)]
        [TestCase(nameof(TppFireMaterialNode.baseDistortionSpeed), 0xBB15257A9258UL)]
        [TestCase(nameof(TppFireMaterialNode.bloomColor), 0xDA6C173519E2UL)]
        [TestCase(nameof(TppFireMaterialNode.bloomLuminance), 0x83B274B8DF89UL)]
        [TestCase(nameof(FxChildEmitVectorNode.childEffectName), 0xCF46E4B7906DUL)]
        [TestCase(nameof(TppFireMaterialNode.colorTextureBlendRate), 0x46949ED3A5B6UL)]
        [TestCase(nameof(FxChildEmitVectorNode.createParticleTimeRate), 0x0333F68E107EUL)]
        [TestCase(nameof(TppFireMaterialNode.distortionTextureFile), 0xB1F8FE8AE882UL)]
        [TestCase(nameof(FxSoundCallProgramEffectNode.enableReferenceParticleHeadPosition), 0xDA4810CA0B28UL)]
        public void RecoveredNamesMatchFullExecutableIds(string name, ulong id)
        {
            Assert.AreEqual(id, Hashing.StringId(name));
        }

        [Test]
        public void AllTppNodeSchemasRoundTrip()
        {
            Assert.AreEqual(110, Catalog.Nodes.Count);
            Assert.IsTrue(new FxModuleGraph().ClassId == 107577573034530UL);
            Document graph = new();
            foreach (KeyValuePair<StrCode, Func<NodeData>> entry in Catalog.Nodes)
            {
                NodeData node = entry.Value();
                Assert.AreEqual(entry.Key, node.ClassId);
                Assert.AreEqual(node.GetType().Name, node.ClassName);
                Assert.AreEqual(new StrCode(node.ClassName), node.ClassId);
                graph.Nodes.Add(node);
            }
            byte[] data = writer.Write(graph);
            CollectionAssert.AreEqual(data, writer.Write(reader.Read(data)));
        }

        [Test]
        public void InvalidInputIsRejectedBeforeDereferencingOrNarrowing()
        {
            Assert.Throws<InvalidDataException>(() => writer.Write(new Document()));
            for (int i = 0; i < Example.Length; i++)
                Assert.Throws<InvalidDataException>(() => reader.Read(Example.AsSpan(0, i)));
            foreach (int index in new[] { 0, 3, 15, Example.Length - 1 })
            {
                byte[] damaged = (byte[])Example.Clone();
                damaged[index] ^= 1;
                Assert.Throws<InvalidDataException>(() => reader.Read(damaged));
            }
            Assert.Throws<InvalidDataException>(() => reader.Read(Example.Concat(new byte[1]).ToArray()));
            Document graph = reader.Read(Example);
            graph.Edges.Add(new Edge(graph.Nodes[0].Output(), new FxMultiplyVectorNode().Input()));
            Assert.Throws<InvalidDataException>(() => writer.Write(graph));
        }
    }
}
