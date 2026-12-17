using System;
using System.Collections.Generic;
using System.Linq;
using Fox.EdFx.Nodes;
using Fox.Fx;
using NUnit.Framework;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;
using Data = Fox.Fx.Nodes;

namespace Fox.EdFx.Tests
{
    public class ToolkitTests
    {
        private string path;
        private ToolkitGraph graph;

        [SetUp]
        public void CreateGraph()
        {
            path = AssetDatabase.GenerateUniqueAssetPath("Assets/ToolkitTest.foxvfx");
            graph = GraphDatabase.CreateGraph<ToolkitGraph>(path);
        }

        [TearDown]
        public void DeleteGraph() => AssetDatabase.DeleteAsset(path);

        private ToolkitGraph Reload()
        {
            GraphDatabase.SaveGraph(graph);
            return GraphDatabase.LoadGraphForImporter<ToolkitGraph>(path);
        }

        [Test]
        public void AllDefinitionsSurviveToolkitSerialization()
        {
            Document document = new();
            foreach (Func<NodeData> create in Catalog.Nodes.Values)
                document.Nodes.Add(create());
            Data.FxAddPoolVectorNode vector = document.Nodes.OfType<Data.FxAddPoolVectorNode>().Single();
            vector.lengthClampMax = -3.25f;
            vector.outputType = uint.MaxValue;
            vector.vectorName = "霧";
            Data.FxModuleGraph root = document.Nodes.OfType<Data.FxModuleGraph>().Single();
            root.boundingBoxOffsetPos = new Vector4(1, 2, -3, 4);
            root.debugInfo = true;
            root.effectName = new StrCode("test");
            root.playMode = FxPlayModeType.LOOP;
            Data.FxKeyframeVectorNode keys = document.Nodes.OfType<Data.FxKeyframeVectorNode>().Single();
            keys.xTimes = new float[0];
            keys.yValues = new[] { 1f, 3.5f };
            document.Nodes.OfType<Data.FxGraphEmitNode>().Single().unknown_A4842DF8 = new[] { -1f, 2f };
            document.Nodes.OfType<Data.FxMultipleVectorNode>().Single().defaultVectors = new[] { Vector4.zero, Vector4.one };
            document.Nodes.OfType<Data.TppWeatherScrollAnimationMaterialNode>().Single().scrollTextureFile = new[] { "", "霧" };
            document.Nodes.OfType<Data.FxCloneShapeNode>().Single().modelFile =
                HashingBitConverter.ToPathFileNameAndExtCode(ulong.MaxValue);
            VfxFileWriter writer = new();
            byte[] original = writer.Write(document);
            graph.Populate(document);
            keys.yValues[0] = -99f;
            Vector2 position = new(-13, 400);
            graph.GetNode(0).Position = position;
            ToolkitGraph saved = Reload();
            Assert.AreEqual(position, saved.GetNode(0).Position);
            CollectionAssert.AreEqual(original, writer.Write(saved.ToDocument()));
        }

        [Test]
        public void BranchesFollowRootSlotsAndUseShortEditorTitles()
        {
            Data.FxModuleGraph root = new();
            Data.FxSprite2DShapeNode lower = new();
            Data.FxSpriteRotShapeNode upper = new();
            Data.FxConstVectorNode vector = new();
            Document document = new()
            {
                Nodes = { root, lower, upper, vector },
                Edges =
                {
                    new Edge(lower.Output(), root.Input(7)),
                    new Edge(upper.Output(), root.Input(2)),
                    new Edge(vector.Output(), upper.Input(3))
                }
            };
            graph.Populate(document);
            ToolkitGraph saved = Reload();
            FxModuleGraph module = saved.GetNodes().OfType<FxModuleGraph>().Single();
            FxSpriteRotShapeNode sprite = saved.GetNodes().OfType<FxSpriteRotShapeNode>().Single();
            FxSprite2DShapeNode sprite2D = saved.GetNodes().OfType<FxSprite2DShapeNode>().Single();
            FxConstVectorNode constant = saved.GetNodes().OfType<FxConstVectorNode>().Single();
            Assert.AreEqual("Root", module.Title);
            Assert.AreEqual("SpriteRot", sprite.Title);
            Assert.AreEqual("Sprite2D", sprite2D.Title);
            Assert.AreEqual("Constant", constant.Title);
            Assert.AreEqual("position", sprite.GetInputPort(3).DisplayName);
            Assert.Less(constant.Position.x, sprite.Position.x);
            Assert.Less(sprite.Position.x, module.Position.x);
            Assert.Less(sprite.Position.y, sprite2D.Position.y);
            VfxFileWriter writer = new();
            CollectionAssert.AreEqual(writer.Write(document), writer.Write(saved.ToDocument()));
        }

