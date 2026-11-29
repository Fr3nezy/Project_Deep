using System.Collections.Generic;
using Deeploration.Creatures;
using Deeploration.Interaction;
using Deeploration.Player;
using Deeploration.Prologue;
using UnityEngine;

namespace Deeploration.Comms
{
    /// <summary>
    /// Battuta critica alla prima allerta di una <see cref="CreatureStealth"/> (Neutral verso Investigate o Attack)
    /// mentre il giocatore tiene in mano un oggetto che emette luce (stimolo WeakLight del sub). Ascolta l'evento
    /// statico <see cref="CreatureStealth.AnyAlertChanged"/> perché le creature sono in pool. Con hideLine, battuta
    /// anche la prima volta che il sub entra in un cespuglio (<see cref="DiverFlashlight.OnHiddenChanged"/>) con un
    /// viperfish in allerta.
    /// </summary>
    public sealed class FaunaCommsCue : MonoBehaviour
    {
        [SerializeField] private SubtitleLine line;
        [Tooltip("Una sola volta per partita.")]
        [SerializeField] private bool once = true;
        [Tooltip("Battuta all'ingresso in un cespuglio con un viperfish in Investigate o Attack, una volta per partita. Vuoto = niente.")]
        [SerializeField] private SubtitleLine hideLine;

        private HelmetComms comms;
        private DiverFlashlight flashlight;
        private bool hidePlayed;
        private PlayerGrab grab;
        private bool played;
        private readonly List<CreatureStimulus> probe = new List<CreatureStimulus>(2);

        private void OnEnable()
        {
            CreatureStealth.AnyAlertChanged += OnAlert;
            if (flashlight == null) flashlight = FindFirstObjectByType<DiverFlashlight>();
            if (flashlight != null) flashlight.OnHiddenChanged += OnHidden;
        }

        private void OnDisable()
        {
            CreatureStealth.AnyAlertChanged -= OnAlert;
            if (flashlight != null) flashlight.OnHiddenChanged -= OnHidden;
        }

        private void OnHidden(bool hidden)
        {
            if (!hidden || hidePlayed || hideLine == null || !AnyAlerted()) return;
            if (comms == null) comms = FindFirstObjectByType<HelmetComms>();
            if (comms == null) { Debug.LogError("[FaunaCommsCue] Nessun HelmetComms in scena.", this); return; }
            hidePlayed = true;
            comms.Say(hideLine, CommsPriority.Critical);
        }

        // Ingresso in un cespuglio: evento raro, la ricerca in scena basta.
        private static bool AnyAlerted()
        {
            foreach (CreatureStealth s in FindObjectsByType<CreatureStealth>(FindObjectsSortMode.None))
                if (s.Alert != StealthAlert.Neutral) return true;
            return false;
        }

        private void OnAlert(CreatureStealth creature, StealthAlert alert)
        {
            if (alert == StealthAlert.Neutral || (once && played) || line == null) return;
            if (!HoldsLitItem()) return;
            if (comms == null) comms = FindFirstObjectByType<HelmetComms>();
            if (comms == null) { Debug.LogError("[FaunaCommsCue] Nessun HelmetComms in scena.", this); return; }
            played = true;
            comms.Say(line, CommsPriority.Critical);
        }

        // Cella accesa in mano: Grabbable tenuto (IsHeld) che emette davvero uno stimolo WeakLight del sub.
        private bool HoldsLitItem()
        {
            if (grab == null) grab = FindFirstObjectByType<PlayerGrab>();
            Grabbable held = grab != null ? grab.Held : null;
            if (held == null || !held.IsHeld) return false;
            probe.Clear();
            held.EmitStimuli(probe);
            foreach (CreatureStimulus s in probe)
                if (s.Category == StimulusCategory.WeakLight && s.FromPlayer) return true;
            return false;
        }
    }
}
