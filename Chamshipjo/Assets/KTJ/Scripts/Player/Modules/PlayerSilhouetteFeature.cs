using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

namespace KTJ
{
    public sealed class PlayerSilhouetteFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader shader;
        Material material;
        SilhouettePass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            if (!shader) return;
            material = CoreUtils.CreateEngineMaterial(shader);
            pass = new SilhouettePass(material);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            var player = PlayerSilhouette.Active;
            if (!material || !player || !player.enableSilhouette || player.silhouetteOpacity <= 0 ||
                data.cameraData.cameraType != CameraType.Game ||
                data.cameraData.renderType != CameraRenderType.Base) return;

            var color = player.silhouetteColor;
            color.a = player.silhouetteOpacity;
            material.SetColor("_SilhouetteTint", color);
            material.SetFloat("_SilhouetteCutoff", player.alphaThreshold);
            renderer.EnqueuePass(pass);
        }

        sealed class SilhouettePass : ScriptableRenderPass
        {
            readonly Material material;
            readonly int worldLayers = ~LayerMask.GetMask("UI");
            static readonly ShaderTagId SpriteTag = new ShaderTagId("Universal2D");
            static readonly ShaderTagId UnlitTag = new ShaderTagId("SRPDefaultUnlit");

            public SilhouettePass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            }

            sealed class MaskData { public RendererListHandle sprites; }
            sealed class OverlayData { public TextureHandle mask; public Material material; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var camera = frame.Get<UniversalCameraData>();
                var resources = frame.Get<UniversalResourceData>();
                var desc = camera.cameraTargetDescriptor;
                desc.depthStencilFormat = GraphicsFormat.None;
                desc.graphicsFormat = GraphicsFormat.R8G8B8A8_UNorm;
                desc.msaaSamples = 1;
                var mask = UniversalRenderer.CreateRenderGraphTexture(graph, desc, "Player coverage", false);

                using (var builder = graph.AddRasterRenderPass<MaskData>("Player coverage", out var data))
                {
                    var order = new SortingSettings(camera.camera) { criteria = SortingCriteria.CommonTransparent };
                    var draw = new DrawingSettings(SpriteTag, order) { overrideMaterial = material, overrideMaterialPassIndex = 0 };
                    draw.SetShaderPassName(1, UnlitTag);
                    var filter = new FilteringSettings(RenderQueueRange.transparent, worldLayers);
                    var list = new RendererListParams(frame.Get<UniversalRenderingData>().cullResults, draw, filter);
                    data.sprites = graph.CreateRendererList(list);
                    builder.UseRendererList(data.sprites);
                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (MaskData d, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.ClearRenderTarget(RTClearFlags.Color, Color.black, 1, 0);
                        ctx.cmd.DrawRendererList(d.sprites);
                    });
                }

                using (var builder = graph.AddRasterRenderPass<OverlayData>("Occluded player", out var data))
                {
                    data.mask = mask;
                    data.material = material;
                    builder.UseTexture(mask);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (OverlayData d, RasterGraphContext ctx) =>
                        Blitter.BlitTexture(ctx.cmd, d.mask, new Vector4(1, 1, 0, 0), d.material, 1));
                }
            }
        }
    }
}
