using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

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
        private const string LanguageKey = "Settings.Language";

        private static bool reduceFlashing;
        private static bool vSync = true;
        private static float masterVolume = 1f;
        private static float voiceVolume = 1f;
        private static float mouseSensitivity = 1f;
        private static float padSensitivity = 1f;
        private static bool invertMouseY;
        private static bool invertPadY;
        private static int padIconsMode;
        private static string language = "en";
        private static bool applyingLocale;
        private static bool hookedLocale;

        public static event Action LanguageChanged;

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

        /// <summary>Moltiplicatore 0.2-3 sulla sensibilità del mouse di DiverProfile.</summary>
        public static float MouseSensitivity
        {
            get => mouseSensitivity;
            set { mouseSensitivity = Mathf.Clamp(value, 0.2f, 3f); Save(nameof(MouseSensitivity), mouseSensitivity); }
        }

        /// <summary>Moltiplicatore 0.2-3 sulla sensibilità base (0.5x) dello stick destro del controller.</summary>
        public static float PadSensitivity
        {
            get => padSensitivity;
            set { padSensitivity = Mathf.Clamp(value, 0.2f, 3f); Save(nameof(PadSensitivity), padSensitivity); }
        }

        public static bool InvertMouseY
        {
            get => invertMouseY;
            set { invertMouseY = value; Save(nameof(InvertMouseY), value ? 1f : 0f); }
        }

        public static bool InvertPadY
        {
            get => invertPadY;
            set { invertPadY = value; Save(nameof(InvertPadY), value ? 1f : 0f); }
        }

        /// <summary>0 = automatico dal controller collegato, 1 = icone Xbox, 2 = icone PlayStation.</summary>
        public static int PadIconsMode
        {
            get => padIconsMode;
            set { padIconsMode = ((value % 3) + 3) % 3; Save(nameof(PadIconsMode), padIconsMode); }
        }

        /// <summary>Codice lingua attiva: "en" oppure "it".</summary>
        public static string Language
        {
            get => language;
            set
            {
                string next = value == "it" ? "it" : "en";
                if (language == next && LocalizationSettings.SelectedLocale?.Identifier.Code == next) return;
                language = next;
                PlayerPrefs.SetString(LanguageKey, language);
                PlayerPrefs.Save();
                ApplyLocale();
                LanguageChanged?.Invoke();
            }
        }

        public static bool IsItalian => language == "it";

        public static void ToggleLanguage() => Language = IsItalian ? "en" : "it";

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
            padSensitivity = Mathf.Clamp(Read(nameof(PadSensitivity), 1f), 0.2f, 3f);
            invertMouseY = Read(nameof(InvertMouseY), 0f) > 0.5f;
            invertPadY = Read(nameof(InvertPadY), 0f) > 0.5f;
            padIconsMode = Mathf.Clamp(Mathf.RoundToInt(Read(nameof(PadIconsMode), 0f)), 0, 2);

            string fallback = Application.systemLanguage == SystemLanguage.Italian ? "it" : "en";
            language = PlayerPrefs.GetString(LanguageKey, fallback) == "it" ? "it" : "en";

            if (!hookedLocale)
            {
                hookedLocale = true;
                LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
            }
            Apply();
            var init = LocalizationSettings.InitializationOperation;
            if (init.IsDone) ApplyLocale();
            else init.Completed += _ => ApplyLocale();
        }

        private static void ApplyLocale()
        {
            if (applyingLocale || LocalizationSettings.AvailableLocales == null) return;
            Locale target = LocalizationSettings.AvailableLocales.GetLocale(language);
            if (target == null || LocalizationSettings.SelectedLocale == target) return;
            applyingLocale = true;
            LocalizationSettings.SelectedLocale = target;
            applyingLocale = false;
        }

        private static void OnSelectedLocaleChanged(Locale locale)
        {
            if (applyingLocale || locale == null) return;
            string code = locale.Identifier.Code == "it" ? "it" : "en";
            if (language == code) return;
            language = code;
            PlayerPrefs.SetString(LanguageKey, language);
            PlayerPrefs.Save();
            LanguageChanged?.Invoke();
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
