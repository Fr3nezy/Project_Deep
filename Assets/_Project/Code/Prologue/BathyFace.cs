using System;
using UnityEngine;
using UnityEngine.UI;

namespace Deeploration.Prologue
{
    /// <summary>Espressioni di BATHY, nell'ordine dell'array <see cref="BathyFace"/>.</summary>
    public enum BathyMood { Standby, Neutral, Proud, Surprised, Computing, Tense, Worried, Scared, Affection, Broken }

    /// <summary>Movimento degli occhi: pupille che scorrono, pupille che tremano, occhi che pulsano.</summary>
    public enum BathyEyeMotion { None, Scan, Jitter, Pulse }

    [Serializable]
    public struct BathyExpression
    {
        public Sprite eyes;
        [Tooltip("Pupille sopra gli occhi (scan, rings), vuoto se non servono.")]
        public Sprite pupils;
        public BathyEyeMotion motion;
        public Sprite brows;
        public bool sweat;
        [Tooltip("Tre puntini che si accendono in sequenza sotto la bocca.")]
        public bool computing;
        public bool blinks;
        [Tooltip("Il volto trema (spaventato).")]
        public bool shake;
        [Tooltip("Il volto sfarfalla (guasto).")]
        public bool glitch;
        [Tooltip("Bocca chiusa, mezza, aperta.")]
        public Sprite[] mouth;
    }

    /// <summary>
    /// Volto di BATHY nell'esagono Thaladyne: una espressione per battuta, bocca a tre aperture
    /// dall'inviluppo della voce, ammiccare tra le battute. Tutto in tempo scalato: si ferma in pausa.
    /// </summary>
    public sealed class BathyFace : MonoBehaviour
    {
        [SerializeField] private Image eyes;
        [SerializeField] private Image pupils;
        [SerializeField] private Image brows;
        [SerializeField] private Image sweat;
        [SerializeField] private Image mouth;
        [SerializeField] private Image[] dots = new Image[0];
        [SerializeField] private Sprite blink;
        [Tooltip("Una per BathyMood, nello stesso ordine.")]
        [SerializeField] private BathyExpression[] expressions = new BathyExpression[10];
        [SerializeField, Min(0.1f)] private float blinkPeriod = 4.3f;
        [SerializeField, Min(0f)] private float blinkTime = 0.13f;
        [Tooltip("Fotogrammi al secondo della bocca.")]
        [SerializeField, Min(1f)] private float mouthRate = 12f;
        [Tooltip("Inviluppo della voce (0-1) da cui la bocca è mezza e tutta aperta.")]
        [SerializeField] private Vector2 mouthThresholds = new Vector2(0.28f, 0.6f);
        [SerializeField] private CanvasGroup group;

        private BathyMood mood;
        private float[] envelope = new float[0];
        private int open;
        private bool talking;
        private Vector2 home, pupilsHome;

        public BathyMood Mood => mood;

        private void Awake()
        {
            home = ((RectTransform)transform).anchoredPosition;
            pupilsHome = pupils.rectTransform.anchoredPosition;
            Show(BathyMood.Standby);
        }

        /// <summary>Nuova battuta: cambia espressione e prepara l'inviluppo della voce.</summary>
        public void Say(BathyMood next, AudioClip voice)
        {
            Show(next);
            envelope = Envelope(voice, mouthRate);
        }

        /// <summary>Chiamata a ogni frame mentre la voce va: <paramref name="time"/> in secondi dall'inizio del file.</summary>
        public void Talk(float time)
        {
            talking = true;
            int i = Mathf.FloorToInt(time * mouthRate);
            float v = i >= 0 && i < envelope.Length ? envelope[i] : 0f;
            open = v < mouthThresholds.x ? 0 : v < mouthThresholds.y ? 1 : 2;
        }

        /// <summary>Fine battuta: bocca chiusa, l'espressione resta.</summary>
        public void Hush()
        {
            talking = false;
            open = 0;
        }

        private void Show(BathyMood next)
        {
            mood = next;
            BathyExpression e = expressions[(int)next];
            pupils.sprite = e.pupils;
            brows.sprite = e.brows;
            brows.enabled = e.brows != null;
            sweat.enabled = e.sweat;
            foreach (Image dot in dots) dot.enabled = e.computing;
            eyes.rectTransform.localScale = Vector3.one;
            pupils.rectTransform.anchoredPosition = pupilsHome;
            ((RectTransform)transform).anchoredPosition = home;
            group.alpha = 1f;
        }

        private void Update()
        {
            BathyExpression e = expressions[(int)mood];
            float t = Time.time;
            // Unità del viewBox 200 x 200 del mockup in unità del canvas.
            float unit = ((RectTransform)transform).rect.width / 200f;

            bool closed = e.blinks && !talking && t % blinkPeriod < blinkTime;
            eyes.sprite = closed ? blink : e.eyes;
            pupils.enabled = e.pupils != null && !closed;
            mouth.sprite = e.mouth[open];

            if (e.motion == BathyEyeMotion.Scan) pupils.rectTransform.anchoredPosition = pupilsHome + new Vector2(7f * Mathf.Sin(t * 3.2f), 0f) * unit;
            if (e.motion == BathyEyeMotion.Jitter) pupils.rectTransform.anchoredPosition = pupilsHome + new Vector2(Mathf.Sin(t * 41f), Mathf.Cos(t * 37f)) * (1.5f * unit);
            if (e.motion == BathyEyeMotion.Pulse) eyes.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * 6f));

            if (e.computing)
            {
                int lit = Mathf.FloorToInt(t * 3f) % 4;
                for (int i = 0; i < dots.Length; i++) dots[i].color = WithAlpha(dots[i].color, i < lit ? 1f : 0.2f);
            }

            var rt = (RectTransform)transform;
            if (e.shake) rt.anchoredPosition = home + (Mathf.FloorToInt(t / 0.06f) % 2 == 0 ? new Vector2(3f, 2f) : new Vector2(-3f, -2f));
            if (e.glitch)
            {
                int step = Mathf.FloorToInt(t / (0.35f / 3f)) % 3;
                rt.anchoredPosition = home + new Vector2(step == 1 ? -9f : step == 2 ? 6f : 0f, 0f);
                group.alpha = step == 1 ? 0.6f : step == 2 ? 0.9f : 1f;
            }
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>Volume RMS della voce a passi di 1/rate s, normalizzato sul picco del file.</summary>
        private static float[] Envelope(AudioClip clip, float rate)
        {
            if (clip == null || !clip.LoadAudioData()) return new float[0];
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) return new float[0];
            int window = Mathf.Max(1, Mathf.RoundToInt(clip.frequency / rate)) * clip.channels;
            var env = new float[(data.Length + window - 1) / window];
            float peak = 0f;
            for (int w = 0; w < env.Length; w++)
            {
                double sum = 0;
                int end = Mathf.Min(data.Length, (w + 1) * window);
                for (int i = w * window; i < end; i++) sum += data[i] * data[i];
                env[w] = Mathf.Sqrt((float)(sum / (end - w * window)));
                peak = Mathf.Max(peak, env[w]);
            }
            if (peak > 0f) for (int w = 0; w < env.Length; w++) env[w] /= peak;
            return env;
        }
    }
}
