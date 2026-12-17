using System.Collections.Generic;
using Deeploration.HelmMenu;
using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Icona animata di uno schermo CRT: cambia la _BaseMap del renderer a fotogrammi, in loop, con un
    /// MaterialPropertyBlock (il materiale condiviso non viene toccato). In italiano sostituisce i fotogrammi
    /// con scritte presenti in <c>Resources/LocalizedSigns_IT/</c>. Tempo non scalato, come gli altri schermi.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class ScreenFlipbook : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly Dictionary<string, Texture2D> ItCache = new();
        private static readonly HashSet<string> ItMissing = new();

        [Tooltip("Fotogrammi in ordine, bianco su trasparente. Il colore lo dà il materiale.")]
        [SerializeField] private Texture2D[] frames = new Texture2D[0];
        [SerializeField, Min(0.1f)] private float framesPerSecond = 2f;
        [Tooltip("L'ultimo fotogramma resta questi secondi in più prima di ricominciare.")]
        [SerializeField, Min(0f)] private float holdLastSeconds = 1f;

        private Renderer target;
        private MaterialPropertyBlock block;
        private int shown = -1;
        private int shownLang = -1;

        private void Awake()
        {
            target = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            if (frames.Length == 0) Debug.LogError("[ScreenFlipbook] Nessun fotogramma.", this);
        }

        private void Update()
        {
            if (frames.Length == 0) return;
            float frameTime = 1f / framesPerSecond;
            float t = Time.unscaledTime % (frames.Length * frameTime + holdLastSeconds);
            int frame = Mathf.Min(frames.Length - 1, (int)(t / frameTime));
            int lang = GameSettings.IsItalian ? 1 : 0;
            if ((frame == shown && lang == shownLang) || frames[frame] == null) return;
            shown = frame;
            shownLang = lang;
            target.GetPropertyBlock(block);
            block.SetTexture(BaseMapId, ResolveFrame(frames[frame], lang == 1));
            target.SetPropertyBlock(block);
        }

        private static Texture2D ResolveFrame(Texture2D source, bool italian)
        {
            if (!italian || source == null) return source;
            string name = source.name;
            if (ItMissing.Contains(name)) return source;
            if (!ItCache.TryGetValue(name, out Texture2D itTex) || itTex == null)
            {
                itTex = Resources.Load<Texture2D>("LocalizedSigns_IT/" + name);
                if (itTex == null) { ItMissing.Add(name); return source; }
                ItCache[name] = itTex;
            }
            return itTex;
        }
    }
}
