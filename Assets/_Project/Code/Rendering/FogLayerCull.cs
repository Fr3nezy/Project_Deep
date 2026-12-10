using UnityEngine;

namespace Deeploration.Rendering
{
    /// <summary>
    /// Non disegna i layer scelti oltre la distanza in cui la nebbia esponenziale quadratica li copre:
    /// cull = margine × √3 / densità (√3/densità è dove la nebbia arriva al 95%). Segue la densità che
    /// BiomeAtmosphereDriver scrive in RenderSettings, quindi la distanza cambia col bioma.
    /// Il far plane resta lungo per i landmark lontani: qui si accorciano solo i layer indicati.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class FogLayerCull : MonoBehaviour
    {
        [Tooltip("Layer che spariscono dentro la nebbia. Solo renderer senza collider: i raycast con maschere esplicite non li vedono.")]
        [SerializeField] private LayerMask layers;
        [Tooltip("Moltiplica la distanza in cui la nebbia è al 95%. 1.2 = sparisce quando è già invisibile.")]
        [SerializeField, Min(1f)] private float margin = 1.2f;

        private Camera cam;
        private readonly float[] distances = new float[32];
        private float appliedDensity = -1f;

        // Niente layerCullSpherical: in URP non è supportato (warning in console), il cull è sul piano di vista.
        private void Awake() => cam = GetComponent<Camera>();

        private void LateUpdate()
        {
            float density = RenderSettings.fog ? RenderSettings.fogDensity : 0f;
            if (Mathf.Approximately(density, appliedDensity)) return;
            appliedDensity = density;

            // 0 = nessun cull per layer (usa il far plane).
            float d = density > 0f ? margin * 1.7320508f / density : 0f;
            for (int i = 0; i < 32; i++) distances[i] = (layers.value & (1 << i)) != 0 ? d : 0f;
            cam.layerCullDistances = distances;
        }

        private void OnDisable()
        {
            if (cam != null) cam.layerCullDistances = new float[32];
            appliedDensity = -1f;
        }
    }
}
