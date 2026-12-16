using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Oscillazione di un oggetto galleggiante tenuto da un cavo teso (cartelli appesi al corpo morto).
    /// Inclina il proprio transform attorno al suo pivot (l'attacco del cavo in basso) con rumore Perlin
    /// su due assi orizzontali, come la corrente sulla mina navale. Solo rotazione, niente fisica.
    /// </summary>
    public sealed class HangingSway : MonoBehaviour
    {
        [Tooltip("Inclinazione massima, in gradi.")]
        [SerializeField, Range(0f, 15f)] private float swayAngle = 3f;

        [Tooltip("Durata media di un'oscillazione, in secondi.")]
        [SerializeField, Min(0.5f)] private float swayPeriod = 7f;

        [Tooltip("Rotazione lenta attorno al cavo, in gradi.")]
        [SerializeField, Range(0f, 15f)] private float twistAngle = 2f;

        private Quaternion rest;
        private float seed;

        private void Awake()
        {
            rest = transform.localRotation;
            // fase dalla posizione: cartelli vicini non oscillano insieme
            Vector3 p = transform.position;
            seed = Mathf.Abs(p.x * 0.731f + p.z * 1.379f) % 100f;
        }

        private void Update()
        {
            float t = Time.time / swayPeriod + seed;
            float x = (Mathf.PerlinNoise(t, 0.37f) * 2f - 1f) * swayAngle;
            float z = (Mathf.PerlinNoise(0.71f, t) * 2f - 1f) * swayAngle;
            float y = (Mathf.PerlinNoise(t * 0.5f, 5.3f) * 2f - 1f) * twistAngle;
            transform.localRotation = rest * Quaternion.Euler(x, y, z);
        }
    }
}
