using System.Collections.Generic;
using UnityEngine;

namespace Deeploration.Player
{
    /// <summary>
    /// Unico punto che blocca e libera il cursore. Chi ha bisogno del mouse (menu, cheat) lo chiede con Request e lo
    /// rende con Release: finché c'è almeno una richiesta il cursore è libero e i comandi di gioco non rispondono.
    /// </summary>
    public static class GameCursor
    {
        private static readonly List<Object> Owners = new();

        /// <summary>Cambia fra libero e bloccato. Lo ascolta StarterAssetsInputs per azzerare movimento e visuale.</summary>
        public static event System.Action Changed;

        /// <summary>Cursore libero: un menu è aperto, i tasti di gioco vanno ignorati.</summary>
        public static bool IsFree { get; private set; }

        // Senza domain reload lo stato statico sopravvive fra un Play e l'altro.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Owners.Clear();
            Changed = null;
            IsFree = false;
        }

        public static void Request(Object owner)
        {
            if (!Owners.Contains(owner)) Owners.Add(owner);
            Refresh();
        }

        public static void Release(Object owner)
        {
            Owners.Remove(owner);
            Refresh();
        }

        /// <summary>Riscrive lo stato sul sistema: serve al ritorno del focus, quando Windows lo ha cambiato.</summary>
        public static void Apply()
        {
            Cursor.lockState = IsFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = IsFree;
        }

        private static void Refresh()
        {
            Owners.RemoveAll(o => o == null); // proprietari distrutti da un cambio scena
            bool free = Owners.Count > 0;
            bool changed = free != IsFree;
            IsFree = free;
            Apply();
            if (changed) Changed?.Invoke();
        }
    }
}
