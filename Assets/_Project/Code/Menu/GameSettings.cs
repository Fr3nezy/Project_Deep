using UnityEngine;

namespace Deeploration.HelmMenu
{
    /// <summary>
    /// Impostazioni del giocatore: si applicano subito e restano in PlayerPrefs.
    /// Risoluzione e modalità schermo non sono qui: Unity le conserva da sé con Screen.SetResolution.
    /// </summary>
    public static class GameSettings
    {
        /// <summary>Lampeggi al secondo ammessi con ReduceFlashing (la soglia di rischio è circa 3).</summary>
        private const float SafeBlinkRate = 2f;

        private static bool reduceFlashing;
        private static bool vSync = true;
        private static float masterVolume = 1f;
        private static float voiceVolume = 1f;
        private static float mouseSensitivity = 1f;

        public static bool ReduceFlashing
        {
            get => reduceFlashing;
            set { reduceFlashing = value; Save(nameof(ReduceFlashing), value ? 1f : 0f); }
        }

        public static bool VSync
        {
            get => vSync;
            set { vSync = value; Save(nameof(VSync), value ? 1f : 0f); }
        }

        /// <summary>0-1, su tutto l'audio (AudioListener).</summary>
        public static float MasterVolume
        {
            get => masterVolume;
            set { masterVolume = Mathf.Clamp01(value); Save(nameof(MasterVolume), masterVolume); }
        }

        /// <summary>0-1, solo le voci dello schermo comunicazioni.</summary>
        public static float VoiceVolume
        {
            get => voiceVolume;
            set { voiceVolume = Mathf.Clamp01(value); Save(nameof(VoiceVolume), voiceVolume); }
        }

        /// <summary>Moltiplicatore 0.2-3 sulla sensibilità di DiverProfile.</summary>
        public static float MouseSensitivity
        {
            get => mouseSensitivity;
            set { mouseSensitivity = Mathf.Clamp(value, 0.2f, 3f); Save(nameof(MouseSensitivity), mouseSensitivity); }
        }

        /// <summary>Frequenza di lampeggio da usare: quella chiesta, o al massimo 2 Hz con ReduceFlashing.</summary>
        public static float BlinkRate(float rate) => reduceFlashing ? Mathf.Min(rate, SafeBlinkRate) : rate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            reduceFlashing = Read(nameof(ReduceFlashing), 0f) > 0.5f;
            vSync = Read(nameof(VSync), 1f) > 0.5f;
            masterVolume = Mathf.Clamp01(Read(nameof(MasterVolume), 1f));
            voiceVolume = Mathf.Clamp01(Read(nameof(VoiceVolume), 1f));
            mouseSensitivity = Mathf.Clamp(Read(nameof(MouseSensitivity), 1f), 0.2f, 3f);
            Apply();
        }

        private static float Read(string key, float fallback) => PlayerPrefs.GetFloat("Settings." + key, fallback);

        private static void Save(string key, float value)
        {
            PlayerPrefs.SetFloat("Settings." + key, value);
            PlayerPrefs.Save();
            Apply();
        }

        private static void Apply()
        {
            AudioListener.volume = masterVolume;
            QualitySettings.vSyncCount = vSync ? 1 : 0;
        }
    }
}