        [Test]
        public void NamedPortsKeepTheirBinarySlotsAfterReload()
        {
            FxPointLightShapeNode light = new();
            FxLocusBladeShapeNode trail = new();
            FxConstVectorNode constant = new();
            graph.AddNode(light);
            graph.AddNode(trail);
            graph.AddNode(constant);
            CollectionAssert.AreEqual(new[] { "emit", "life", "position", "color", "incandescence", "range" },
                light.GetInputPorts().Select(port => port.DisplayName));
            CollectionAssert.AreEqual(new[] { "emit", "life", "beginPosition", "endPosition" },
                trail.GetInputPorts().Select(port => port.DisplayName));

            IPort output = constant.GetOutputPortByName("output");
            Assert.IsTrue(graph.Connect(output, light.GetInputPortByName("incandescence")));
            Assert.IsTrue(graph.Connect(output, trail.GetInputPortByName("endPosition")));
            Document saved = Reload().ToDocument();
            Edge lightWire = saved.Edges.Single(edge => edge.Target.Node is Data.FxPointLightShapeNode);
            Edge trailWire = saved.Edges.Single(edge => edge.Target.Node is Data.FxLocusBladeShapeNode);
            Assert.AreEqual(4, lightWire.Target.Slot);
            Assert.AreEqual(3, trailWire.Target.Slot);
            Assert.AreEqual("incandescence", lightWire.Target.Name);
            Assert.AreEqual("endPosition", trailWire.Target.Name);
        }

        [Test]
        public void VectorTitlesAndOperandsMatchTheFxTree()
        {
            FxMultiplyVectorNode multiply = new();
            FxCompositionVectorNode add = new();
            FxSubtractionVectorNode subtract = new();
            FxAddPoolVectorNode pool = new();
            FxLodVectorNode lod = new();
            FxCameraCorrectionVectorNode camera = new();
            foreach (ToolkitNode node in new ToolkitNode[] { multiply, add, subtract, pool, lod, camera })
                graph.AddNode(node);

            Assert.AreEqual("x", multiply.Title);
            Assert.AreEqual("+", add.Title);
            Assert.AreEqual("-", subtract.Title);
            Assert.AreEqual("AddPool", pool.Title);
            Assert.AreEqual("LodVector", lod.Title);
            Assert.AreEqual("CameraCorrection", camera.Title);
            foreach (ToolkitNode node in new ToolkitNode[] { multiply, add, subtract })
            {
                Assert.AreEqual("first", node.GetInputPort(0).DisplayName);
                Assert.AreEqual("second", node.GetInputPort(1).DisplayName);
            }
        }

