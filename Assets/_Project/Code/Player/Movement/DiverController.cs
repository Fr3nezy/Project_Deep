using Deeploration.HelmMenu;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using StarterAssets;

namespace Deeploration.Player
{
    /// <summary>
    /// Movimento del diver: camminata pesante sul fondale con inerzia e visuale smorzata dal casco.
    /// Nessun salto: la verticalità è dell'Hydropack (<see cref="DiverHydropack"/>, componente separato che imposta
    /// <see cref="Thrust"/>).
    /// Espone il proprio sforzo fisico come fonte di consumo ossigeno, senza conoscere il serbatoio.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class DiverController : MonoBehaviour, IOxygenDrainSource
    {
        [Header("Profilo")]
        [SerializeField] private DiverProfile profile;

        [Header("Riferimenti")]
        [SerializeField, Tooltip("Target di rotazione verticale della camera (pitch del casco)")]
        private Transform cameraTarget;

        [Header("Fondale")]
        [SerializeField, Tooltip("Layer considerati fondale/superficie calpestabile")]
        private LayerMask groundLayers = ~0;

        [SerializeField, Tooltip("Offset verticale della sfera di contatto col fondale")]
        private float groundedOffset = -0.14f;

        [SerializeField, Tooltip("Raggio della sfera di contatto. Allinearlo al raggio del CharacterController")]
        private float groundedRadius = 0.5f;

        [Header("Stato")]
        [SerializeField, Tooltip("Se attivo, blocca la locomozione orizzontale preservando la rotazione della visuale (freelook).")]
        private bool lockMovement;

        [Header("Debug (sola lettura)")]
        [SerializeField] private bool grounded;
        [SerializeField] private float currentSpeed;

        private CharacterController controller;
        private StarterAssetsInputs input;
#if ENABLE_INPUT_SYSTEM
        private PlayerInput playerInput;
#endif

        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        private float targetPitch;
        private float currentPitch;
        private float targetYaw;
        private bool viewLimited;
        private Vector2 yawLimits;
        private Vector2 pitchLimits;

        private Vector3 cameraBasePosition;
        private float bobCycle;
        private float bobWeight;
        private float bobRoll;
        private bool footDownPending;

        public bool IsGrounded => grounded;
        public float CurrentSpeed => currentSpeed;
        public bool IsSprinting => input != null && input.sprint && currentSpeed > 0.1f;
        public bool LockMovement
        {
            get => lockMovement;
            set
            {
                lockMovement = value;
                if (lockMovement)
                {
                    horizontalVelocity = Vector3.zero;
                    currentSpeed = 0f;
                }
            }
        }

        /// <summary>Quota e offset base della camera (altezza occhi eretta standard).</summary>
        public Vector3 CameraBasePosition
        {
            get => cameraBasePosition;
            set => cameraBasePosition = value;
        }

        /// <summary>Target della camera (PlayerCameraRoot) che il controller ruota e posiziona.</summary>
        public Transform CameraTarget => cameraTarget;

        /// <summary>
        /// Roll fisso della visuale in gradi, sommato al roll del head bob. Serve quando il diver
        /// è seduto su un sedile inclinato (capsula schiantata); 0 in piedi.
        /// </summary>
        public float ViewRoll { get; set; }

        /// <summary>Moltiplicatore della velocità di camminata e corsa (1 = normale). Lo abbassa il grab di oggetti pesanti.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>
        /// Velocità di salita (m/s) su una scala a pioli; 0 = locomozione normale. Con valore &gt; 0 la gravità è
        /// sospesa e avanti sale, indietro scende; guardando in basso (oltre ~30°) i versi si invertono, così dall'alto
        /// si scende nella botola andando avanti. La camminata resta: in cima ci si gira e si cammina sul pavimento.
        /// La imposta <see cref="Deeploration.Environment.Ladder"/>.
        /// </summary>
        public float ClimbSpeed { get; set; }

        /// <summary>
        /// Spinta verso l'alto in m/s² sommata alla gravità; 0 = nessuna. Con spinta il diver si stacca dal fondale e
        /// la velocità di salita resta sotto <see cref="ThrustMaxSpeed"/>. La imposta <see cref="DiverHydropack"/>.
        /// </summary>
        public float Thrust { get; set; }

        /// <summary>Velocità massima di salita sotto spinta, m/s.</summary>
        public float ThrustMaxSpeed { get; set; } = 3f;

        /// <summary>Velocità verticale attuale, m/s (positiva in salita).</summary>
        public float VerticalVelocity => verticalVelocity;

        /// <summary>Emesso quando un piede tocca il fondale. Aggancio per il suono dei passi.</summary>
        public event System.Action OnFootstep;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
            TryGetComponent(out playerInput);
#endif

            if (profile == null)
            {
                Debug.LogError("[DiverController] DiverProfile non assegnato. Componente disabilitato.", this);
                enabled = false;
                return;
            }

            if (input == null)
            {
                Debug.LogError("[DiverController] StarterAssetsInputs non trovato sul diver. Componente disabilitato.", this);
                enabled = false;
                return;
            }

            targetYaw = transform.eulerAngles.y;

            if (cameraTarget != null)
            {
                cameraBasePosition = cameraTarget.localPosition;
                if (cameraBasePosition.sqrMagnitude < 0.001f)
                {
                    cameraBasePosition = new Vector3(0f, 1.375f, 0f);
                    cameraTarget.localPosition = cameraBasePosition;
                }
            }
        }

