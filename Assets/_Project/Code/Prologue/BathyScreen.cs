using Deeploration.HelmMenu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deeploration.Prologue
{
    /// <summary>
    /// Schermo di BATHY sopra l'oblò, dal mockup approvato (vault, UI/Mockup-BATHY.html): volto e
    /// sottotitolo, profondità, radar con il contatto, cavi e comando di salto. Griglia 960 x 544 a 12 colonne.
    /// </summary>
    public sealed class BathyScreen : MonoBehaviour
    {
        // Margine attorno agli sprite, in unità del canvas: export_bathy_sprites.py (PAD) lo lascia per il bagliore.
        private const float SpritePad = 12f;

        [SerializeField] private BathyFace face;
        [SerializeField] private TMP_Text depthText;
        [SerializeField] private TMP_Text subtitle;
        [Tooltip("Cursore a blocco dopo l'ultima lettera scritta.")]
        [SerializeField] private Image caret;
        [SerializeField] private GameObject skip;
        [SerializeField] private Image skipFill;
        [SerializeField] private AudioSource voice;
        [Tooltip("Silenzio in coda ai file della voce: il testo finisce di scriversi con l'ultima parola.")]
        [SerializeField, Min(0f)] private float voiceTail = 0.1f;
        [Tooltip("Tutto il contenuto: trema ai colpi.")]
        [SerializeField] private RectTransform content;
        [Tooltip("Valore di shake della Regia da cui lo schermo trema.")]
        [SerializeField, Min(0f)] private float knockShake = 1f;

        [Header("Profondità")]
        [Tooltip("Colonna senza margine: viewBox 90 x 380, 0 m a y 14, fondo a y 352.")]
        [SerializeField] private RectTransform depthColumn;
        [SerializeField] private float seabedDepth = 2000f;
        [Tooltip("Tratteggio del percorso, Image Filled verticale dall'alto.")]
        [SerializeField] private Image depthTrail;
        [Tooltip("Capsula, con le frecce come figli: scende con la profondità.")]
        [SerializeField] private RectTransform capsule;
        [SerializeField] private Image[] speedArrows = new Image[0];
        [Tooltip("m/s da cui si accendono una, due e tre frecce; con tre lampeggiano.")]
        [SerializeField] private Vector3 speedSteps = new Vector3(0.5f, 6f, 12f);

        [Header("Radar")]
        [Tooltip("Riquadro senza margine: viewBox 200 x 200, centro a 100, 100.")]
        [SerializeField] private RectTransform radar;
        [SerializeField] private RectTransform sweep;
        [Tooltip("Gradi al secondo della scansione.")]
        [SerializeField] private float sweepSpeed = 90f;
        [SerializeField] private Image blip;
        [Tooltip("Anello attorno al contatto quando è vicino.")]
        [SerializeField] private Image blipRing;
        [Tooltip("Onde dal contatto nei primi secondi.")]
        [SerializeField] private Image ping;
        [SerializeField, Min(0f)] private float pingSeconds = 3f;

        [Header("Cavi")]
        [Tooltip("Tre principali, poi quello di sicurezza.")]
        [SerializeField] private Image[] cablesIntact = new Image[0];
        [SerializeField] private Image[] cablesCut = new Image[0];
        [SerializeField, Min(0f)] private float cutFlashSeconds = 1f;

        private SubtitleLine current;
        private int currentLang = -1;
        private TMP_Text skipText;
        private int shownSkipStyle = -1, shownSkipLang = -1;
        private float lastDepth = -1f, speed;
        private int lastCables = -1;
        private float[] cutAt = new float[0];
        private float contactSince = float.NegativeInfinity;

        /// <summary>Battuta in onda, null se BATHY tace.</summary>
        public SubtitleLine Current => current;

        private void Awake()
        {
            subtitle.text = string.Empty;
            caret.enabled = false;
            if (skip != null) skipText = skip.GetComponentInChildren<TMP_Text>(true);
            skip.SetActive(false);
            cutAt = new float[cablesIntact.Length];
            for (int i = 0; i < cutAt.Length; i++) cutAt[i] = float.NegativeInfinity;
        }

        /// <summary>Chiamata a ogni frame dalla clip: la prima volta parte la voce, poi testo e bocca seguono il tempo della Timeline.</summary>
        public void Say(SubtitleLine line, BathyMood mood, float time)
        {
            voice.volume = GameSettings.VoiceVolume;
            int lang = GameSettings.IsItalian ? 1 : 0;
            if (current != line || currentLang != lang)
            {
                current = line;
                currentLang = lang;
                subtitle.text = line.text.GetLocalizedString();
                subtitle.ForceMeshUpdate();
                voice.clip = line.Voice;
                voice.time = Mathf.Min(time, line.Voice.length - 0.01f);
                voice.Play();
                face.Say(mood, line.Voice);
            }
            face.Talk(time);
            float written = Mathf.Clamp01(time / (line.Voice.length - voiceTail));
            int count = subtitle.textInfo.characterCount;
            int shown = Mathf.CeilToInt(count * written);
            subtitle.maxVisibleCharacters = shown;
            // Overflow Page: una battuta oltre le tre righe va a pagine, si vede quella che si sta scrivendo.
            if (count > 0) subtitle.pageToDisplay = subtitle.textInfo.characterInfo[Mathf.Clamp(shown - 1, 0, count - 1)].pageNumber + 1;
            PlaceCaret(shown, count);
        }

        public void EndLine(SubtitleLine line)
        {
            if (current != line) return;
            current = null;
            subtitle.text = string.Empty;
            caret.enabled = false;
            face.Hush();
        }

        public void Silence()
        {
            voice.Stop();
            if (current != null) EndLine(current);
        }

        /// <summary>A ogni frame dalla Regia. <paramref name="contactRange"/> in unità del radar, 0 = nessun contatto.</summary>
        public void SetStatus(float depth, int cables, float shake, float contactRange, float contactBearing)
        {
            float t = Time.time;
            depthText.SetText("{0:0}<size=60%>m</size>", depth);
            content.anchoredPosition = shake >= knockShake
                ? (Mathf.FloorToInt(t / 0.06f) % 2 == 0 ? new Vector2(3f, 2f) : new Vector2(-3f, -2f))
                : Vector2.zero;

            UpdateDepth(depth);
            UpdateCables(cables, t);
            UpdateRadar(t, contactRange, contactBearing);
        }

        public void ShowSkip(bool visible, float fill)
        {
            if (visible && skipText != null)
            {
                int style = Deeploration.Player.PadInput.Style;
                int lang = GameSettings.IsItalian ? 1 : 0;
                if (style != shownSkipStyle || lang != shownSkipLang)
                {
                    shownSkipStyle = style;
                    shownSkipLang = lang;
                    bool it = lang == 1;
                    string key = style == 0
                        ? (it ? "SPAZIO" : "SPACE")
                        : Deeploration.Player.PadInput.Name(Deeploration.Player.PadInput.Skip, it);
                    skipText.text = it ? $"Tieni premuto {key} per saltare" : $"Hold {key} to skip";
                }
            }
            skip.SetActive(visible);
            subtitle.enabled = !visible;
            if (visible) caret.enabled = false;
            skipFill.rectTransform.anchorMax = new Vector2(fill, 1f);
        }

        private void PlaceCaret(int shown, int count)
        {
            caret.enabled = subtitle.enabled && shown > 0 && shown < count && Time.time % 1f < 0.5f;
            if (!caret.enabled) return;
            TMP_CharacterInfo c = subtitle.textInfo.characterInfo[shown - 1];
            caret.rectTransform.anchoredPosition = new Vector2(c.xAdvance + 3f, c.baseLine);
        }

        private void UpdateDepth(float depth)
        {
            float unit = depthColumn.rect.height / 380f;
            float y = 338f * Mathf.Clamp01(depth / seabedDepth) * unit;
            capsule.anchoredPosition = new Vector2(0f, -y);
            depthTrail.fillAmount = (SpritePad + 14f * unit + y) / depthTrail.rectTransform.rect.height;

            // In pausa dt è 0; un salto di Timeline (scrub, salto) non è una velocità.
            float dt = Time.deltaTime;
            if (dt > 0f && lastDepth >= 0f)
            {
                float v = (depth - lastDepth) / dt;
                if (Mathf.Abs(v) < 100f) speed = Mathf.Lerp(speed, v, 1f - Mathf.Exp(-dt * 4f));
            }
            lastDepth = depth;

            int arrows = speed < speedSteps.x ? 0 : speed < speedSteps.y ? 1 : speed < speedSteps.z ? 2 : 3;
            bool flash = arrows == 3 && Mathf.FloorToInt(Time.time * 4f) % 2 == 1;
            for (int i = 0; i < speedArrows.Length; i++) speedArrows[i].enabled = i < arrows && !flash;
        }

        private void UpdateCables(int cables, float t)
        {
            int n = cablesIntact.Length;
            for (int i = 0; i < n; i++)
            {
                bool cut = i < n - cables;
                // Solo un taglio visto succedere lampeggia: all'avvio lo stato si prende com'è.
                if (cut && lastCables >= 0 && i >= n - lastCables) cutAt[i] = t;
                if (!cut) cutAt[i] = float.NegativeInfinity;
                bool fresh = t - cutAt[i] < cutFlashSeconds && Mathf.FloorToInt(t * 8f) % 2 == 1;
                cablesIntact[i].enabled = !cut;
                cablesCut[i].enabled = cut && !fresh;
            }
            lastCables = cables;
        }

        private void UpdateRadar(float t, float range, float bearing)
        {
            float unit = radar.rect.width / 200f;
            float angle = t * sweepSpeed % 360f;
            sweep.localEulerAngles = new Vector3(0f, 0f, -angle);

            bool contact = range > 0f && range < 88f;
            if (range <= 0f) contactSince = float.NegativeInfinity;
            else if (float.IsNegativeInfinity(contactSince)) contactSince = t;
            blip.enabled = contact;
            blipRing.enabled = contact && range < 30f;
            float since = t - contactSince;
            ping.enabled = contact && since < pingSeconds;
            if (!contact) return;

            float g = bearing * Mathf.Deg2Rad;
            Vector2 at = new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * (range * unit);
            // Il contatto si accende al passaggio della scansione e poi sbiadisce.
            float behind = ((angle - bearing) % 360f + 360f) % 360f;
            float alpha = Mathf.Max(0.12f, 1f - behind / 320f);
            Place(blip, at, 1f, alpha);
            Place(blipRing, at, (12f + 5f * Mathf.Abs(Mathf.Sin(t * 5f))) / 14f, alpha);
            float wave = since * 30f % 30f;
            Place(ping, at, (wave + 8f) / 14f, 0.8f - wave / 40f);
        }

        private static void Place(Image image, Vector2 at, float scale, float alpha)
        {
            image.rectTransform.anchoredPosition = at;
            image.rectTransform.localScale = new Vector3(scale, scale, 1f);
            Color c = image.color;
            c.a = alpha;
            image.color = c;
        }
    }
}