        [Test]
        public void RecoveredNamesAreToolkitOptionKeys()
        {
            FxAddPoolVectorNode node = new();
            graph.AddNode(node);
            Assert.IsTrue(node.GetNodeOptionByName("lengthClampMax").TrySetValue(7.5f));
            FxModuleGraph root = new();
            graph.AddNode(root);
            Vector4 size = new(1, 2, 3, 4);
            Assert.IsTrue(root.GetNodeOptionByName("boundingBoxSize").TrySetValue(size));
            INodeOption debugInfo = root.GetNodeOptionByName("debugInfo");
            Assert.AreEqual(typeof(bool), debugInfo.DataType);
            Assert.IsTrue(debugInfo.TrySetValue(true));
            Assert.IsTrue(root.GetNodeOptionByName("playMode").TrySetValue(FxPlayModeType.LOOP));
            Document saved = Reload().ToDocument();
            Assert.AreEqual(7.5f, ((Data.FxAddPoolVectorNode)saved.Nodes[0]).lengthClampMax);
            Data.FxModuleGraph module = (Data.FxModuleGraph)saved.Nodes[1];
            Assert.AreEqual(size, module.boundingBoxSize);
            Assert.IsTrue(module.debugInfo);
            Assert.AreEqual(FxPlayModeType.LOOP, module.playMode);
        }

        [Test]
        public void AllLibraryEntriesHaveHelp()
        {
            foreach (NodeClass schema in ToolkitNode.Library.Keys)
                Assert.IsFalse(string.IsNullOrWhiteSpace(ToolkitNode.Library[schema].Description), schema.Name);
        }

        [Test]
        public void ImportAndArrangeGroupVariationsInListOrderWithoutChangingTheDocument()
        {
            Data.FxPointLightShapeNode original = new();
            Data.FxPointLightShapeNode red = new();
            Data.FxPointLightShapeNode blue = new();
            Data.FxModuleGraph root = new();
            Data.FxPointLightShapeNode other = new();
            Document document = new()
            {
                Nodes = { root, blue, other, original, red },
                Edges = { new Edge(original.Output(), root.Input()), new Edge(other.Output(), root.Input(1)) },
                Variations =
                {
                    new Variation { Name = "Red", Replacements = { new NodeReplacement(original, red) } },
                    new Variation { Name = "Blue", Replacements = { new NodeReplacement(original, blue) } }
                }
            };
            graph.Populate(document);
            Vector2[] positions = graph.OrderedNodes().Select(node => node.Position).ToArray();
            Assert.AreEqual(positions[3].x, positions[4].x);
            Assert.AreEqual(positions[3].x, positions[1].x);
            Assert.Less(positions[3].y, positions[4].y);
            Assert.Less(positions[4].y, positions[1].y);
            Assert.Less(positions[1].y, positions[2].y);
            graph.GetNode(1).Position = new Vector2(400, 700);
            Menu.Arrange(graph);
            CollectionAssert.AreEqual(positions, graph.OrderedNodes().Select(node => node.Position));
            ToolkitGraph saved = Reload();
            VfxFileWriter writer = new();
            CollectionAssert.AreEqual(writer.Write(document), writer.Write(saved.ToDocument()));
            List<ToolkitNode> nodes = saved.OrderedNodes();
            Dictionary<Hash128, string> captions = NodeBrowser.VariationCaptions(nodes, saved.Variations);
            Assert.AreEqual("Original #3", captions[nodes[3].ID]);
            Assert.AreEqual("Red replaces #3", captions[nodes[4].ID]);
            Assert.AreEqual("Blue replaces #3", captions[nodes[1].ID]);
            Assert.IsFalse(captions.ContainsKey(nodes[2].ID));
        }

