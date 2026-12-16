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

            // dimezzamenti bilineari per la luce dello sporco: 5 = 1/32, a 1080p 60x34 texel, cioè già sfocata.
            // Ogni passo media 2x2 texel, così una flare piccola non sparisce né sfarfalla.
            private const int GlowSteps = 5;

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
                material.SetVector(Params2Id, new Vector4(settings.scanlines.value, dirt ? settings.dirtIntensity.value : 0f, 0f, 0f));

                TextureHandle source = resources.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_AnalogLookTarget";
                desc.clearBuffer = false;
                TextureHandle destination = renderGraph.CreateTexture(desc);

                // copia piccola e sfocata dell'immagine: la luminosità che accende lo sporco (flare comprese).
                // Niente mip automatici: con Render Graph non venivano generati e lo sporco restava nero.
                TextureHandle glow = TextureHandle.nullHandle;
                if (dirt)
                {
                    material.SetTexture(DirtTexId, settings.dirtTexture.value);
                    glow = source;
                    TextureDesc glowDesc = desc;
                    glowDesc.msaaSamples = MSAASamples.None;
                    glowDesc.filterMode = FilterMode.Bilinear;
                    for (int i = 0; i < GlowSteps; i++)
                    {
                        glowDesc.name = "_AnalogDirtGlow" + i;
                        glowDesc.width = Mathf.Max(1, glowDesc.width / 2);
                        glowDesc.height = Mathf.Max(1, glowDesc.height / 2);
                        TextureHandle half = renderGraph.CreateTexture(glowDesc);
                        renderGraph.AddBlitPass(glow, half, Vector2.one, Vector2.zero, passName: "Analog Look Dirt Glow");
                        glow = half;
                    }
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
