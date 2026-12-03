using Deeploration.Creatures;
using Deeploration.Interaction;
using Deeploration.Player;
using UnityEngine;

namespace Deeploration.Audio
{
    /// <summary>
    /// Suoni del diver legati a eventi di codice (non UnityEvent): passi, cambio modalità della torcia, presa di un oggetto.
    /// Riferimenti vuoti = cercati sul diver. Ogni SfxCue mancante spegne solo il suo suono.
    /// </summary>
    public sealed class PlayerSfx : MonoBehaviour
    {
        [SerializeField] private DiverController diver;
        [SerializeField] private DiverFlashlight flashlight;
        [SerializeField] private PlayerGrab grab;
        [SerializeField] private SfxCue footstep;
        [SerializeField] private SfxCue torchClick;
        [SerializeField] private SfxCue grabbed;
        [Tooltip("Volume dei passi mentre il ping della Vedetta copre il rumore del sub (1 = invariato).")]
        [SerializeField, Range(0f, 1f)] private float maskedFootstepVolume = 0.25f;
        [Tooltip("Manager delle creature, per sapere se il ping copre il sub. Vuoto = il primo in scena.")]
        [SerializeField] private CreatureManager creatures;

        private void Awake()
        {
            if (diver == null) diver = GetComponentInParent<DiverController>();
            if (flashlight == null) flashlight = FindFirstObjectByType<DiverFlashlight>();
            if (grab == null) grab = GetComponentInParent<PlayerGrab>();
            if (creatures == null) creatures = FindFirstObjectByType<CreatureManager>();
        }

        private void OnEnable()
        {
            if (diver != null) diver.OnFootstep += PlayFootstep;
            if (flashlight != null) flashlight.OnModeChanged += PlayTorch;
            if (grab != null) grab.OnGrabbed += PlayGrab;
        }

        private void OnDisable()
        {
            if (diver != null) diver.OnFootstep -= PlayFootstep;
            if (flashlight != null) flashlight.OnModeChanged -= PlayTorch;
            if (grab != null) grab.OnGrabbed -= PlayGrab;
        }

        private void PlayFootstep()
        {
            if (footstep == null) return;
            bool masked = creatures != null && diver != null && creatures.IsPlayerNoiseMasked(diver.transform.position);
            footstep.Play(masked ? maskedFootstepVolume : 1f);
        }
        private void PlayTorch(FlashlightMode mode) { if (torchClick != null) torchClick.Play(); }
        private void PlayGrab(Grabbable target) { if (grabbed != null) grabbed.Play(); }
    }
}
