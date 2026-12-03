using UnityEngine;
using UnityEngine.Rendering;

namespace Deeploration.Rendering
{
    /// <summary>
    /// Fa seguire alla nebbia i Volume dei biomi: ogni frame valuta i Volume nella posizione della camera
    /// su uno stack suo (non quello condiviso, che in Editor aggiorna anche la Scene view) e scrive
    /// colore e densità della nebbia, luce ambiente e sfondo della camera. Solo in Play: in edit mode
    /// restano i RenderSettings della scena.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BiomeAtmosphereDriver : MonoBehaviour
    {
        [Tooltip("Camera che decide in quale bioma si è. Vuoto = Camera.main.")]
        [SerializeField] private Camera targetCamera;
        [Tooltip("Layer dei Volume letti (come il Volume Mask della camera).")]
        [SerializeField] private LayerMask volumeMask = 1;

        private VolumeStack stack;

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
        }

        private void OnDestroy()
        {
            if (stack != null) VolumeManager.instance.DestroyStack(stack);
            stack = null;
        }
    }
}
