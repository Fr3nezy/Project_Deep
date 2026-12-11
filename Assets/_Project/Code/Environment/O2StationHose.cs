using Deeploration.Interaction;
using Deeploration.Player;
using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Innesto della stazione O₂ in fondo al PhysicsCable del braccio. A stazione libera penzola sul cavo corto
    /// (Rigidbody dinamico tenuto dalla tensione del cavo). Quando la stazione ricarica il diver, ovunque stia sul suo
    /// trigger e dovunque guardi, il cavo si srotola e l'innesto va da solo sulla cima del casco, poi lo segue.
    /// A bombola piena o quando il diver esce il cavo si riavvolge e tira su l'innesto.
    /// </summary>
    [DefaultExecutionOrder(-10)] // prima del LateUpdate di PhysicsCable, che disegna il tubo fino alla spina
    public sealed class O2StationHose : MonoBehaviour
    {
        private const string HelmetPointPath = "HelmetVisualPivot/HoseAttachPoint";

        [Tooltip("Stazione che ricarica (il componente sul trigger della ricarica).")]
        [SerializeField] private OxygenRefillStation station;
        [Tooltip("Cavo del braccio: la sua spina è l'innesto (Rigidbody, Grabbable spento, senza collider).")]
        [SerializeField] private PhysicsCable cable;
        [Tooltip("Punto d'aggancio in cima al casco. Vuoto = HelmetVisualPivot/HoseAttachPoint sotto la camera principale, se manca camera + helmetOffset.")]
        [SerializeField] private Transform helmetPoint;
        [Tooltip("Scarto in metri, nel mondo, dalla camera al punto d'aggancio quando non c'è nessun punto sul casco.")]
        [SerializeField] private Vector3 helmetOffset = new Vector3(0f, 0.3f, 0f);
        [Tooltip("Lunghezza del cavo a stazione libera, in metri: l'altezza a cui penzola l'innesto.")]
        [SerializeField, Min(0.05f)] private float restLength = 0.2f;
        [Tooltip("Cavo in più oltre la distanza fra braccio e innesto mentre scende o è agganciato: il tubo resta morbido.")]
        [SerializeField, Min(0f)] private float slack = 0.08f;
        [Tooltip("Velocità dell'innesto verso il casco, m/s.")]
        [SerializeField, Min(0.05f)] private float travelSpeed = 0.8f;
        [Tooltip("Sotto questa distanza dal casco l'innesto scatta (aggancio magnetico), metri.")]
        [SerializeField, Min(0f)] private float magnetRange = 0.25f;
        [Tooltip("Velocità dello scatto magnetico, m/s.")]
        [SerializeField, Min(0.05f)] private float magnetSpeed = 2.5f;
        [Tooltip("Velocità con cui il cavo si riavvolge allo sgancio, m/s.")]
        [SerializeField, Min(0.05f)] private float reelSpeed = 0.7f;
        [Tooltip("Sopra questa frazione di ossigeno l'innesto si stacca.")]
        [SerializeField, Range(0.9f, 1f)] private float releaseAt = 0.999f;

        private Transform plug;
        private Rigidbody body;
        private Transform cameraPoint;
        private float length;
        private bool released;
        private bool latched;

        /// <summary>Vero mentre l'innesto è sul casco.</summary>
        public bool IsLatched => latched;

        private void Start()
        {
            if (cable != null && cable.Plug != null)
            {
                plug = cable.Plug.transform;
                body = cable.Plug.Body;
                // Senza: fermo in cima a un'oscillazione si addormenta e resta sospeso, la gravità non lo sveglia.
                if (body != null) body.sleepThreshold = 0f;
            }
            length = restLength;
            if (cable != null) cable.SetLength(length);
            // Grabbable.Awake spegne la gravità anche da disabilitato: lo stato libero va imposto qui.
            SetFree(true, true);
            // shortcut: un solo diver, casco solidale alla camera principale. Con più diver, helmetPoint dal player.
            if (helmetPoint == null && Camera.main != null)
            {
                // Il Player è un prefab a parte: il punto sul casco si cerca per nome invece di un riferimento.
                helmetPoint = Camera.main.transform.Find(HelmetPointPath);
                cameraPoint = Camera.main.transform;
            }
        }

        private void LateUpdate()
        {
            if (plug == null || body == null) return;
            OxygenSystem diver = station != null && station.IsDocked ? station.DockedOxygen : null;
            if (diver == null) released = false; // pronto per la prossima ricarica
            else if (diver.NormalizedOxygen >= releaseAt) released = true;
            bool attach = diver != null && !released;
            float dt = Time.deltaTime;

            if (attach)
            {
                SetFree(false);
                Vector3 target = HelmetPosition();
                if (latched)
                {
                    plug.position = target;
                }
                else
                {
                    float speed = (plug.position - target).sqrMagnitude < magnetRange * magnetRange ? magnetSpeed : travelSpeed;
                    plug.position = Vector3.MoveTowards(plug.position, target, speed * dt);
                    latched = (plug.position - target).sqrMagnitude < 1e-4f;
                }
                plug.rotation = Quaternion.RotateTowards(plug.rotation, transform.rotation, 360f * dt);
                length = Mathf.Max(restLength, Vector3.Distance(cable.Anchor.position, cable.PlugEnd) + slack);
            }
            else
            {
                latched = false;
                SetFree(true);
                length = Mathf.MoveTowards(length, restLength, reelSpeed * dt);
            }
            cable.SetLength(length);
        }

        // Libero: dinamico, appeso al cavo. Agganciato o in discesa: cinematico, mosso da qui.
        private void SetFree(bool free, bool force = false)
        {
            if (body == null || (!force && body.isKinematic != free)) return;
            body.isKinematic = !free;
            body.useGravity = free;
            // Interpolazione solo da dinamico: su un corpo mosso per transform lo farebbe tornare indietro.
            body.interpolation = free ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
        }

        private Vector3 HelmetPosition()
        {
            if (helmetPoint != null) return helmetPoint.position;
            return cameraPoint != null ? cameraPoint.position + helmetOffset : plug.position;
        }
    }
}
