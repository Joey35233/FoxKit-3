using Fox.Fx;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fox.EdFx
{
    public sealed class EffectNodeView : NodeView<ToolkitNode>
    {
        private NodeBrowser browser;
        private Label caption;

        public override void OnViewBuilt()
        {
            VisualElement card = View.Root;
            NodeClass schema = Node.Definition;
            card.AddToClassList("fox-node");
            card.AddToClassList(NodeBrowser.Category(schema));
            card.tooltip = schema.Name;
            card.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0)
                    browser?.Inspect(Node);
            }, TrickleDown.TrickleDown);
            card.style.minWidth = Layout.Width(Node);
            VisualElement options = card.Q("node-options");
            if (options == null)
                return;

            if (schema.HasEffectInput)
            {
                options.Add(new Button(() => Menu.Export((ToolkitGraph)Node.Graph)) { text = "Export VFX" });
            }
            else if (schema.Outputs[0].Kind == PortKind.Material)
            {
                INodeOption texture = Node.GetNodeOptionByName("textureFile");
                if (texture == null || !texture.TryGetValue(out string path) || string.IsNullOrEmpty(path))
                    return;
                string asset = path.StartsWith("/") ? Fs.FileSystem.GetUnityPathFromFoxPath(path) : path;
                if (asset.EndsWith(".ftex", System.StringComparison.OrdinalIgnoreCase))
                    asset = System.IO.Path.ChangeExtension(asset, ".dds");
                Texture2D image = AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
                if (image != null)
                {
                    Image preview = new() { image = image, tooltip = path, scaleMode = ScaleMode.ScaleToFit };
                    preview.AddToClassList("fox-texture");
                    options.parent.Insert(options.parent.IndexOf(options) + 1, preview);
                }
            }
        }

        public override void OnViewAttached()
        {
            // Outputs inherit the node category. Inputs follow their own declared slot kinds.
            int slot = 0;
            View.Root.Query(className: "ge-port--direction-input").ForEach(port =>
            {
                PortKind kind = Node.Inputs[slot++].Kind;
                if (kind != PortKind.Effect)
                    port.AddToClassList(kind.ToString());
            });

            VisualElement canvas = View.Root.parent;
            while (canvas != null && !canvas.ClassListContains("ge-graph-view"))
                canvas = canvas.parent;
            if (Node.Graph is ToolkitGraph graph)
                browser = NodeBrowser.Install(canvas, graph);
            if (browser != null)
            {
                browser.CaptionsChanged += UpdateCaption;
                UpdateCaption();
            }
        }

        public override void OnViewDetached()
        {
            if (browser != null)
                browser.CaptionsChanged -= UpdateCaption;
            browser = null;
        }

        private void UpdateCaption()
        {
            string text = browser.Caption(Node.ID);
            if (text == null && caption == null)
                return;
            float width = Layout.Width(Node, text != null);
            View.Root.style.minWidth = width;
            if (text == null)
            {
                caption.RemoveFromHierarchy();
                caption = null;
                return;
            }
            if (caption == null)
            {
                VisualElement title = View.Root.Q("title-icon-container");
                caption = new Label { enableRichText = false };
                caption.AddToClassList("fox-variation");
                title.parent.Insert(title.parent.IndexOf(title) + 1, caption);
            }
            caption.style.maxWidth = width - 4;
            caption.tooltip = text;
            caption.text = text.Replace("\n", " · ");
        }
    }
}
