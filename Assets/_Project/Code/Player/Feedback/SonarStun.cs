using Deeploration.HelmMenu;
using Deeploration.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deeploration.Player
{
    /// <summary>
    /// Stordimento da onda di pressione del sonar (ping della Vedetta, <c>SonarPing</c>): colpo nella tuta, picco di
    /// stress, visuale che ondeggia, immagine distorta, audio ovattato (passa-basso sull'AudioListener) e strumenti del
    /// casco che sfarfallano. Mai letale: niente ossigeno, niente danni. Sul PlayerCapsule.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SonarStun : MonoBehaviour
    {
        [Tooltip("Diver per l'ondeggiamento della visuale. Vuoto = sullo stesso oggetto.")]
        [SerializeField] private DiverController diver;

        [Tooltip("Stress del diver. Vuoto = sullo stesso oggetto.")]
        [SerializeField] private StressSystem stress;

        [Tooltip("Ossigeno, solo per rispettare il cheat di invulnerabilità. Vuoto = sullo stesso oggetto.")]
        [SerializeField] private OxygenSystem oxygen;

        [Tooltip("Stress aggiunto da un colpo a forza 1.")]
        [SerializeField, Min(0f)] private float stressSpike = 20f;

        [Tooltip("Secondi dello stordimento a forza 1.")]
        [SerializeField, Min(0.1f)] private float duration = 3f;

        [Tooltip("Gradi massimi di rollio della visuale (ondeggiamento lento più scossa iniziale).")]
        [SerializeField, Min(0f)] private float rollAmplitude = 6f;

        [Tooltip("Frequenza (Hz) dell'ondeggiamento.")]
        [SerializeField, Min(0.1f)] private float swayFrequency = 0.6f;

        [Tooltip("Frequenza di taglio (Hz) del passa-basso al culmine; a riposo 22000.")]
        [SerializeField, Min(100f)] private float muffledCutoff = 500f;

        [Tooltip("Distorsione della lente al culmine (URP Lens Distortion).")]
        [SerializeField, Range(-1f, 1f)] private float lensDistortion = -0.35f;

        [Tooltip("Aberrazione cromatica al culmine.")]
        [SerializeField, Range(0f, 1f)] private float chromatic = 0.8f;

        [Tooltip("Strumenti del casco da far sfarfallare (renderer di questi oggetti e dei figli): schermo e testi del CRT. Vuoto = niente sfarfallio.")]
        [SerializeField] private Transform[] instrumentRoots;

        [Tooltip("Colpo nella tuta (registrazione). Vuoto = muto.")]
        [SerializeField] private SfxCue hitCue;

        [SerializeField] private float volumePriority = 90f;

        private Volume volume;
        private VolumeProfile runtimeProfile;
        private AudioLowPassFilter lowPass;
        private Renderer[] instruments;
        private float start = float.NegativeInfinity;
        private float strength;
        private float appliedRoll;
        private bool flickerOff;

        /// <summary>True durante lo stordimento.</summary>
        public bool Stunned => Time.time - start < duration * Mathf.Max(0.3f, strength);

        /// <summary>Istante dell'ultimo colpo; -infinito se nessuno.</summary>
        public float LastHitTime => start;

        /// <summary>Colpi ricevuti dall'avvio.</summary>
        public int HitCount { get; private set; }

        private void Awake()
        {
            if (diver == null) diver = GetComponent<DiverController>();
            if (stress == null) stress = GetComponent<StressSystem>();
            if (oxygen == null) oxygen = GetComponent<OxygenSystem>();
            var found = new System.Collections.Generic.List<Renderer>();
            if (instrumentRoots != null)
                foreach (Transform root in instrumentRoots)
                    if (root != null) found.AddRange(root.GetComponentsInChildren<Renderer>(true));
            instruments = found.ToArray();

            var volumeObject = new GameObject("SonarStunVolume");
            volumeObject.transform.SetParent(transform, false);
            volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = volumePriority;
            volume.weight = 0f;
            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.Add<LensDistortion>(true).intensity.Override(lensDistortion);
            runtimeProfile.Add<ChromaticAberration>(true).intensity.Override(chromatic);
            volume.sharedProfile = runtimeProfile;
        }

        private void OnDestroy()
        {
            if (runtimeProfile != null) Destroy(runtimeProfile);
        }

        private void OnDisable() => Apply(0f, 0f);

        /// <summary>Colpo dell'onda, forza 0..1 (1 = vicino alla sorgente). Un colpo più debole non accorcia quello in corso.</summary>
        public void Hit(float force)
        {
            if (oxygen != null && oxygen.Invulnerable) return;
            force = Mathf.Clamp01(force);
            if (Stunned && force < strength * Remaining()) return;
            strength = force;
            start = Time.time;
            HitCount++;
            if (stress != null) stress.AddStress(stressSpike * force);
            if (hitCue != null) hitCue.Play(Mathf.Lerp(0.5f, 1f, force));
        }

        private float Remaining() => 1f - Mathf.Clamp01((Time.time - start) / (duration * Mathf.Max(0.3f, strength)));

        private void Update()
        {
            float t = Time.time - start;
            float length = duration * Mathf.Max(0.3f, strength);
            if (t >= length) { if (volume.weight > 0f || appliedRoll != 0f || flickerOff) Apply(0f, 0f); return; }

            // Attacco in 0.1 s, poi coda che si spegne.
            float w = strength * (t < 0.1f ? t / 0.1f : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.1f) / (length - 0.1f)));
            float jolt = t < 0.4f ? (1f - t / 0.4f) * Mathf.Sin(t * 70f) * 0.6f : 0f;
            float roll = rollAmplitude * w * (Mathf.Sin(t * swayFrequency * 2f * Mathf.PI) + jolt);
            Apply(w, roll);
        }

        private void Apply(float weight, float roll)
        {
            volume.weight = weight;

            if (diver != null)
            {
                // Toglie il rollio messo al frame prima: lascia intatto quello delle sequenze (capsula, uscita).
                diver.ViewRoll += roll - appliedRoll;
                appliedRoll = roll;
            }

            if (weight > 0.01f && lowPass == null)
            {
                AudioListener listener = FindAnyObjectByType<AudioListener>();
                if (listener != null)
                {
                    lowPass = listener.GetComponent<AudioLowPassFilter>();
                    if (lowPass == null) lowPass = listener.gameObject.AddComponent<AudioLowPassFilter>();
                }
            }
            if (lowPass != null)
            {
                lowPass.enabled = weight > 0.001f;
                lowPass.cutoffFrequency = Mathf.Lerp(22000f, muffledCutoff, Mathf.Sqrt(weight));
            }

            // Sfarfallio: strumenti spenti a tratti, più spesso quanto più forte è il colpo.
            bool off = !GameSettings.ReduceFlashing && weight > 0.05f && Mathf.PerlinNoise(Time.time * 18f, 0.3f) < weight * 0.7f;
            if (off == flickerOff || instruments == null) return;
            flickerOff = off;
            foreach (Renderer r in instruments) if (r != null) r.forceRenderingOff = off;
        }
    }
}
