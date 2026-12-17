using Deeploration.Player;
using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Deeploration.Interaction
{
    /// <summary>
    /// Trascinamento fisico col crosshair: tenendo premuto il tasto sinistro su un <see cref="Grabbable"/> il punto
    /// afferrato viene tirato verso un punto davanti alla camera con una forza limitata, quindi gli oggetti pesanti
    /// arrivano lenti. Il diver rallenta in base alla massa. Si stacca al rilascio, se l'oggetto resta indietro oltre
    /// breakDistance o quando entra in uno slot. Va sul PlayerCapsule, accanto a DiverController.
    /// </summary>
    public sealed class PlayerGrab : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private KeyCode grabKey = KeyCode.Mouse0;
        [Tooltip("Tasto di lancio dell'oggetto tenuto (Input Manager vecchio; col New Input System è il tasto destro).")]
        [SerializeField] private KeyCode throwKey = KeyCode.Mouse1;

        [Tooltip("Distanza massima dalla camera per afferrare (m).")]
        [SerializeField, Min(0.5f)] private float grabDistance = 3f;
        // Presa prevedibile (playtest 2026-11-25): distanza fissa, pitch limitato, sopra il fondale, bersaglio smussato, rotazione agganciata allo sguardo.
        [Tooltip("Distanza a cui l'oggetto viene portato, qualunque sia la distanza di presa (m). Non vale per leve e cerniere.")]
        [SerializeField, Min(0.3f), FormerlySerializedAs("minHoldDistance")] private float carryDistance = 1.5f;
        [Tooltip("Quanto lo sguardo in alto o in basso sposta l'oggetto (gradi di pitch, oltre non conta).")]
        [SerializeField, Range(0f, 89f)] private float pitchLimit = 20f;
        [Tooltip("Spazio minimo fra il fondo dell'oggetto e la superficie sotto il bersaglio (m).")]
        [SerializeField, Min(0f)] private float groundClearance = 0.25f;
        [Tooltip("Ritardo con cui il bersaglio segue lo sguardo (s): peso senza rimbalzi. 0 = immediato.")]
        [SerializeField, Min(0f)] private float targetSmoothTime = 0.2f;
        [Tooltip("Molla che tiene fissa la rotazione attorno alla verticale rispetto allo sguardo (rad/s). Solo KeepUpright, 0 = libera.")]
        [SerializeField, Min(0f)] private float yawFrequency = 4f;
        [Tooltip("Oltre questa distanza fra punto afferrato e bersaglio la presa si stacca (m).")]
        [SerializeField, Min(0.5f)] private float breakDistance = 2.5f;
        // L'oggetto davanti al crosshair copriva la visuale (playtest 2026-11-23): lo si porta basso, come a mani basse.
        [Tooltip("Gradi sotto la linea di vista a cui l'oggetto viene tenuto. 0 = sul crosshair.")]
        [SerializeField, Range(0f, 45f)] private float holdDropAngle = 16.5f;
        [Tooltip("Abbassamento massimo sotto la linea di vista, in metri: oltre, a presa lontana il magnete di GrabSocket molla.")]
        [SerializeField, Min(0f)] private float holdDropMax = 0.45f;

        [Header("Forza")]
        [Tooltip("Velocità cercata per metro di distanza dal bersaglio (1/s).")]
        [SerializeField, Min(0f)] private float followStrength = 6f;
        [SerializeField, Min(0f)] private float maxFollowSpeed = 4f;
        [Tooltip("Forza massima della presa (N): con massa m l'accelerazione massima è maxForce / m.")]
        [SerializeField, Min(0f)] private float maxForce = 400f;

        [Header("Diver")]
        [Tooltip("Massa a cui il diver cammina a metà velocità mentre trascina (kg).")]
        [SerializeField, Min(0.1f)] private float massForHalfSpeed = 40f;

        [Header("Debug (sola lettura)")]
        [SerializeField] private Grabbable held;

        private DiverController diver;
        private Vector3 localAnchor;
        private float holdDistance;
        // Leve e cerniere (oggetti con Joint): presa sul punto afferrato, niente distanza minima né abbassamento, sennò tira contro il pannello.
        private bool jointed;
        // Dal punto afferrato al fondo dei collider, misurato alla presa: per tenere l'oggetto sopra il fondale.
        private float anchorHeight;
        private float yawOffset;
        private Vector3 smoothTarget, smoothVelocity;

        public Grabbable Held => held;

        /// <summary>
        /// 0..1, scritto ogni passo fisico dal magnete di <see cref="GrabSocket"/> che sta attirando l'oggetto tenuto:
        /// la forza della presa scala di (1 − valore), così vicino allo snap comanda il magnete. Si azzera dopo l'uso.
        /// </summary>
        public float MagnetYield { get; set; }

        /// <summary>Appena preso un Grabbable (suono della presa).</summary>
        public event System.Action<Grabbable> OnGrabbed;

        /// <summary>Vero se la camera guarda il punto (entro 15 gradi dal mirino) da non più di range metri.</summary>
        public bool LooksAt(Vector3 point, float range)
        {
            if (playerCamera == null) return false;
            Vector3 to = point - playerCamera.transform.position;
            return to.sqrMagnitude <= range * range && Vector3.Angle(playerCamera.transform.forward, to) <= 15f;
        }

        /// <summary>
        /// Punto verso cui la presa tira l'oggetto tenuto: a holdDistance lungo lo yaw del diver e il pitch della camera
        /// limitato a pitchLimit, abbassato di holdDropAngle (al massimo holdDropMax metri), mai sotto la superficie
        /// sottostante. Per leve e cerniere: sulla linea di vista a holdDistance.
        /// </summary>
        public Vector3 HoldTarget
        {
            get
            {
                Transform view = playerCamera.transform;
                if (jointed) return view.position + view.forward * holdDistance;
                float pitch = Mathf.Asin(Mathf.Clamp(view.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                Quaternion aim = Quaternion.Euler(-Mathf.Clamp(pitch, -pitchLimit, pitchLimit), transform.eulerAngles.y, 0f);
                float drop = Mathf.Min(holdDistance * Mathf.Tan(holdDropAngle * Mathf.Deg2Rad), holdDropMax);
                Vector3 target = view.position + aim * new Vector3(0f, -drop, holdDistance);
                float floor = SurfaceBelow(target, view.position.y);
                target.y = Mathf.Max(target.y, floor + anchorHeight + groundClearance);
                return target;
            }
        }

        private void Awake()
        {
            diver = GetComponent<DiverController>();
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera == null) playerCamera = Camera.main;
        }

        private void OnDisable() => Release();

        private void Update()
        {
            if (GameCursor.IsFree) return; // menu aperto
            bool pressed = false, releasedKey = false;
#if ENABLE_INPUT_SYSTEM
            bool heldInput = false, hasDevice = false;
            if (Mouse.current != null)
            {
                hasDevice = true;
                pressed |= Mouse.current.leftButton.wasPressedThisFrame;
                heldInput |= Mouse.current.leftButton.isPressed;
            }
            if (PadInput.Connected)
            {
                hasDevice = true;
                pressed |= PadInput.Pressed(PadInput.Grab);
                heldInput |= PadInput.Held(PadInput.Grab);
            }
            releasedKey |= hasDevice && !heldInput; // stato e non evento: rilasciato in pausa, l'oggetto cade alla ripresa
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(grabKey);
            releasedKey |= Input.GetKeyUp(grabKey);
#endif
            bool throwPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null) throwPressed |= Mouse.current.rightButton.wasPressedThisFrame;
            throwPressed |= PadInput.Pressed(PadInput.Throw);
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            throwPressed |= Input.GetKeyDown(throwKey);
#endif
            if (pressed && held == null) TryGrab();
            if (throwPressed) Throw();
            if (releasedKey) Release();
        }

        /// <summary>
        /// Lancia l'oggetto tenuto lungo lo sguardo, se ha <see cref="Grabbable.ThrowSpeed"/> &gt; 0 (non leve e
        /// cerniere). Ritorna true se l'ha lanciato.
        /// </summary>
        public bool Throw()
        {
            if (held == null || jointed || held.ThrowSpeed <= 0f) return false;
            Rigidbody body = held.Body;
            float speed = held.ThrowSpeed;
            Release();
            body.AddForce(playerCamera.transform.forward * speed, ForceMode.VelocityChange);
            return true;
        }

        /// <summary>Afferra il Grabbable sotto il crosshair, se c'è entro grabDistance. Ritorna true se l'ha preso.</summary>
        public bool TryGrab()
        {
            Grabbable target = FindTarget(out RaycastHit hit);
            if (target == null) return false;
            if (target.IsSocketed) target.Holder.Eject();

            held = target;
            held.IsHeld = true;
            jointed = held.GetComponent<Joint>() != null;
            holdDistance = jointed ? hit.distance : carryDistance;
            bool any = false;
            Bounds bounds = default;
            foreach (Collider c in held.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger) continue;
                if (any) bounds.Encapsulate(c.bounds); else { bounds = c.bounds; any = true; }
            }
            // KeepUpright: si porta sempre dal centro della faccia alta, così l'altezza non dipende da dove lo si è afferrato.
            Vector3 grip = hit.point;
            if (held.KeepsUpright && any)
            {
                Vector3 center = held.Body.worldCenterOfMass;
                grip = new Vector3(center.x, bounds.max.y, center.z);
            }
            localAnchor = held.transform.InverseTransformPoint(grip);
            anchorHeight = any ? Mathf.Max(0f, grip.y - bounds.min.y) : 0f;
            yawOffset = held.LocksRotation ? 0f : Mathf.DeltaAngle(transform.eulerAngles.y, held.Body.rotation.eulerAngles.y);
            if (held.LocksRotation)
            {
                // Oggetto trasportato: non urta nulla, se no si impiglia nelle rocce e cade di mano salendo.
                held.Body.freezeRotation = true;
                held.Body.excludeLayers = ~0;
            }
            smoothTarget = grip;
            smoothVelocity = Vector3.zero;
            if (diver != null) diver.SpeedMultiplier = 1f / (1f + held.Body.mass / massForHalfSpeed);
            OnGrabbed?.Invoke(held);
            return true;
        }

        /// <summary>Grabbable libero (o in uno slot che lo lascia estrarre) sotto il crosshair entro grabDistance, o null. Non lo afferra.</summary>
        public Grabbable FindTarget(out RaycastHit targetHit)
        {
            targetHit = default;
            if (playerCamera == null) return null;
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            foreach (RaycastHit hit in Physics.RaycastAll(ray, grabDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                Grabbable target = hit.rigidbody != null ? hit.rigidbody.GetComponent<Grabbable>() : null;
                if (target == null || (target.IsSocketed && (target.Holder == null || !target.Holder.AllowEject))) continue;
                targetHit = hit;
                return target;
            }
            return null;
        }

        // Superficie più alta sotto point, cercata dall'altezza della camera in giù; -inf se non ce n'è fino a sotto l'oggetto.
        private float SurfaceBelow(Vector3 point, float fromY)
        {
            float best = float.NegativeInfinity;
            Vector3 origin = new Vector3(point.x, fromY, point.z);
            float length = fromY - point.y + anchorHeight + groundClearance;
            if (length <= 0f) return best;
            foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, length, ~0, QueryTriggerInteraction.Ignore))
            {
                if ((held != null && hit.rigidbody == held.Body) || hit.collider.transform.IsChildOf(transform)) continue;
                best = Mathf.Max(best, hit.point.y);
            }
            return best;
        }

        public void Release()
        {
            if (held != null)
            {
                held.IsHeld = false;
                if (held.LocksRotation) PutDown(held);
            }
            held = null;
            MagnetYield = 0f;
            if (diver != null) diver.SpeedMultiplier = 1f;
        }

        private void PutDown(Grabbable item)
        {
            Rigidbody body = item.Body;
            body.freezeRotation = false;
            body.excludeLayers = 0;
            if (item.IsSocketed || playerCamera == null) return;
            // Se è rimasto oltre una roccia (in mano la attraversa), torna dal lato del sub.
            Vector3 eye = playerCamera.transform.position;
            Vector3 to = body.position - eye;
            float nearest = float.PositiveInfinity;
            Vector3 safe = body.position;
            foreach (RaycastHit hit in Physics.RaycastAll(eye, to.normalized, to.magnitude,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody == body || hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
                nearest = hit.distance;
                safe = hit.point + hit.normal * 0.2f;
            }
            body.position = safe;
        }

        private void FixedUpdate()
        {
            if (held == null) return;
            if (held.IsSocketed || !held.isActiveAndEnabled) { Release(); return; }

            Rigidbody body = held.Body;
            Vector3 anchor = held.transform.TransformPoint(localAnchor);
            Vector3 goal = HoldTarget;
            Vector3 feedForward = Vector3.zero;
            if (jointed) smoothTarget = goal;
            else
            {
                smoothTarget = Vector3.SmoothDamp(smoothTarget, goal, ref smoothVelocity, targetSmoothTime, Mathf.Infinity, Time.fixedDeltaTime);
                feedForward = smoothVelocity;
            }
            // Dal bersaglio smussato: un giro rapido della visuale non stacca la presa, un oggetto bloccato sì.
            if ((smoothTarget - anchor).magnitude > breakDistance) { Release(); return; }
            // Insegue il bersaglio smussato con la sua velocità più una correzione: la forza satura solo negli urti.
            Vector3 desired = Vector3.ClampMagnitude((smoothTarget - anchor) * followStrength + feedForward, maxFollowSpeed);
            float forceLimit = maxForce * (1f - Mathf.Clamp01(MagnetYield));
            MagnetYield = 0f;
            // KeepUpright: forza nel baricentro, così la presa non fa ruotare l'oggetto (lo tiene dritto Grabbable).
            if (held.KeepsUpright)
            {
                Vector3 force = (desired - body.linearVelocity) * body.mass / Time.fixedDeltaTime;
                body.AddForce(Vector3.ClampMagnitude(force, forceLimit));
                if (held.LocksRotation)
                {
                    // Blocco: né urti né cavo la inclinano; si raddrizza in un attimo e segue lo sguardo.
                    body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), 360f * Time.fixedDeltaTime);
                }
                else if (yawFrequency > 0f)
                {
                    // Molla a smorzamento critico attorno alla verticale: l'oggetto mostra sempre lo stesso lato.
                    float error = Mathf.DeltaAngle(body.rotation.eulerAngles.y, transform.eulerAngles.y + yawOffset) * Mathf.Deg2Rad;
                    body.AddTorque(Vector3.up * (error * yawFrequency * yawFrequency - body.angularVelocity.y * 2f * yawFrequency), ForceMode.Acceleration);
                }
            }
            else
            {
                Vector3 force = (desired - body.GetPointVelocity(anchor)) * body.mass / Time.fixedDeltaTime;
                body.AddForceAtPosition(Vector3.ClampMagnitude(force, forceLimit), anchor);
            }
        }
    }
}
