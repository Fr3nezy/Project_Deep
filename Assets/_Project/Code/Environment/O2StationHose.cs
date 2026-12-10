using Deeploration.Player;
using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Innesto della stazione O₂ che si aggancia da solo al casco. Quando il diver sta sulle impronte sotto il braccio
    /// (il trigger di questo oggetto) e la stazione lo sta ricaricando, la spina va dalla posa di riposo al punto
    /// d'aggancio in cima al casco e lo segue; il tubo in mezzo è un PhysicsCable con la spina cinematica. Torna su
    /// a bombola piena o quando il diver esce dal trigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [DefaultExecutionOrder(-10)] // prima del LateUpdate di PhysicsCable, che disegna il tubo fino alla spina
    public sealed class O2StationHose : MonoBehaviour
    {
        [Tooltip("Stazione che ricarica (il componente sul trigger della ricarica).")]
        [SerializeField] private OxygenRefillStation station;
        [Tooltip("Spina mossa da qui: Rigidbody cinematico, Grabbable spento e senza collider (spina del PhysicsCable).")]
        [SerializeField] private Transform plug;
        [Tooltip("Posa della spina a riposo, sotto il tubo del braccio.")]
        [SerializeField] private Transform restPoint;
        [Tooltip("Punto d'aggancio in cima al casco. Vuoto = camera principale + helmetOffset.")]
        [SerializeField] private Transform helmetPoint;
        [Tooltip("Scarto in metri, nel mondo, dalla camera al punto d'aggancio quando helmetPoint è vuoto.")]
        [SerializeField] private Vector3 helmetOffset = new Vector3(0f, 0.3f, 0f);
        [Tooltip("Velocità della spina in discesa e in risalita, m/s.")]
        [SerializeField, Min(0.05f)] private float travelSpeed = 0.6f;
        [Tooltip("Sopra questa frazione di ossigeno l'innesto si stacca.")]
        [SerializeField, Range(0.9f, 1f)] private float releaseAt = 0.999f;

        private OxygenSystem diver;
        private bool released;
        private bool latched;
        private Transform cameraPoint;

        /// <summary>Vero mentre la spina è sul casco.</summary>
        public bool IsLatched => latched;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Start()
        {
            // Grabbable.Awake accende l'interpolazione: su una spina mossa per transform la farebbe tornare indietro.
            if (plug != null && plug.TryGetComponent(out Rigidbody body))
            {
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
            }
            // shortcut: un solo diver, casco solidale alla camera principale. Con più diver, helmetPoint dal player.
            if (helmetPoint == null && Camera.main != null) cameraPoint = Camera.main.transform;
        }

        private void OnTriggerEnter(Collider other)
        {
            OxygenSystem oxy = other.GetComponentInParent<OxygenSystem>();
            if (oxy == null) return;
            diver = oxy;
            released = false;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<OxygenSystem>() == diver) diver = null;
        }

        private void LateUpdate()
        {
            if (plug == null || restPoint == null) return;
            bool attach = diver != null && !released && station != null && station.IsDocked
                          && station.DockedOxygen == diver;
            if (attach && diver.NormalizedOxygen >= releaseAt)
            {
                released = true;
                attach = false;
            }

            Vector3 target = attach ? HelmetPosition() : restPoint.position;
            if (attach && latched)
            {
                plug.position = target;
            }
            else
            {
                plug.position = Vector3.MoveTowards(plug.position, target, travelSpeed * Time.deltaTime);
                latched = attach && (plug.position - target).sqrMagnitude < 1e-4f;
            }
            if (!attach) latched = false;
            plug.rotation = restPoint.rotation;
        }

        private Vector3 HelmetPosition()
        {
            if (helmetPoint != null) return helmetPoint.position;
            return cameraPoint != null ? cameraPoint.position + helmetOffset : restPoint.position;
        }
    }
}