        private void Update()
        {
            GroundedCheck();
            ApplyGravity();
            Move();
            ApplyHeadBob();
        }

        private void LateUpdate()
        {
            RotateView();
        }

        private void GroundedCheck()
        {
            Vector3 spherePosition = transform.position + Vector3.up * groundedOffset;
            // Senza il layer del diver: la sfera tocca la sua stessa capsula e grounded resterebbe sempre vero.
            grounded = Physics.CheckSphere(spherePosition, groundedRadius, groundLayers & ~(1 << gameObject.layer),
                QueryTriggerInteraction.Ignore);
        }

        private void ApplyGravity()
        {
            if (ClimbSpeed > 0f)
            {
                bool lookingDown = cameraTarget != null && cameraTarget.forward.y < -0.5f;
                verticalVelocity = input.move.y * ClimbSpeed * (lookingDown ? -1f : 1f);
                return;
            }

            if (grounded && verticalVelocity < 0f)
            {
                if (Thrust <= 0f)
                {
                    verticalVelocity = -2f;
                    return;
                }
                verticalVelocity = 0f; // stacco immediato: senza, la spinta perde mezzo secondo a recuperare i -2
            }

            verticalVelocity = Mathf.Max(
                verticalVelocity + (profile.gravity + Thrust) * Time.deltaTime,
                -profile.terminalVelocity);
            if (Thrust > 0f) verticalVelocity = Mathf.Min(verticalVelocity, ThrustMaxSpeed);
        }

        private void Move()
        {
            // Con il controller spento (diver seduto o mosso da una sequenza) non c'è nulla da muovere
            if (!controller.enabled) return;

            if (lockMovement)
            {
                horizontalVelocity = Vector3.zero;
                currentSpeed = 0f;
                Vector3 lockedMotion = Vector3.up * verticalVelocity;
                controller.Move(lockedMotion * Time.deltaTime);
                return;
            }

            Vector3 inputDirection = (transform.right * input.move.x + transform.forward * input.move.y);
            if (inputDirection.sqrMagnitude > 1f) inputDirection.Normalize();

            float targetSpeed = (input.sprint ? profile.sprintSpeed : profile.walkSpeed) * SpeedMultiplier;
            Vector3 targetVelocity = inputDirection * targetSpeed;

            // Accelerazione e decelerazione separate: il diver parte lento e si ferma scivolando
            float rate = targetVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude
                ? profile.acceleration
                : profile.deceleration;

            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                targetVelocity,
                rate * Time.deltaTime);

            currentSpeed = horizontalVelocity.magnitude;

