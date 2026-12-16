using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Deeploration.Rendering
{
    /// <summary>
    /// Renderer feature che applica l'override AnalogLook dopo il post-processing.
    /// Si attiva solo se nel Volume stack c'è un AnalogLook con intensità maggiore di zero.
    /// </summary>
    public sealed class AnalogLookFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader shader;
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.AfterRenderingPostProcessing;

        private Material material;
        private AnalogLookPass pass;

        public override void Create()
        {
            if (shader == null)
            {
                shader = Shader.Find("Hidden/Deeplonauts/AnalogLook");
            }

            if (shader != null)
            {
                material = CoreUtils.CreateEngineMaterial(shader);
            }

            pass = new AnalogLookPass(material) { renderPassEvent = passEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || !renderingData.cameraData.postProcessEnabled)
            {
                return;
            }

            AnalogLook settings = VolumeManager.instance.stack.GetComponent<AnalogLook>();
            if (settings != null && settings.IsActive())
            {
                renderer.EnqueuePass(pass);
            }
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
        }

        private sealed class AnalogLookPass : ScriptableRenderPass
        {
            private static readonly int ParamsId = Shader.PropertyToID("_AnalogParams");
            private static readonly int Params2Id = Shader.PropertyToID("_AnalogParams2");
            private static readonly int DirtTexId = Shader.PropertyToID("_DirtTex");
            private static readonly int DirtGlowId = Shader.PropertyToID("_DirtGlow");

            // mip della copia a 1/4 letto per la luce dello sporco: a 1080p circa 60x34 texel, cioè già sfocata
            private const float GlowMip = 3f;

            private sealed class PassData
            {
                public Material material;
                public TextureHandle source;
                public TextureHandle glow;
            }

            private readonly Material material;

            public AnalogLookPass(Material material)
            {
                this.material = material;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer)
                {
                    return;
                }

                AnalogLook settings = VolumeManager.instance.stack.GetComponent<AnalogLook>();
                UniversalCameraData camera = frameData.Get<UniversalCameraData>();
                // la dimensione del pixel è data a 1080p e scala con l'altezza del target; intera, altrimenti
                // le celle escono di larghezze diverse e compaiono strisce
                float pixel = Mathf.Max(1f, Mathf.Round(settings.pixelSize.value * camera.cameraTargetDescriptor.height / 1080f));
                material.SetVector(ParamsId, new Vector4(settings.intensity.value, pixel, settings.colorLevels.value, settings.dither.value));
                bool dirt = settings.HasDirt;
                material.SetVector(Params2Id, new Vector4(settings.scanlines.value, dirt ? settings.dirtIntensity.value : 0f, GlowMip, 0f));

                TextureHandle source = resources.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_AnalogLookTarget";
                desc.clearBuffer = false;
                TextureHandle destination = renderGraph.CreateTexture(desc);

                // copia piccola con mip: il mip alto è la luminosità sfocata che accende lo sporco (flare comprese)
                TextureHandle glow = TextureHandle.nullHandle;
                if (dirt)
                {
                    material.SetTexture(DirtTexId, settings.dirtTexture.value);
                    TextureDesc glowDesc = desc;
                    glowDesc.name = "_AnalogDirtGlow";
                    glowDesc.width = Mathf.Max(1, desc.width / 4);
                    glowDesc.height = Mathf.Max(1, desc.height / 4);
                    glowDesc.msaaSamples = MSAASamples.None;
                    glowDesc.useMipMap = true;
                    glowDesc.autoGenerateMips = true;
                    glowDesc.filterMode = FilterMode.Bilinear;
                    glow = renderGraph.CreateTexture(glowDesc);
                    renderGraph.AddBlitPass(source, glow, Vector2.one, Vector2.zero, passName: "Analog Look Dirt Glow");
                }

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Analog Look", out PassData data))
                {
                    data.material = material;
                    data.source = source;
                    data.glow = glow;
                    builder.UseTexture(source);
                    if (dirt)
                    {
                        builder.UseTexture(glow);
                    }

                    builder.SetRenderAttachment(destination, 0);
                    builder.SetRenderFunc((PassData d, RasterGraphContext context) =>
                    {
                        if (d.glow.IsValid())
                        {
                            d.material.SetTexture(DirtGlowId, (RTHandle)d.glow);
                        }

                        Blitter.BlitTexture(context.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, 0);
                    });
                }

                resources.cameraColor = destination;
            }
        }
    }
}
