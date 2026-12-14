using Deeploration.HelmMenu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deeploration.Prologue
{
    /// <summary>
    /// Schermo di BATHY sopra l'oblò: voce, sottotitolo, profondità, cavi e comando di salto.
    /// Graybox: volto, radar e conto alla rovescia arrivano con lo schermo definitivo.
    /// </summary>
    public sealed class BathyScreen : MonoBehaviour
    {
        [SerializeField] private TMP_Text depthText;
        [Tooltip("Tre cavi principali, poi quello di sicurezza.")]
        [SerializeField] private Image[] cableBars = new Image[0];
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private GameObject skip;
        [SerializeField] private Image skipFill;
        [SerializeField] private AudioSource voice;
        [Tooltip("Silenzio in coda ai file della voce: il testo finisce di scriversi con l'ultima parola.")]
        [SerializeField, Min(0f)] private float voiceTail = 0.1f;

        private SubtitleLine current;

        /// <summary>Battuta in onda, null se BATHY tace.</summary>
        public SubtitleLine Current => current;

        private void Awake()
        {
            subtitle.text = string.Empty;
            skip.SetActive(false);
        }

        /// <summary>Chiamata a ogni frame dalla clip: la prima volta parte la voce, poi il testo segue il tempo della Timeline.</summary>
        public void Say(SubtitleLine line, float time)
        {
            voice.volume = GameSettings.VoiceVolume;
            if (current != line)
            {
                current = line;
                subtitle.text = line.text.GetLocalizedString();
                subtitle.ForceMeshUpdate();
                voice.clip = line.voice;
                voice.time = Mathf.Min(time, line.voice.length - 0.01f);
                voice.Play();
            }
            float written = Mathf.Clamp01(time / (line.voice.length - voiceTail));
            subtitle.maxVisibleCharacters = Mathf.CeilToInt(subtitle.textInfo.characterCount * written);
        }

        public void EndLine(SubtitleLine line)
        {
            if (current != line) return;
            current = null;
            subtitle.text = string.Empty;
        }

        public void Silence()
        {
            voice.Stop();
            if (current != null) EndLine(current);
        }

        public void SetStatus(float depth, int cables)
        {
            depthText.SetText("{0:0} m", depth);
            for (int i = 0; i < cableBars.Length; i++) cableBars[i].enabled = i >= cableBars.Length - cables;
        }

        public void ShowSkip(bool visible, float fill)
        {
            skip.SetActive(visible);
            subtitle.enabled = !visible;
            skipFill.rectTransform.anchorMax = new Vector2(fill, 1f);
        }
    }
}
