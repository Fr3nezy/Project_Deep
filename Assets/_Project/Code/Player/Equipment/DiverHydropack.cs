using System;
using StarterAssets;
using UnityEngine;

namespace Deeploration.Player
{
    /// <summary>
    /// Hydropack: tenendo premuto il salto spinge il diver verso l'alto finché c'è carburante. Il carburante si
    /// ricarica solo appoggiati al fondale, quindi ogni volo obbliga a scegliere dove atterrare. La spinta fa rumore
    /// (<see cref="NoiseRadius"/>, letto da DiverStimulusSource). Spento finché non lo sblocca <see cref="Unlock"/>
    /// (la cassa della Z3 Lizardfish o il menu cheat). Va sul PlayerCapsule accanto a <see cref="DiverController"/>.
    /// </summary>
    [RequireComponent(typeof(DiverController))]
    public sealed class DiverHydropack : MonoBehaviour
    {
        [Tooltip("Già sbloccato all'avvio (prove). In gioco lo sblocca la raccolta.")]
        [SerializeField] private bool unlocked;
        [Tooltip("Spinta verso l'alto in m/s², sommata alla gravità del profilo (-4.5): 8 = salita a 3.5 m/s².")]
        [SerializeField, Min(0f)] private float thrust = 8f;
        [Tooltip("Velocità massima di salita sotto spinta, m/s.")]
        [SerializeField, Min(0.1f)] private float maxRiseSpeed = 3f;
        [Tooltip("Secondi di spinta con il serbatoio pieno.")]
        [SerializeField, Min(0.1f)] private float fuelSeconds = 1.8f;
        [Tooltip("Secondi per riempire il serbatoio vuoto, appoggiati al fondale.")]
        [SerializeField, Min(0.1f)] private float rechargeSeconds = 1.5f;
        [Tooltip("Portata del rumore mentre spinge, metri (per una creatura con sensibilità 1).")]
        [SerializeField, Min(0f)] private float thrustNoise = 14f;
        [Tooltip("Suono in loop della spinta (vuoto = muto). Solo registrazioni, come gli altri suoni del gioco.")]
        [SerializeField] private AudioSource thrustAudio;

        private DiverController diver;
        private CharacterController controller;
        private StarterAssetsInputs input;
        private float fuel = 1f;

        /// <summary>Emesso una volta, quando l'Hydropack viene sbloccato.</summary>
        public event Action Unlocked;

        public bool IsUnlocked => unlocked;
        /// <summary>Vero nei frame in cui spinge.</summary>
        public bool IsThrusting { get; private set; }
        /// <summary>Carburante, da 0 a 1.</summary>
        public float Fuel => fuel;
        /// <summary>Portata del rumore della spinta in questo frame, 0 se non spinge.</summary>
        public float NoiseRadius => IsThrusting ? thrustNoise : 0f;
        /// <summary>Vero se il diver è appoggiato al fondale.</summary>
        public bool IsGrounded => diver != null && diver.IsGrounded;

        private void Awake()
        {
            diver = GetComponent<DiverController>();
            controller = GetComponent<CharacterController>();
            input = GetComponent<StarterAssetsInputs>();
        }

        /// <summary>Sblocca l'Hydropack con il serbatoio pieno. Le chiamate successive non fanno nulla.</summary>
        public void Unlock()
        {
            if (unlocked) return;
            unlocked = true;
            fuel = 1f;
            Unlocked?.Invoke();
        }

        private void Update()
        {
            // Niente spinta da seduti, su una scala o con il diver mosso da una sequenza.
            bool canThrust = unlocked && input != null && diver.enabled && controller.enabled &&
                             !diver.LockMovement && diver.ClimbSpeed <= 0f;
            IsThrusting = canThrust && input.jump && fuel > 0f;

            float dt = Time.deltaTime;
            if (IsThrusting) fuel = Mathf.Max(0f, fuel - dt / fuelSeconds);
            // solo a salto rilasciato: tenendolo premuto a serbatoio vuoto ricarica e spinta si alternerebbero (volo a mezzo metro)
            else if (diver.IsGrounded && (input == null || !input.jump)) fuel = Mathf.Min(1f, fuel + dt / rechargeSeconds);

            diver.Thrust = IsThrusting ? thrust : 0f;
            diver.ThrustMaxSpeed = maxRiseSpeed;

            if (thrustAudio != null && thrustAudio.isPlaying != IsThrusting)
            {
                if (IsThrusting) thrustAudio.Play();
                else thrustAudio.Stop();
            }
        }

        private void OnDisable()
        {
            IsThrusting = false;
            if (diver != null) diver.Thrust = 0f;
            if (thrustAudio != null) thrustAudio.Stop();
        }
    }
}
