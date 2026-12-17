using System;
using System.Collections.Generic;
using System.IO;
using Fox.Fx;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Fox.EdFx
{
    internal static class Menu
    {
        private static bool IsGraph(string path) =>
            !string.IsNullOrEmpty(path) && path.EndsWith("." + ToolkitGraph.Extension, StringComparison.OrdinalIgnoreCase);

        [MenuItem("FoxKit/VFX Editor")]
        private static void Open()
        {
            if (IsGraph(AssetDatabase.GetAssetPath(Selection.activeObject)))
                AssetDatabase.OpenAsset(Selection.activeObject);
            else
            {
                string path = EditorUtility.OpenFilePanel("Open Fox VFX graph", Application.dataPath, ToolkitGraph.Extension);
                if (string.IsNullOrEmpty(path))
                    return;
                Object asset = AssetDatabase.LoadMainAssetAtPath(FileUtil.GetProjectRelativePath(path));
                if (asset)
                    AssetDatabase.OpenAsset(asset);
                else
                    EditorUtility.DisplayDialog("VFX Editor", "Choose a .foxvfx graph in this Unity project.", "OK");
            }
        }

        [MenuItem("FoxKit/Import/VFX")]
        private static void Import()
        {
            string source = Fs.FileUtils.OpenFilePanel("Import TPP VFX", "vfx");
            if (string.IsNullOrEmpty(source))
                return;
            try
            {
                Document document = new VfxFileReader().Read(File.ReadAllBytes(source));
                Create(document, System.IO.Path.GetFileNameWithoutExtension(source));
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                EditorUtility.DisplayDialog("VFX import failed", e.Message, "OK");
            }
        }

        [MenuItem("Assets/Create/FoxKit/VFX Graph")]
        private static void NewGraph()
        {
            Document document = new();
            document.Nodes.Add(new Fx.Nodes.FxModuleGraph());
            Create(document, "New VFX");
        }

        private static void Create(Document document, string name)
        {
            string path = EditorUtility.SaveFilePanelInProject("Save VFX Graph", name, ToolkitGraph.Extension, "Choose a graph asset.");
            if (string.IsNullOrEmpty(path))
                return;
            if (File.Exists(path))
                path = AssetDatabase.GenerateUniqueAssetPath(path);

            ToolkitGraph graph = GraphDatabase.CreateGraph<ToolkitGraph>(path);
            try
            {
                graph.Populate(document);
                GraphDatabase.SaveGraph(graph);
            }
            catch
            {
                AssetDatabase.DeleteAsset(path);
                throw;
            }

            Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(path);
            AssetDatabase.OpenAsset(Selection.activeObject);
        }

        [MenuItem("FoxKit/Export/VFX", true)]
        private static bool CanExport() => IsGraph(AssetDatabase.GetAssetPath(Selection.activeObject));

        [MenuItem("FoxKit/Export/VFX")]
        private static void ExportSelected()
        {
            Export(GraphDatabase.LoadGraph<ToolkitGraph>(AssetDatabase.GetAssetPath(Selection.activeObject)));
        }

        internal static void Export(ToolkitGraph graph)
        {
            try
            {
                byte[] data = new VfxFileWriter().Write(graph.ToDocument());
                string path = EditorUtility.SaveFilePanel("Export TPP VFX", Fs.FsModule.ExternalBasePath, graph.Name, "vfx");
                if (!string.IsNullOrEmpty(path))
                    File.WriteAllBytes(path, data);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            {
                EditorUtility.DisplayDialog("VFX export failed", e.Message, "OK");
            }
        }

        internal static void Arrange(ToolkitGraph graph)
        {
            List<ToolkitNode> nodes = graph.OrderedNodes();
            graph.UndoBeginRecordGraph("Arrange VFX");
            try
            {
                Layout.Arrange(nodes, graph.OrderedWires(nodes), graph.Variations);
            }
            finally
            {
                graph.UndoEndRecordGraph();
            }
        }

        [GraphMenu(typeof(ToolkitGraph))]
        private static void GraphMenu(GraphMenuContext context)
        {
            ToolkitGraph graph = (ToolkitGraph)context.Graph;
            context.AppendAction("VFX/Arrange", () => Arrange(graph));
            context.AppendAction("VFX/Export VFX", () => Export(graph));
        }
    }

    [GraphToolbarElement("Fox/VFX", typeof(ToolkitGraph))]
    public sealed class Toolbar : EditorToolbarDropdown, IAccessContainerWindow
    {
        public EditorWindow containerWindow { get; set; }

        public Toolbar()
        {
            text = "VFX";
            // Empty graphs have no node views to initialize the browser.
            RegisterCallback<AttachToPanelEvent>(_ => schedule.Execute(() =>
            {
                if (containerWindow is IGraphWindow { Graph: ToolkitGraph graph })
                    NodeBrowser.Install(containerWindow.rootVisualElement.Q(className: "ge-graph-view"), graph);
            }));
            clicked += () =>
            {
                if (containerWindow is not IGraphWindow { Graph: ToolkitGraph graph })
                    return;
                GenericMenu menu = new();
                menu.AddItem(new GUIContent("Arrange"), false, () => Menu.Arrange(graph));
                menu.AddItem(new GUIContent("Export VFX"), false, () => Menu.Export(graph));
                menu.ShowAsContext();
            };
        }
    }
}
