using System.Collections.Generic;
using Deeploration.HelmMenu;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;

namespace Deeploration.Player
{
    /// <summary>Tasti del pad per posizione (South = A su Xbox, Croce su PlayStation).</summary>
    public enum PadButton { South, East, West, North, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger, DpadUp, Start }

    /// <summary>
    /// Pad collegato, icone CRT e assegnazione dei tasti di gioco che non passano dall'asset StarterAssets
    /// (movimento, sguardo, salto e sprint restano lì). Un solo posto per cambiare un tasto.
    /// </summary>
    public static class PadInput
    {
        public const PadButton Interact = PadButton.West;
        public const PadButton Grab = PadButton.RightTrigger;
        public const PadButton Throw = PadButton.RightShoulder;
        public const PadButton Drop = PadButton.East;
        public const PadButton CycleLight = PadButton.North;
        public const PadButton RedLight = PadButton.LeftShoulder;
        public const PadButton Hydrophone = PadButton.DpadUp;
        public const PadButton Pause = PadButton.Start;
        public const PadButton Back = PadButton.East;
        public const PadButton Skip = PadButton.South;
        public const PadButton Select = PadButton.South;

        private static readonly Dictionary<string, Texture2D> IconCache = new();

        /// <summary>Un pad è collegato: gli avvisi mostrano i suoi tasti.</summary>
        public static bool Connected => Gamepad.current != null;

        /// <summary>Pad PlayStation (forzato da impostazione o rilevato come DualShock 4 / DualSense); altrimenti Xbox.</summary>
        public static bool PlayStation => GameSettings.PadIconsMode == 2 ||
            (GameSettings.PadIconsMode == 0 && Gamepad.current is DualShockGamepad);

        /// <summary>0 tastiera e mouse (pad scollegato), 1 Xbox, 2 PlayStation.</summary>
        public static int Style => !Connected ? 0 : PlayStation ? 2 : 1;

        /// <summary>1 Xbox, 2 PlayStation per il diagramma nella tab Controller (anche a pad scollegato).</summary>
        public static int DiagramStyle => PlayStation ? 2 : 1;

        public static ButtonControl Control(PadButton button)
        {
            Gamepad pad = Gamepad.current;
            if (pad == null) return null;
            return button switch
            {
                PadButton.South => pad.buttonSouth,
                PadButton.East => pad.buttonEast,
                PadButton.West => pad.buttonWest,
                PadButton.North => pad.buttonNorth,
                PadButton.LeftShoulder => pad.leftShoulder,
                PadButton.RightShoulder => pad.rightShoulder,
                PadButton.LeftTrigger => pad.leftTrigger,
                PadButton.RightTrigger => pad.rightTrigger,
                PadButton.DpadUp => pad.dpad.up,
                _ => pad.startButton,
            };
        }

        public static bool Pressed(PadButton button) => Control(button)?.wasPressedThisFrame == true;
        public static bool Held(PadButton button) => Control(button)?.isPressed == true;

        /// <summary>Un tasto qualunque del pad appena premuto (stick esclusi: la deriva non deve contare).</summary>
        public static bool AnyPressed
        {
            get
            {
                if (!Connected) return false;
                for (PadButton b = PadButton.South; b <= PadButton.Start; b++)
                    if (Pressed(b)) return true;
                Gamepad pad = Gamepad.current;
                return pad.selectButton.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
                       pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame;
            }
        }

        /// <summary>Nome del tasto da scrivere in un testo, secondo il pad collegato e la lingua.</summary>
        public static string Name(PadButton button, bool italian = false)
        {
            bool ps = PlayStation;
            return button switch
            {
                PadButton.South => ps ? (italian ? "CROCE" : "CROSS") : "A",
                PadButton.East => ps ? (italian ? "CERCHIO" : "CIRCLE") : "B",
                PadButton.West => ps ? (italian ? "QUADRATO" : "SQUARE") : "X",
                PadButton.North => ps ? (italian ? "TRIANGOLO" : "TRIANGLE") : "Y",
                PadButton.LeftShoulder => ps ? "L1" : "LB",
                PadButton.RightShoulder => ps ? "R1" : "RB",
                PadButton.LeftTrigger => ps ? "L2" : "LT",
                PadButton.RightTrigger => ps ? "R2" : "RT",
                PadButton.DpadUp => italian ? "CROCE SU" : "D-PAD UP",
                _ => ps ? "OPTIONS" : "MENU",
            };
        }

        /// <summary>Icona CRT 128x128 del tasto pad attivo (Resources/InputIcons), o <paramref name="keyboardIcon"/> senza pad.</summary>
        public static Texture2D Icon(PadButton button, Texture2D keyboardIcon)
        {
            int style = Style;
            if (style == 0) return keyboardIcon;
            bool ps = style == 2;
            string name = button switch
            {
                PadButton.South => ps ? "T_Input_PS_Cross" : "T_Input_Xbox_A",
                PadButton.East => ps ? "T_Input_PS_Circle" : "T_Input_Xbox_B",
                PadButton.West => ps ? "T_Input_PS_Square" : "T_Input_Xbox_X",
                PadButton.North => ps ? "T_Input_PS_Triangle" : "T_Input_Xbox_Y",
                PadButton.LeftShoulder => ps ? "T_Input_PS_L1" : "T_Input_Xbox_LB",
                PadButton.RightShoulder => ps ? "T_Input_PS_R1" : "T_Input_Xbox_RB",
                PadButton.LeftTrigger => ps ? "T_Input_PS_L2" : "T_Input_Xbox_LT",
                PadButton.RightTrigger => ps ? "T_Input_PS_R2" : "T_Input_Xbox_RT",
                PadButton.DpadUp => "T_Input_Pad_DpadUp",
                _ => null,
            };
            if (name == null) return keyboardIcon;
            if (!IconCache.TryGetValue(name, out Texture2D tex) || tex == null)
            {
                tex = Resources.Load<Texture2D>("InputIcons/" + name);
                if (tex != null) IconCache[name] = tex;
            }
            return tex != null ? tex : keyboardIcon;
        }
    }
}
