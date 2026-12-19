using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;

public class Water_Volume : ScriptableRendererFeature
{
    [System.Serializable]
    public class _Settings
    {
        public Material material;
        public RenderPassEvent renderPass = RenderPassEvent.AfterRenderingSkybox;
    }
    public _Settings settings = new _Settings();
    WaterPass pass;

    public override void Create()
    {
        pass?.Release();
        if (!settings.material) settings.material=Resources.Load<Material>("Water_Volume");
        pass=new WaterPass(settings.material){renderPassEvent=settings.renderPass};
    }

    public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data)
    {
        if (settings.material && !data.cameraData.isPreviewCamera &&
            data.cameraData.cameraType!=CameraType.Reflection && data.cameraData.renderType==CameraRenderType.Base)
            renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing) => pass?.Release();

    sealed class WaterPass : ScriptableRenderPass
    {
        readonly Material effect;
        RTHandle buffer;
        public WaterPass(Material material)
        {
            effect=material;
            requiresIntermediateTexture=true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }
        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources=frame.Get<UniversalResourceData>();
            if(resources.isActiveTargetBackBuffer || !effect)return;
            var input=resources.activeColorTexture;
            var desc=graph.GetTextureDesc(input);
            desc.name="WaterWorks volume";
            desc.clearBuffer=false;
            var output=graph.CreateTexture(desc);
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(input,output,effect,0),passName:desc.name);
            resources.cameraColor=output;
        }

        [System.Obsolete("Compatibility Mode only")]
        public override void Execute(ScriptableRenderContext context,ref RenderingData data)
        {
            if(!effect)return;
            var source=data.cameraData.renderer.cameraColorTargetHandle;
            var desc=data.cameraData.cameraTargetDescriptor;
            desc.depthBufferBits=0;
            desc.msaaSamples=1;
            RenderingUtils.ReAllocateHandleIfNeeded(ref buffer,desc,name:"WaterWorks copy");
            var cmd=CommandBufferPool.Get("WaterWorks volume");
            try
            {
                Blitter.BlitCameraTexture(cmd,source,buffer,effect,0);
                Blitter.BlitCameraTexture(cmd,buffer,source);
                context.ExecuteCommandBuffer(cmd);
            }
            finally { CommandBufferPool.Release(cmd); }
        }
        public void Release()=>buffer?.Release();
    }
}
