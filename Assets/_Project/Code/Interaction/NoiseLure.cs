using Deeploration.Creatures;
using UnityEngine;

namespace Deeploration.Interaction
{
    /// <summary>
    /// Esca sonora: oggetto da lanciare (un <see cref="Grabbable"/> con throwSpeed) che, quando urta qualcosa abbastanza
    /// forte, fa un rumore che sente solo la specie <see cref="listener"/>. Il rumore non è del sub: la lucertola
    /// (<see cref="CreatureAmbush"/>) scava fino all'esca e ci scatta sopra, invece che sulla camera. Serve a farle
    /// toccare una mina a distanza.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class NoiseLure : MonoBehaviour
    {
        [Tooltip("Specie che sente l'esca (Creature_Lizardfish). Vuoto = l'esca è muta.")]
        [SerializeField] private CreatureProfile listener;

        [Tooltip("Manager delle creature. Vuoto = il primo in scena.")]
        [SerializeField] private CreatureManager creatures;

        [Tooltip("Velocità d'urto minima (m/s) perché l'esca faccia rumore.")]
        [SerializeField, Min(0f)] private float minImpactSpeed = 1.2f;

        [Tooltip("Portata del rumore (m, a sensibilità 1; la lucertola la moltiplica per hearingSensitivity).")]
        [SerializeField, Min(0f)] private float noiseRadius = 8f;

        [Tooltip("Secondi per cui il rumore resta udibile dopo l'urto: più della cadenza di ascolto delle creature lontane.")]
        [SerializeField, Min(0.1f)] private float noiseDuration = 2.5f;

        [Tooltip("Secondi minimi fra due rumori (rimbalzi).")]
        [SerializeField, Min(0f)] private float minInterval = 0.5f;

        [Tooltip("Suoni dell'urto (registrazioni), uno a caso, 3D nel punto. Vuoto = solo rumore per le creature.")]
        [SerializeField] private AudioClip[] impactClips;

        [SerializeField, Range(0f, 1f)] private float impactVolume = 0.8f;

        private Grabbable grabbable;
        private float nextNoise;

        /// <summary>Istante dell'ultimo rumore fatto; -infinito se nessuno.</summary>
        public float LastNoiseTime { get; private set; } = float.NegativeInfinity;

        private void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            if (creatures == null) creatures = FindAnyObjectByType<CreatureManager>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (grabbable != null && (grabbable.IsHeld || grabbable.IsSocketed)) return;
            if (collision.relativeVelocity.magnitude < minImpactSpeed) return;
            Ring(collision.GetContact(0).point);
        }

        /// <summary>Fa il rumore dell'esca in <paramref name="point"/> (anche senza urto, per prove e trigger).</summary>
        public void Ring(Vector3 point)
        {
            float now = Time.time;
            if (now < nextNoise) return;
            nextNoise = now + minInterval;
            LastNoiseTime = now;

            if (impactClips != null && impactClips.Length > 0)
            {
                AudioClip clip = impactClips[Random.Range(0, impactClips.Length)];
                if (clip != null) AudioSource.PlayClipAtPoint(clip, point, impactVolume);
            }

            if (creatures == null || listener == null || noiseRadius <= 0f) return;
            CreatureStimulus noise = CreatureStimulus.Noise(point, noiseRadius, fromPlayer: false);
            noise.OnlySpecies = listener;
            creatures.AddPulse(noise, noiseDuration);
        }
    }
}
