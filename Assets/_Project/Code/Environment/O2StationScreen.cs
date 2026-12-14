using Deeploration.HelmMenu;
using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Schermo circolare della stazione O₂, ambra e senza testo. Spento senza corrente; acceso e libero, l'icona O₂
    /// pulsa piano per invitare a salire sulla pedana; col diver agganciato l'arco a semicerchio segue l'ossigeno del
    /// diver e a carica piena lampeggia, poi resta pieno. Solo lettura: non tocca la stazione.
    /// </summary>
    public sealed class O2StationScreen : MonoBehaviour
    {
        [Tooltip("Stazione da leggere (il componente sul trigger della ricarica).")]
        [SerializeField] private OxygenRefillStation station;

        [Header("Schermo")]
        [Tooltip("Oggetto con le icone, acceso solo con la corrente.")]
        [SerializeField] private GameObject content;
        [Tooltip("Fondo dello schermo: emissione accesa solo con la corrente. Opzionale.")]
        [SerializeField] private Renderer background;
        [SerializeField, ColorUsage(false, true)] private Color backgroundGlow = new Color(0.12f, 0.06f, 0.01f);
        [SerializeField] private Color amber = new Color(1f, 0.6f, 0.15f, 1f);

        [Header("Icona O₂")]
        [SerializeField] private Renderer o2Icon;
        [Tooltip("Icona O₂ del gioco (T_Marker_O2).")]
        [SerializeField] private Texture2D o2Texture;
        [Tooltip("Pulsazioni al secondo dell'icona con la stazione libera.")]
        [SerializeField, Min(0.1f)] private float pulseRate = 0.6f;
        [SerializeField, Range(0f, 1f)] private float pulseMinAlpha = 0.25f;

        [Header("Arco di ricarica")]
        [Tooltip("Visibile solo col diver agganciato.")]
        [SerializeField] private Renderer arc;
        [Tooltip("Fotogrammi dell'arco, dal primo spicchio al semicerchio pieno.")]
        [SerializeField] private Texture2D[] arcFrames = new Texture2D[0];
        [Tooltip("Sopra questa frazione la bombola è piena.")]
        [SerializeField, Range(0.9f, 1f)] private float fullAt = 0.999f;
        [SerializeField, Min(0f)] private float blinkDuration = 1.5f;
        [SerializeField, Min(0.1f)] private float blinkRate = 6f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private MaterialPropertyBlock block;
        private bool wasPowered;
        private bool initialized;
        private float fullSince = -1f;

        private void Awake() => block = new MaterialPropertyBlock();

        private void Update()
        {
            bool powered = station != null && station.IsPowered;
            if (!initialized || powered != wasPowered)
            {
                initialized = true;
                wasPowered = powered;
                if (content != null) content.SetActive(powered);
                if (background != null)
                {
                    background.GetPropertyBlock(block);
                    block.SetColor(EmissionColorId, powered ? backgroundGlow : Color.black);
                    background.SetPropertyBlock(block);
                }
            }
            if (!powered) return;

            bool docked = station.IsDocked && station.DockedOxygen != null;
            float level = docked ? station.DockedOxygen.NormalizedOxygen : 0f;
            bool full = docked && level >= fullAt;
            if (!full) fullSince = -1f;
            else if (fullSince < 0f) fullSince = Time.time;
            bool blinkOff = full && Time.time - fullSince < blinkDuration
                            && Mathf.Repeat((Time.time - fullSince) * GameSettings.BlinkRate(blinkRate), 1f) > 0.5f;

            float pulse = 0.5f + 0.5f * Mathf.Cos(Time.time * pulseRate * 2f * Mathf.PI);
            SetIcon(o2Icon, o2Texture, docked ? (blinkOff ? 0.15f : 1f) : Mathf.Lerp(pulseMinAlpha, 1f, pulse));

            if (arc == null) return;
            arc.enabled = docked && arcFrames.Length > 0;
            if (!arc.enabled) return;
            int frame = Mathf.Clamp(Mathf.CeilToInt(level * arcFrames.Length) - 1, 0, arcFrames.Length - 1);
            SetIcon(arc, arcFrames[frame], blinkOff ? 0.15f : 1f);
        }

        private void SetIcon(Renderer target, Texture2D texture, float alpha)
        {
            if (target == null) return;
            target.GetPropertyBlock(block);
            if (texture != null) block.SetTexture(BaseMapId, texture);
            block.SetColor(BaseColorId, new Color(amber.r, amber.g, amber.b, amber.a * alpha));
            target.SetPropertyBlock(block);
        }
    }
}
