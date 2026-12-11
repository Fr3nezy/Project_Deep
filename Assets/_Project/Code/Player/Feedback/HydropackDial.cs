using UnityEngine;

namespace Deeploration.Player
{
    /// <summary>
    /// Dial a semicerchio attorno al mirino con il carburante dell'Hydropack: compare quando il diver si stacca dal
    /// fondale (o finché il serbatoio non è di nuovo pieno) e sparisce a serbatoio pieno e piedi a terra.
    /// Due quad 3D come quelli di <see cref="InteractionCrosshair"/>: la traccia (tutti gli spicchi, tenue) e il
    /// riempimento, che mostra il fotogramma con tanti spicchi quanto il carburante rimasto. Fotogrammi: gli archi
    /// T_O2Dial_Arc_00..11 del dial della stazione O₂.
    /// </summary>
    public sealed class HydropackDial : MonoBehaviour
    {
        [Tooltip("Vuoto = il primo DiverHydropack della scena.")]
        [SerializeField] private DiverHydropack hydropack;
        [SerializeField] private Renderer track;
        [SerializeField] private Renderer fill;
        [Tooltip("Il fotogramma i ha i+1 spicchi accesi.")]
        [SerializeField] private Texture2D[] frames;
        [SerializeField] private Color color = new Color(1f, 0.6f, 0.15f, 1f);
        [Tooltip("Colore degli ultimi spicchi, sotto lowFuel.")]
        [SerializeField] private Color lowColor = new Color(1f, 0.25f, 0.1f, 1f);
        [SerializeField, Range(0f, 1f)] private float lowFuel = 0.25f;
        [SerializeField, Range(0f, 1f)] private float trackAlpha = 0.1f;
        [Tooltip("Velocità di comparsa e scomparsa, frazione al secondo.")]
        [SerializeField, Min(0f)] private float response = 6f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        private MaterialPropertyBlock block;
        private float shown;

        private void Awake()
        {
            if (hydropack == null) hydropack = FindAnyObjectByType<DiverHydropack>();
            block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            bool visible = hydropack != null && hydropack.IsUnlocked && (!hydropack.IsGrounded || hydropack.Fuel < 0.999f);
            shown = Mathf.MoveTowards(shown, visible ? 1f : 0f, response * Time.deltaTime);

            float fuel = hydropack != null ? hydropack.Fuel : 0f;
            int count = frames != null ? frames.Length : 0;
            int lit = Mathf.CeilToInt(fuel * count); // spicchi accesi, 0 = serbatoio vuoto
            Color tint = fuel < lowFuel ? lowColor : color;

            Draw(track, count > 0 ? frames[count - 1] : null, color, trackAlpha * shown);
            Draw(fill, lit > 0 ? frames[lit - 1] : null, tint, shown);
        }

        private void Draw(Renderer target, Texture2D frame, Color tint, float alpha)
        {
            if (target == null) return;
            target.enabled = frame != null && alpha > 0.001f;
            if (!target.enabled) return;
            target.GetPropertyBlock(block);
            block.SetTexture(BaseMapId, frame);
            block.SetColor(BaseColorId, new Color(tint.r, tint.g, tint.b, tint.a * alpha));
            target.SetPropertyBlock(block);
        }
    }
}
