using UnityEngine;

namespace Deeploration.Creatures
{
    /// <summary>
    /// Voce del predatore stealth (viperfish): a ogni picco della pulsazione dei fotofori (<see cref="CreatureGlow.OnPulse"/>)
    /// suona un grano, così il livello d'allerta si legge dallo stesso ritmo con gli occhi e con le orecchie, e dal
    /// timbro: in Neutrale un fruscio basso solo entro <c>presenceDistance</c> (si sente che è vicino), sonaglio secco in Indaga, sibilo di serpente in Attacco; all'inizio della carica un
    /// sibilo che cresce fino al morso, sul morso il colpo (morso e impact mixati in una clip); in carica e scatto i grani tacciono. Il passa-basso
    /// va da <c>nearCutoff</c> da vicino a <c>lowPassCutoff</c> a <c>maxDistance</c>, poi un riverbero subacqueo; corpo, acqua e taglio
    /// degli alti stanno già nelle clip (viperfish_sfx.py). Clip vuota =
    /// suono sintetizzato (il colpo resta muto). Sul prefab accanto a <see cref="CreatureStealth"/> e
    /// <see cref="CreatureGlow"/>; regge il pool (iscrizione in OnEnable/OnDisable).
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CreatureStealth), typeof(CreatureGlow))]
    public sealed class CreatureStealthAudio : MonoBehaviour
    {
        [Tooltip("Grano corto del sonaglio (0.15-0.3 s) suonato a ogni picco della pulsazione in Indaga. Vuoto = sintetizzato.")]
        [SerializeField] private AudioClip rattleClip;
        [Tooltip("Grano corto di sibilo (0.2-0.3 s) suonato a ogni picco della pulsazione in Attacco: fino a 9 volte al " +
                 "secondo, una clip lunga si sovrapporrebbe. Vuoto = il grano di Indaga.")]
        [SerializeField] private AudioClip attackClip;
        [Tooltip("All'inizio della carica: il sibilo che cresce per carica e scatto (circa 1.3 s), interrotto dal colpo sul morso. Vuoto = sintetizzato.")]
        [SerializeField] private AudioClip windupClip;
        [Tooltip("Sul morso: morso e impact mixati in una clip, subito dopo il sibilo della carica. Vuoto = muto.")]
        [SerializeField] private AudioClip strikeClip;
        [Tooltip("In Neutrale, a ogni picco della pulsazione lenta (circa ogni 4 s), solo entro presenceDistance: fruscio basso " +
                 "che dice che è vicino senza confondersi col sonaglio di Indaga. Vuoto = muto in Neutrale.")]
        [SerializeField] private AudioClip presenceClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
        [Tooltip("Volume del sonaglio in Indaga rispetto all'Attacco.")]
        [SerializeField, Range(0f, 1f)] private float investigateVolume = 0.6f;
        [Tooltip("Volume del fruscio di presenza in Neutrale rispetto all'Attacco.")]
        [SerializeField, Range(0f, 1f)] private float presenceVolume = 0.5f;
        [Tooltip("Distanza (m) entro cui il fruscio di presenza suona in Neutrale.")]
        [SerializeField, Min(1f)] private float presenceDistance = 12f;
        [Tooltip("Tono di ogni grano, scelto a caso fra minimo e massimo: solo variazione fra grani, il tono è già abbassato nelle clip (viperfish_sfx.py).")]
        [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);
        [Tooltip("Frequenza di taglio (Hz) del passa-basso da vicino. Gli alti sono già tagliati nelle clip: qui solo la distanza.")]
        [SerializeField, Range(200f, 22000f)] private float nearCutoff = 8000f;
        [Tooltip("Frequenza di taglio (Hz) del passa-basso a maxDistance.")]
        [SerializeField, Range(200f, 22000f)] private float lowPassCutoff = 1400f;
        [Tooltip("Livello del riverbero subacqueo (mB, -10000 = spento; il preset Underwater di Unity usa 1700, molto bagnato). Il resto viene dal preset.")]
        [SerializeField, Range(-10000f, 2000f)] private float reverbLevel = 0f;
        [Tooltip("Distanza (m) oltre cui non si sente.")]
        [SerializeField, Min(1f)] private float maxDistance = 30f;

        // shortcut: grano e sibilo sintetizzati di riserva quando le clip vere (rattleClip, windupClip) mancano.
        private static AudioClip synthRattle, synthWindup;

        private CreatureStealth stealth;
        private CreatureGlow glow;
        private AudioSource source;
        private AudioLowPassFilter lowPass;
        private AudioReverbFilter reverb;

        private void Awake()
        {
            stealth = GetComponent<CreatureStealth>();
            glow = GetComponent<CreatureGlow>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            // Dopo il passa-basso: i filtri lavorano nell'ordine dei componenti, il riverbero riceve il suono già attutito.
            reverb = gameObject.AddComponent<AudioReverbFilter>();
            ApplyFilters();
            if (synthRattle == null)
            {
                synthRattle = SynthRattle("Viperfish_Rattle", 0.22f, 0f);
                synthWindup = SynthRattle("Viperfish_Windup", 0.8f, 1f);
            }
        }

        private void OnEnable()
        {
            glow.OnPulse += HandlePulse;
            stealth.OnWindup += HandleWindup;
            stealth.OnBite += HandleBite;
        }

        private void OnDisable()
        {
            glow.OnPulse -= HandlePulse;
            stealth.OnWindup -= HandleWindup;
            stealth.OnBite -= HandleBite;
            source.Stop();
        }

        private void OnValidate()
        {
            if (lowPass != null) ApplyFilters();
        }

        // Curva del filtro sulla distanza normalizzata (0 = sorgente, 1 = maxDistance), cutoff normalizzato su 22 kHz.
        private void ApplyFilters()
        {
            lowPass.customCutoffCurve = AnimationCurve.Linear(0f, nearCutoff / 22000f, 1f, lowPassCutoff / 22000f);
            reverb.reverbPreset = AudioReverbPreset.Underwater;
            // Con un preset attivo i campi singoli sono ignorati: User tiene i valori del preset e accetta il livello.
            reverb.reverbPreset = AudioReverbPreset.User;
            reverb.reverbLevel = reverbLevel;
        }

        private void HandlePulse()
        {
            StealthAlert alert = stealth.Alert;
            // In carica e scatto parlano solo il sibilo della carica e il colpo: i grani li coprirebbero.
            if (stealth.IsCharging) return;
            if (alert == StealthAlert.Neutral)
            {
                if (presenceClip == null || !stealth.IsPlayerWithin(presenceDistance)) return;
                source.pitch = Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
                source.PlayOneShot(presenceClip, volume * presenceVolume);
                return;
            }
            source.pitch = Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
            AudioClip rattle = rattleClip != null ? rattleClip : synthRattle;
            if (alert == StealthAlert.Attack) source.PlayOneShot(attackClip != null ? attackClip : rattle, volume);
            else source.PlayOneShot(rattle, volume * investigateVolume);
        }

        private void HandleWindup()
        {
            source.Stop();
            source.pitch = 1f;
            source.PlayOneShot(windupClip != null ? windupClip : synthWindup, volume);
        }

        private void HandleBite()
        {
            if (strikeClip == null) return;
            source.Stop();
            source.pitch = 1f;
            source.PlayOneShot(strikeClip, volume);
        }

        /// <summary>
        /// Raffica di scatti di rumore (circa 55 al secondo, come le scaglie del sonaglio) con inviluppo rapido.
        /// <paramref name="hiss"/> 0 = grano secco; 1 = la raffica si infittisce e sfuma in un sibilo continuo che cresce.
        /// </summary>
        private static AudioClip SynthRattle(string clipName, float length, float hiss)
        {
            const int rate = 44100;
            const float clickRate = 55f;
            int samples = Mathf.CeilToInt(rate * length);
            var data = new float[samples];
            var random = new System.Random(clipName.GetHashCode());
            float low = 0f, band = 0f, peak = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float u = t / length;
                float noise = (float)random.NextDouble() * 2f - 1f;
                // Passa-banda grezzo: rumore meno la sua parte bassa, poi ammorbidito (via il ronzio e lo sfrigolio).
                low += (noise - low) * 0.05f;
                band += (noise - low - band) * 0.35f;
                // Treno di scatti: ognuno decade in pochi millisecondi; col sibilo il treno accelera e si riempie.
                float clickPhase = t * clickRate * (1f + hiss * u);
                float click = Mathf.Exp(-(clickPhase - Mathf.Floor(clickPhase)) * 6f);
                float gate = Mathf.Lerp(click, 1f, hiss * u * u);
                float envelope = hiss > 0f
                    ? Mathf.Clamp01(t / 0.05f) * Mathf.Lerp(0.6f, 1f, u) * Mathf.Clamp01((length - t) / 0.06f)
                    : Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t / (length * 0.45f)) * Mathf.Clamp01((length - t) / 0.02f);
                float value = band * gate * envelope;
                data[i] = value;
                peak = Mathf.Max(peak, Mathf.Abs(value));
            }
            if (peak > 0f)
                for (int i = 0; i < samples; i++) data[i] *= 0.9f / peak;
            AudioClip clip = AudioClip.Create(clipName, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
