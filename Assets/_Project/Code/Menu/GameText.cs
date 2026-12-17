using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deeploration.HelmMenu
{
    /// <summary>
    /// Traduzioni EN/IT per UI del casco, avvisi sul CRT e cartelli testuali nel mondo.
    /// Si aggiorna al caricamento scena e al cambio di <see cref="GameSettings.Language"/>.
    /// </summary>
    public static class GameText
    {
        private static readonly (string En, string It)[] WorldSigns =
        {
            ("LIGHTS", "LUCI"),
            ("RED LIGHT", "LUCE ROSSA"),
            ("FAUNA PROTOCOL", "PROTOCOLLO FAUNA"),
            ("POWER GENERATOR", "GENERATORE"),
            ("DISPOSAL", "DISCARICA"),
            ("RADIO TOWER", "TORRE RADIO"),
            ("MINING DISTRICT", "ZONA MINERARIA"),
            ("OIL FIELD", "CAMPO PETROLIFERO"),
            ("Z2 MINE", "Z2 MINIERA"),
            ("Z3 OUTPOST", "Z3 AVAMPOSTO"),
            ("Z4 TOWER", "Z4 TORRE"),
            ("ZONE", "ZONA"),
        };

        private static bool hooked;

        public static string Pick(string en, string it) => GameSettings.IsItalian ? it : en;

        public static string Notice(string title)
        {
            if (!GameSettings.IsItalian || string.IsNullOrEmpty(title)) return title;
            return title switch
            {
                "HOLD TO GRAB" => "TIENI PER\nPRENDERE",
                "TO INSTALL" => "PER\nMONTARE",
                "TO USE RED LIGHT" => "PER LUCE\nROSSA",
                "TO CYCLE LIGHTS" => "CAMBIA\nLUCE",
                "HIDDEN" => "NASCOSTO",
                "TO LISTEN" => "PER\nASCOLTARE",
                "RED MODULE ONLINE" => "MODULO ROSSO\nATTIVO",
                _ => title,
            };
        }

        public static string ScreenTitle(string title)
        {
            if (!GameSettings.IsItalian || string.IsNullOrEmpty(title)) return title;
            return title switch
            {
                "PAUSE" => "PAUSA",
                "SETTINGS" => "IMPOSTAZIONI",
                "CREDITS" => "CREDITI",
                "CONFIRM" => "CONFERMA",
                "QUIT" => "ESCI",
                "MAIN MENU" => "MENU PRINCIPALE",
                _ => title,
            };
        }

        public static string ControlsTable() => GameSettings.IsItalian
            ? "W A S D<pos=272>MOVIMENTO\n" +
              "SHIFT<pos=272>SCATTO\n" +
              "SPAZIO<pos=272>SALTO, HYDROPACK\n" +
              "E<pos=272>INTERAGISCI\n" +
              "MOUSE SX<pos=272>TIENI PER PRENDERE\n" +
              "MOUSE DX<pos=272>LANCIA\n" +
              "G<pos=272>LASCIA\n" +
              "F<pos=272>CAMBIA LUCE\n" +
              "R<pos=272>LUCE ROSSA\n" +
              "Q<pos=272>IDROFONO"
            : "W A S D<pos=272>MOVE\n" +
              "SHIFT<pos=272>SPRINT\n" +
              "SPACE<pos=272>JUMP, HYDROPACK\n" +
              "E<pos=272>INTERACT\n" +
              "LEFT MOUSE<pos=272>HOLD TO GRAB\n" +
              "RIGHT MOUSE<pos=272>THROW\n" +
              "G<pos=272>DROP\n" +
              "F<pos=272>CYCLE LIGHTS\n" +
              "R<pos=272>RED LIGHT\n" +
              "Q<pos=272>HYDROPHONE";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!hooked)
            {
                hooked = true;
                SceneManager.sceneLoaded += (_, _) => ApplyWorldSigns();
                GameSettings.LanguageChanged += ApplyWorldSigns;
            }
            ApplyWorldSigns();
        }

        public static void ApplyWorldSigns()
        {
            bool it = GameSettings.IsItalian;
            TMP_Text[] all = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (TMP_Text tmp in all)
            {
                if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
                if (tmp.GetComponentInParent<HelmetMenu>(true) != null) continue;
                if (tmp.GetComponentInParent< Deeploration.Player.HelmetInstruments >(true) != null) continue;
                string raw = tmp.text.Trim();
                for (int i = 0; i < WorldSigns.Length; i++)
                {
                    if (raw == WorldSigns[i].En || raw == WorldSigns[i].It)
                    {
                        string target = it ? WorldSigns[i].It : WorldSigns[i].En;
                        if (tmp.text != target) tmp.text = target;
                        break;
                    }
                }
            }
        }
    }
}
