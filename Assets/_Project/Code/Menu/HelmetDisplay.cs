using Deeploration.Comms;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Deeploration.HelmMenu
{
    /// <summary>
    /// Display collassabile del casco: ribalta il pannello comunicazioni, fa salire le due fasce e porta il casco verso la
    /// camera finché lo schermo 16:9 riempie la vista. La camera non si muove, quindi il gioco sotto resta com'è.
    /// Una sola corsa 0-1 a tempo reale: invertirla a metà riparte dal punto in cui si trova.
    /// </summary>
    // Dopo CinemachineBrain (100) e RotationalFollowThrough (200): corregge la posa e il near che loro hanno appena scritto.
    [DefaultExecutionOrder(300)]
    public sealed class HelmetDisplay : MonoBehaviour
    {
        [Header("Riferimenti")]
        [SerializeField] private HelmetComms comms;
        [SerializeField] private Camera view;
        [Tooltip("Pivot del casco, figlio della camera.")]
        [SerializeField] private Transform helmetPivot;
        [Tooltip("Centro dello schermo aperto, avanti = verso dentro lo schermo.")]
        [SerializeField] private Transform screen;
        [Tooltip("Fascia alta (telaio e vetro).")]
        [SerializeField] private Transform[] topPieces = new Transform[0];
        [Tooltip("Fascia centrale (telaio e vetro).")]
        [SerializeField] private Transform[] middlePieces = new Transform[0];

        [Header("Schermo")]
        [Tooltip("Larghezza e altezza dello schermo aperto, in metri.")]
        [SerializeField] private Vector2 screenSize = new(0.09528f, 0.05359f);
        [SerializeField, Min(0f)] private float topTravel = 0.019874f;
        [SerializeField, Min(0f)] private float middleTravel = 0.009937f;
        [Tooltip("Parte della vista occupata dallo schermo, sul lato che la limita.")]
        [SerializeField, Range(0.5f, 1f)] private float viewFill = 0.94f;

        [Header("Corsa")]
        [SerializeField, Min(0.1f)] private float seconds = 1.1f;
        [Tooltip("Near clip a display aperto. Sotto 0.06 si vede il guscio del casco.")]
        [SerializeField, Min(0.01f)] private float nearClip = 0.07f;

        [Header("Luce")]
        [Tooltip("Luce dello schermo sul telaio. Tenerla sopra la camera: davanti, il vetro la riflette come un punto bianco al centro.")]
        [SerializeField] private Light screenLight;
        [SerializeField, Min(0f)] private float screenLightIntensity = 0.02f;

        [Header("UI")]
        [SerializeField] private Canvas canvas;
        [Tooltip("Maschera ancorata in basso: scopre la UI insieme alle fasce che salgono.")]
        [SerializeField] private RectTransform mask;
        [SerializeField] private CanvasGroup content;
        [Tooltip("Fondo della UI: sfuma sopra lo schermo delle comunicazioni, senza stacco.")]
        [SerializeField] private CanvasRenderer background;
        [Tooltip("Vetro CRT davanti alla UI (HelmetScreenGlass): righe, riflessi, ombra del telaio.")]
        [SerializeField] private Renderer glass;
        [Tooltip("Post della UI: pixel e dither leggeri, distorsione a zero, altrimenti il cursore non coincide con le voci.")]
        [SerializeField] private Volume menuVolume;
        [Tooltip("Cose davanti alla vista da spegnere a display aperto (mirino, marker).")]
        [SerializeField] private GameObject[] hideWhileOpen = new GameObject[0];

        private Vector3 restPosition, topRest, middleRest;
        private float progress;
        private bool wantOpen, applied;
        private float power = 1f;
        private MaterialPropertyBlock glassBlock;
        private static readonly int RevealId = Shader.PropertyToID("_Reveal");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly int ClockId = Shader.PropertyToID("_Clock");

        /// <summary>Corsa finita, schermo fermo davanti agli occhi.</summary>
        public bool IsOpen => wantOpen && progress >= 1f && comms.Openness >= 1f;
        /// <summary>Casco al suo posto: il gioco può ripartire.</summary>
        public bool IsClosed => !wantOpen && progress <= 0f;

        private void Awake()
        {
            restPosition = helmetPivot.localPosition;
            topRest = topPieces[0].localPosition;
            middleRest = middlePieces[0].localPosition;
            glassBlock = new MaterialPropertyBlock();
            Slide(0f);
            canvas.enabled = glass.enabled = screenLight.enabled = false;
            menuVolume.weight = 0f;
        }

        /// <summary>Accensione dello schermo, 0-1: luce sul telaio. Vale 1 tranne all'avvio del gioco.</summary>
        public void SetPower(float value) => power = value;

        public void Open(bool instant = false)
        {
            wantOpen = true;
            comms.Suspended = true;
            if (instant) progress = 1f;
        }

        public void Close() => wantOpen = false;

        private void LateUpdate()
        {
            // Prima il pannello scende, poi le fasce salgono e la vista si avvicina.
            if (wantOpen && comms.Openness >= 1f || !wantOpen)
                progress = Mathf.MoveTowards(progress, wantOpen ? 1f : 0f, Time.unscaledDeltaTime / seconds);

            bool active = progress > 0f;
            if (!wantOpen && !active) comms.Suspended = false;
            if (!active && !applied) return;

            if (active != applied)
                foreach (GameObject go in hideWhileOpen) if (go != null) go.SetActive(!active);
            applied = active;

            float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.6f, progress));
            float zoom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 1f, progress));
            Slide(slide);
            canvas.enabled = glass.enabled = screenLight.enabled = active;
            screenLight.intensity = screenLightIntensity * zoom * power;
            content.alpha = Mathf.InverseLerp(0.35f, 0.55f, progress);
            // Lineare, e finita con le fasce: il post del gioco diventa quello della UI mentre i testi compaiono.
            float look = Mathf.InverseLerp(0f, 0.6f, progress);
            menuVolume.weight = look;
            background.SetAlpha(look);
            glassBlock.SetFloat(StrengthId, look * power);
            glassBlock.SetFloat(ClockId, Time.unscaledTime); // _Time è fermo a gioco in pausa
            glass.SetPropertyBlock(glassBlock);

            helmetPivot.localPosition = restPosition;
            if (!active) return;
            // Il brain rimette il suo valore a ogni frame: alla chiusura torna da solo quello della virtual camera.
            view.nearClipPlane = nearClip;
            Approach(zoom);
        }

        private void Slide(float open)
        {
            Transform parent = topPieces[0].parent;
            Vector3 down = parent.InverseTransformDirection(-screen.up) * (1f - open);
            foreach (Transform piece in topPieces) piece.localPosition = topRest + down * topTravel;
            foreach (Transform piece in middlePieces) piece.localPosition = middleRest + down * middleTravel;
            RectTransform full = (RectTransform)canvas.transform;
            float reveal = 1f - (1f - open) * topTravel / screenSize.y;
            mask.sizeDelta = new Vector2(mask.sizeDelta.x, full.rect.height * reveal);
            glassBlock.SetFloat(RevealId, reveal);
        }

        // La strada è quella di una camera che dal punto di gioco arriva davanti allo schermo, scritta al contrario sul casco.
        private void Approach(float t)
        {
            Quaternion fromRotation = Quaternion.Inverse(helmetPivot.localRotation);
            Vector3 fromPosition = fromRotation * -helmetPivot.localPosition;

            Quaternion toRotation = Quaternion.Inverse(helmetPivot.rotation) * screen.rotation;
            float half = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * viewFill * 2f;
            float distance = Mathf.Max(screenSize.y / half, screenSize.x / (half * view.aspect));
            Vector3 toPosition = helmetPivot.InverseTransformPoint(screen.position) - toRotation * Vector3.forward * distance;

            Quaternion rotation = Quaternion.Inverse(Quaternion.Slerp(fromRotation, toRotation, t));
            helmetPivot.localRotation = rotation;
            helmetPivot.localPosition = rotation * -Vector3.Lerp(fromPosition, toPosition, t);
        }
    }
}
