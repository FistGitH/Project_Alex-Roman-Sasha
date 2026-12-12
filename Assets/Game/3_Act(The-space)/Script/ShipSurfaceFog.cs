using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class ShipSurfaceFog : MonoBehaviour
{
    [SerializeField] private Material fogMaterial = null;
    private FogPass pass;

    private void OnEnable()
    {
        pass = new FogPass(fogMaterial);
        RenderPipelineManager.beginCameraRendering += Enqueue;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Enqueue;
        pass = null;
    }

    private void Enqueue(ScriptableRenderContext context, Camera camera)
    {
        if (!fogMaterial || camera.cameraType == CameraType.Preview || !UniversalRenderPipeline.asset)
            return;

        var renderer = camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)
            ? data.scriptableRenderer
            : UniversalRenderPipeline.asset.scriptableRenderer;
        renderer?.EnqueuePass(pass);
    }

    private sealed class FogPass : ScriptableRenderPass
    {
        // The map renderers keep their original light layer and also carry bit 7.
        private readonly FilteringSettings filter = new FilteringSettings(RenderQueueRange.opaque, -1, 1u << 7);
        private readonly List<ShaderTagId> tags = new List<ShaderTagId>
        {
            new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit"), new ShaderTagId("UniversalGBuffer")
        };
        private readonly Material material;

        private sealed class PassData
        {
            public RendererListHandle surfaces;
        }

        public FogPass(Material material)
        {
            this.material = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var renderData = frame.Get<UniversalRenderingData>();
            var camera = frame.Get<UniversalCameraData>();
            var drawing = RenderingUtils.CreateDrawingSettings(tags, renderData, camera,
                frame.Get<UniversalLightData>(), camera.defaultOpaqueSortFlags);
            drawing.overrideMaterial = material;
            drawing.overrideMaterialPassIndex = 0;
            var surfaces = graph.CreateRendererList(new RendererListParams(renderData.cullResults, drawing, filter));
            var targets = frame.Get<UniversalResourceData>();
            using var builder = graph.AddRasterRenderPass<PassData>("Ship interior haze", out var data);
            data.surfaces = surfaces;
            builder.UseRendererList(surfaces);
            builder.SetRenderAttachment(targets.activeColorTexture, 0, AccessFlags.ReadWrite);
            builder.SetRenderAttachmentDepth(targets.activeDepthTexture, AccessFlags.Read);
            builder.SetRenderFunc((PassData info, RasterGraphContext ctx) => ctx.cmd.DrawRendererList(info.surfaces));
        }
    }
}
