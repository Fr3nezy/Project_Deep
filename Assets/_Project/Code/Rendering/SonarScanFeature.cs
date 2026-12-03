using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Deeploration.Rendering
{
    /// <summary>
    /// Renderer feature della scansione del sonar (shader Hidden/Deeplonauts/SonarScan): anello che si allarga dalla
    /// sorgente sulle superfici, con griglia in coordinate mondo. Si accoda solo mentre l'intensità globale
    /// <c>_SonarColor.a</c> è maggiore di zero, cioè mentre un <c>SonarPing</c> corre.
    /// </summary>
    public sealed class SonarScanFeature : ScriptableRendererFeature
    {
        private static readonly int ColorId = Shader.PropertyToID("_SonarColor");

        [SerializeField] private Shader shader;
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;

        private Material material;
        private SonarScanPass pass;

        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hidden/Deeplonauts/SonarScan");
            if (shader != null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new SonarScanPass(material) { renderPassEvent = passEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || renderingData.cameraData.cameraType == CameraType.Preview) return;
            if (Shader.GetGlobalVector(ColorId).w <= 0f) return;
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        private sealed class SonarScanPass : ScriptableRenderPass
        {
            private sealed class PassData
            {
                public TextureHandle source;
                public Material material;
            }

            private readonly Material material;

            public SonarScanPass(Material material)
            {
                this.material = material;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;

                TextureHandle source = resources.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_SonarScanTarget";
                desc.clearBuffer = false;
                TextureHandle destination = renderGraph.CreateTexture(desc);

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Sonar Scan", out PassData data))
                {
                    data.source = source;
                    data.material = material;
                    builder.UseTexture(source);
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(destination, 0);
                    builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                        Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, 0));
                }

                resources.cameraColor = destination;
            }
        }
    }
}
