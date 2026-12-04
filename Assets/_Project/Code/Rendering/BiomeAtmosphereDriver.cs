using UnityEngine;
using UnityEngine.Rendering;

namespace Deeploration.Rendering
{
    /// <summary>
    /// Fa seguire alla nebbia i Volume dei biomi: ogni frame valuta i Volume nella posizione della camera
    /// su uno stack suo (non quello condiviso, che in Editor aggiorna anche la Scene view) e scrive
    /// colore e densità della nebbia, luce ambiente, sfondo della camera e neve marina. Solo in Play: in edit mode
    /// restano i RenderSettings della scena.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BiomeAtmosphereDriver : MonoBehaviour
    {
        [Tooltip("Camera che decide in quale bioma si è. Vuoto = Camera.main.")]
        [SerializeField] private Camera targetCamera;
        [Tooltip("Layer dei Volume letti (come il Volume Mask della camera).")]
        [SerializeField] private LayerMask volumeMask = 1;
        [Tooltip("Neve marina tinta, infittita e rallentata dal bioma. Vuoto = nessuna.")]
        [SerializeField] private ParticleSystem marineSnow;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private VolumeStack stack;
        private ParticleSystemRenderer snowRenderer;
        private MaterialPropertyBlock snowBlock;
        private Color snowBaseColor;
        private float snowBaseRate;
        private int snowBaseMax;

        private void Awake()
        {
            if (marineSnow == null) return;
            snowRenderer = marineSnow.GetComponent<ParticleSystemRenderer>();
            snowBlock = new MaterialPropertyBlock();
            snowBaseColor = snowRenderer.sharedMaterial.GetColor(BaseColorId);
            snowBaseRate = marineSnow.emission.rateOverTimeMultiplier;
            snowBaseMax = marineSnow.main.maxParticles;
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null || !VolumeManager.instance.isInitialized) return;
            stack ??= VolumeManager.instance.CreateStack();
            VolumeManager.instance.Update(stack, targetCamera.transform, volumeMask);
            var a = stack.GetComponent<BiomeAtmosphere>();
            if (a == null) return;
            RenderSettings.fogColor = a.fogColor.value;
            RenderSettings.fogDensity = a.fogDensity.value;
            RenderSettings.ambientLight = a.ambientColor.value;
            targetCamera.backgroundColor = a.fogColor.value;
            if (snowRenderer == null) return;
            // property block: il colore cambia subito, startColor aspetterebbe una vita intera delle particelle
            snowBlock.SetColor(BaseColorId, snowBaseColor * a.snowTint.value);
            snowRenderer.SetPropertyBlock(snowBlock);
            var emission = marineSnow.emission;
            emission.rateOverTimeMultiplier = snowBaseRate * a.snowAmount.value;
            var main = marineSnow.main;
            main.maxParticles = Mathf.CeilToInt(snowBaseMax * a.snowAmount.value);
            main.simulationSpeed = a.snowSpeed.value;
        }

        private void OnDestroy()
        {
            if (stack != null) VolumeManager.instance.DestroyStack(stack);
            stack = null;
        }
    }
}
