using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deeploration.Environment
{
    /// <summary>
    /// Fila di lampade alimentate insieme (luci da lavoro di un percorso). Ogni figlio diretto è una lampada, in ordine
    /// di gerarchia. Spenta: Light, flare e AudioSource disattivati, emissione dei renderer a nero. PowerOn le accende una dopo
    /// l'altra a stepDelay secondi, così la cascata indica la direzione del percorso.
    /// </summary>
    public sealed class LampChain : MonoBehaviour
    {
        [SerializeField] private bool startsOn;
        [Tooltip("Secondi fra l'accensione di una lampada e la successiva. 0 = tutte insieme.")]
        [SerializeField, Min(0f)] private float stepDelay = 0.25f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;

        /// <summary>Vero dopo PowerOn (o da subito con startsOn), anche mentre la cascata è in corso.</summary>
        public bool IsOn { get; private set; }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            IsOn = startsOn;
            for (int i = 0; i < transform.childCount; i++) SetLamp(transform.GetChild(i), startsOn);
        }

        /// <summary>Accende le lampade in cascata. Nulla se già accese.</summary>
        public void PowerOn()
        {
            if (IsOn) return;
            IsOn = true;
            StartCoroutine(Cascade());
        }

        /// <summary>Spegne subito tutte le lampade.</summary>
        public void PowerOff()
        {
            StopAllCoroutines();
            IsOn = false;
            for (int i = 0; i < transform.childCount; i++) SetLamp(transform.GetChild(i), false);
        }

        private IEnumerator Cascade()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                SetLamp(transform.GetChild(i), true);
                if (stepDelay > 0f) yield return new WaitForSeconds(stepDelay);
            }
        }

        private void SetLamp(Transform lamp, bool on)
        {
            foreach (var l in lamp.GetComponentsInChildren<Light>(true)) l.enabled = on;
            foreach (var f in lamp.GetComponentsInChildren<LensFlareComponentSRP>(true)) f.enabled = on;
            // Ronzio della lampada o del tratto di cavo: con Play On Awake parte quando la sorgente si abilita.
            foreach (var a in lamp.GetComponentsInChildren<AudioSource>(true)) a.enabled = on;
            foreach (var r in lamp.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Accesa = nessun override, torna l'emissione del materiale.
                if (on) { r.SetPropertyBlock(null); continue; }
                block.Clear();
                block.SetColor(EmissionId, Color.black);
                r.SetPropertyBlock(block);
            }
        }
    }
}
