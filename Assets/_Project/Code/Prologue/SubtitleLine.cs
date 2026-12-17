using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Deeploration.Prologue
{
    [CreateAssetMenu(menuName = "Deeploration/Subtitle Line")]
    public sealed class SubtitleLine : ScriptableObject
    {
        public LocalizedString speaker = new LocalizedString();
        public LocalizedString text = new LocalizedString();
        [Tooltip("Voce della battuta (opzionale). La usa HelmetComms; il prologo su Timeline la ignora.")]
        public AudioClip voice;
        [Tooltip("Voce italiana (opzionale). Vuota = in italiano si sente la voce inglese.")]
        public AudioClip voiceItalian;
        [Tooltip("Suono prima della battuta (opzionale, es. jingle di avvio di H.E.L.M.). HelmetComms lo suona a pannello aperto e aspetta che finisca prima di voce e scrittura.")]
        public AudioClip intro;

        /// <summary>Voce nella lingua attiva: <see cref="voiceItalian"/> se la lingua è l'italiano e c'è, altrimenti <see cref="voice"/>.</summary>
        public AudioClip Voice => voiceItalian != null && LocalizationSettings.SelectedLocale != null
            && LocalizationSettings.SelectedLocale.Identifier.Code == "it" ? voiceItalian : voice;
    }
}
