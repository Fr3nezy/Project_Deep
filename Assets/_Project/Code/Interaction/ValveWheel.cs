using Deeploration.Creatures;
using UnityEngine;
using UnityEngine.Events;

namespace Deeploration.Interaction
{
    /// <summary>
    /// Volantino a quarti di giro (porta stagna della Vedetta): un Rigidbody con HingeJoint senza limiti e Grabbable
    /// che il diver gira con la presa (PlayerGrab). Il cricchetto lo lascia girare solo in avanti; a ogni quarto
    /// (<see cref="quarterDegrees"/>) la presa si stacca, il volantino stride e fa un rumore del sub, salvo che il ping
    /// lo copra (<see cref="CreatureManager.IsPlayerNoiseMasked"/>). Dopo <see cref="quarters"/> quarti si blocca e lancia
    /// <see cref="onOpened"/>.
    /// </summary>
    [RequireComponent(typeof(HingeJoint))]
    public sealed class ValveWheel : MonoBehaviour
    {
        [Tooltip("Quarti da girare per aprire.")]
        [SerializeField, Min(1)] private int quarters = 4;

        [Tooltip("Gradi di un quarto.")]
        [SerializeField, Min(10f)] private float quarterDegrees = 90f;

        [Tooltip("Manager delle creature. Vuoto = il primo in scena.")]
        [SerializeField] private CreatureManager creatures;

        [Tooltip("Portata (m, a sensibilità 1) dello stridio di ogni quarto.")]
        [SerializeField, Min(0f)] private float noiseRadius = 14f;

        [Tooltip("Secondi per cui lo stridio resta udibile.")]
        [SerializeField, Min(0.1f)] private float noiseDuration = 1.5f;

        [Tooltip("Stridio del quarto (registrazione), 3D sul volantino. Vuoto = muto.")]
        [SerializeField] private AudioSource squeal;

        [Tooltip("Presa del diver da staccare a ogni quarto. Vuota = la prima in scena.")]
        [SerializeField] private PlayerGrab grab;

        public UnityEvent onQuarter = new UnityEvent();
        public UnityEvent onOpened = new UnityEvent();

        private HingeJoint hinge;
        private Rigidbody body;
        private Grabbable grabbable;
        private float progress;

        /// <summary>Quarti già fatti.</summary>
        public int Turns { get; private set; }

        /// <summary>True dopo l'ultimo quarto.</summary>
        public bool Opened { get; private set; }

        /// <summary>True se l'ultimo stridio è stato coperto dal ping.</summary>
        public bool LastQuarterMasked { get; private set; }

        private void Awake()
        {
            hinge = GetComponent<HingeJoint>();
            body = GetComponent<Rigidbody>();
            grabbable = GetComponent<Grabbable>();
            if (creatures == null) creatures = FindAnyObjectByType<CreatureManager>();
            if (grab == null) grab = FindAnyObjectByType<PlayerGrab>();
        }

        private void FixedUpdate()
        {
            if (Opened) return;
            // Giro integrato dalla velocità sull'asse: hinge.angle all'avvio e con la porta che ruota non è affidabile.
            Vector3 axis = transform.TransformDirection(hinge.axis).normalized;
            float spin = Vector3.Dot(body.angularVelocity, axis);
            progress += spin * Mathf.Rad2Deg * Time.fixedDeltaTime;

            // Cricchetto: sotto l'ultimo quarto fatto il volantino non torna indietro.
            float floor = Turns * quarterDegrees;
            if (progress <= floor && spin < 0f) body.angularVelocity -= axis * spin;
            if (progress < floor) progress = floor;

            if (progress < floor + quarterDegrees) return;
            Turns++;
            body.angularVelocity = Vector3.zero;
            if (grab != null && grabbable != null && grab.Held == grabbable) grab.Release();
            Squeal();
            onQuarter?.Invoke();
            if (Turns < quarters) return;
            Opened = true;
            body.isKinematic = true;
            // Aperta, la porta gira verso l'interno e il volantino finirebbe nel passaggio: diventa solo decoro.
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            onOpened?.Invoke();
        }

        /// <summary>Stridio del quarto: rumore del sub salvo copertura del ping (anche da prove).</summary>
        public void Squeal()
        {
            if (squeal != null) squeal.Play();
            LastQuarterMasked = creatures != null && creatures.IsPlayerNoiseMasked(transform.position);
            // Si chiede alla copertura prima di emettere: un impulso lanciato sotto il ping resterebbe udibile dopo.
            if (creatures == null || LastQuarterMasked || noiseRadius <= 0f) return;
            creatures.AddPulse(CreatureStimulus.Noise(transform.position, noiseRadius, true), noiseDuration);
        }
    }
}