            Vector3 motion = horizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(motion * Time.deltaTime);
        }

        private const float PadBaseLookScale = 0.5f;

        private void RotateView()
        {
            bool padLook = false;
#if ENABLE_INPUT_SYSTEM
            // RightStick ha ScaleVector2(300,300) in gradi/s (ridotto di base a 0.5x); il mouse è già un delta per frame.
            padLook = playerInput != null && playerInput.currentControlScheme == "Gamepad";
#endif
            bool invertY = profile.invertLookY ^ (padLook ? GameSettings.InvertPadY : GameSettings.InvertMouseY);
            float pitchInput = invertY ? -input.look.y : input.look.y;
            float lookScale = profile.lookSensitivity * (padLook
                ? PadBaseLookScale * GameSettings.PadSensitivity * Time.deltaTime
                : GameSettings.MouseSensitivity);

            targetYaw += input.look.x * lookScale;
            targetPitch = Mathf.Clamp(
                targetPitch + pitchInput * lookScale,
                profile.lookDownLimit,
                profile.lookUpLimit);
            if (viewLimited)
            {
                targetYaw = Mathf.Clamp(targetYaw, yawLimits.x, yawLimits.y);
                targetPitch = Mathf.Clamp(targetPitch, pitchLimits.x, pitchLimits.y);
            }

            // Il casco insegue la visuale con ritardo: la testa ha massa
            float t = 1f - Mathf.Exp(-profile.lookDamping * Time.deltaTime);

            float smoothedYaw = Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, t);
            transform.rotation = Quaternion.Euler(0f, smoothedYaw, 0f);

            if (cameraTarget != null)
            {
                currentPitch = Mathf.Lerp(currentPitch, targetPitch, t);
                cameraTarget.localRotation = Quaternion.Euler(currentPitch, 0f, bobRoll + ViewRoll);
            }
        }

        private void ApplyHeadBob()
        {
            if (cameraTarget == null) return;

            if (!profile.enableHeadBob)
            {
                cameraTarget.localPosition = cameraBasePosition;
                bobRoll = 0f;
                return;
            }

            // Il ciclo avanza con la distanza percorsa, non col tempo: la falcata resta
            // agganciata al passo reale a qualsiasi velocità
            bool walking = grounded && currentSpeed > 0.05f;
            if (walking)
            {
                bobCycle += currentSpeed * Time.deltaTime / Mathf.Max(0.01f, profile.bobStrideLength);
                bobCycle %= 1f;
            }

            float targetWeight = walking ? Mathf.Clamp01(currentSpeed / profile.walkSpeed) : 0f;
            bobWeight = Mathf.MoveTowards(bobWeight, targetWeight, profile.bobSettleSpeed * Time.deltaTime);

            float phase = bobCycle * Mathf.PI * 2f;

            // Verticale al doppio della frequenza: due appoggi per falcata
            float vertical = -Mathf.Abs(Mathf.Cos(phase)) * profile.bobVerticalAmplitude;
            float lateral = Mathf.Sin(phase) * profile.bobLateralAmplitude;

            cameraTarget.localPosition = cameraBasePosition + new Vector3(lateral, vertical, 0f) * bobWeight;
            bobRoll = -Mathf.Sin(phase) * profile.bobRollAmplitude * bobWeight;

            EmitFootstep(phase);
        }

        private void EmitFootstep(float phase)
        {
            bool atLowPoint = Mathf.Abs(Mathf.Cos(phase)) > 0.98f;

            if (atLowPoint && !footDownPending && bobWeight > 0.2f)
            {
                footDownPending = true;
                OnFootstep?.Invoke();
            }
            else if (!atLowPoint)
            {
                footDownPending = false;
            }
        }

        public float GetOxygenDrainPerSecond()
        {
            if (currentSpeed <= 0.05f) return 0f;

            float effortDrain = input.sprint ? profile.sprintOxygenDrain : profile.walkOxygenDrain;
            return effortDrain * (currentSpeed / profile.sprintSpeed);
        }

        /// <summary>
        /// Imposta il pitch della visuale senza smorzamento, per riprendere il controllo
        /// dalla posa lasciata da una sequenza scriptata senza scatti.
        /// </summary>
        public void SetViewPitch(float pitch)
        {
            currentPitch = Mathf.Clamp(pitch, profile.lookDownLimit, profile.lookUpLimit);
            targetPitch = currentPitch;
        }

        /// <summary>
        /// Chiude la visuale in un settore, per un diver seduto: yaw in gradi del mondo attorno allo yaw attuale,
        /// pitch negativo verso l'alto. Vale per tutta la scena.
        /// </summary>
        public void LimitView(Vector2 yaw, Vector2 pitch)
        {
            viewLimited = true;
            yawLimits = yaw;
            pitchLimits = pitch;
        }

        /// <summary>
        /// Mette il diver in piedi in un punto, visuale dritta e controlli attivi.
        /// Usato alla fine di HatchExit, dai teletrasporti del menu cheat e dalla partenza fuori capsula.
        /// </summary>
        public void PlaceStanding(Vector3 position, float yaw, float eyeHeight)
        {
            // Il CharacterController sovrascrive la posizione se resta acceso durante il teletrasporto.
            if (controller != null) controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (controller != null) controller.enabled = true;

            ViewRoll = 0f;
            cameraBasePosition = new Vector3(0f, eyeHeight, 0f);
            if (cameraTarget != null) cameraTarget.SetLocalPositionAndRotation(cameraBasePosition, Quaternion.identity);
            enabled = true;
            SetViewPitch(0f);
            ResetMotion();
            LockMovement = false;
        }

        public void ResetMotion()
        {
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            currentSpeed = 0f;
            bobCycle = 0f;
            bobWeight = 0f;
            bobRoll = 0f;
            footDownPending = false;
            targetYaw = transform.eulerAngles.y;
            targetPitch = currentPitch;

            if (cameraTarget != null)
            {
                if (cameraBasePosition.sqrMagnitude < 0.001f)
                {
                    cameraBasePosition = new Vector3(0f, 1.375f, 0f);
                }
                cameraTarget.localPosition = cameraBasePosition;
                cameraTarget.localRotation = Quaternion.Euler(currentPitch, 0f, ViewRoll);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = grounded
                ? new Color(0f, 1f, 0f, 0.35f)
                : new Color(1f, 0f, 0f, 0.35f);

            Gizmos.DrawSphere(transform.position + Vector3.up * groundedOffset, groundedRadius);
        }
    }
}