        [Test]
        public void ToolkitEditsUseLivePortsAndStableVariationReferences()
        {
            Data.FxConstVectorNode removed = new();
            Data.FxConstVectorNode retained = new();
            Data.FxMultiplyVectorNode product = new();
            Document document = new()
            {
                Nodes = { removed, retained, product },
                Edges =
                {
                    new Edge(retained.Output(), product.Input(1)),
                    new Edge(removed.Output(), product.Input())
                },
                Variations =
                {
                    new Variation
                    {
                        Name = "stormy weather",
                        Replacements =
                        {
                            new NodeReplacement(product, retained),
                            new NodeReplacement(removed, retained)
                        }
                    }
                }
            };
            VfxFileWriter writer = new();
            graph.Populate(document);
            CollectionAssert.AreEqual(writer.Write(document), writer.Write(graph.ToDocument()));
            Assert.Less(graph.GetNode(0).Position.x, graph.GetNode(2).Position.x);
            graph.RemoveNode(graph.GetNode(0));
            FxConstVectorNode source = new();
            graph.AddNode(source);
            Assert.IsTrue(source.GetNodeOptionByName("force").TrySetValue(7.75f));
            FxMultiplyVectorNode target = graph.GetNodes().OfType<FxMultiplyVectorNode>().Single();
            Assert.IsTrue(graph.Connect(source.GetOutputPort(0), target.GetInputPort(0)));

            Document result = Reload().ToDocument();
            Assert.AreEqual(2, result.Edges.Count);
            Assert.AreSame(result.Nodes[0], result.Edges[0].Source.Node);
            Assert.AreEqual(1, result.Edges[0].Target.Slot);
            Assert.AreSame(result.Nodes[2], result.Edges[1].Source.Node);
            Assert.AreSame(result.Nodes[1], result.Edges[1].Target.Node);
            Assert.AreEqual(7.75f, ((Data.FxConstVectorNode)result.Nodes[2]).force);
            Assert.AreEqual("stormy weather", result.Variations.Single().Name);
            NodeReplacement replacement = result.Variations.Single().Replacements.Single();
            Assert.AreSame(result.Nodes[1], replacement.OriginalNode);
            Assert.AreSame(result.Nodes[0], replacement.ReplacementNode);
        }

        [Test]
        public void RecoveredPortsConnectWithoutManualSetup()
        {
            Data.FxTimeCircleVectorNode time = new();
            Data.WindFxWindFlowVectorNode wind = new();
            Data.FxRopeLineShapeNode rope = new();
            Data.TppGlassMaterialNode glass = new();
            Document document = new()
            {
                Nodes = { time, wind, rope, glass },
                Edges =
                {
                    new Edge(time.Output(), wind.Input(1)),
                    new Edge(wind.Output(), rope.Input(10)),
                    new Edge(glass.Output(), rope.Input(2))
                }
            };
            graph.Populate(document);
            VfxFileWriter writer = new();
            CollectionAssert.AreEqual(writer.Write(document), writer.Write(Reload().ToDocument()));
        }

        [Test]
        public void ModuleEffectsPreserveSparseSlotsAndAllocateFreeOnes()
        {
            Data.FxModuleGraph root = new();
            Data.FxLineShapeNode line = new();
            Data.TppCigaretteSmokeProgramEffectNode smoke = new();
            Document document = new()
            {
                Nodes = { root, line, smoke },
                Edges =
                {
                    new Edge(line.Output(), root.Input(37)),
                    new Edge(smoke.Output(), root.Input(0))
                }
            };
            graph.Populate(document);
            FxModuleGraph module = graph.GetNodes().OfType<FxModuleGraph>().Single();
            Assert.AreEqual(1, module.InputPortCount);
            FxUpdateSleepControlNode control = new();
            graph.AddNode(control);
            Assert.IsTrue(graph.Connect(control.GetOutputPort(0), module.GetInputPort(0)));
            FxConstVectorNode vector = new();
            graph.AddNode(vector);
            Assert.IsFalse(graph.IsConnectionAllowed(vector.GetOutputPort(0), module.GetInputPort(0)));
            Document copy = Reload().ToDocument();
            CollectionAssert.AreEqual(new byte[] { 37, 0, 1 }, copy.Edges.Select(edge => edge.Target.Slot));
            CollectionAssert.AreEqual(new[] { PortKind.Shape, PortKind.ProgramEffect, PortKind.Control },
                copy.Edges.Select(edge => edge.Source.Kind));
        }
    }
}
