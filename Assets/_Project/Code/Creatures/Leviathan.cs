using System;
using System.Collections.Generic;
using Deeploration.Player;
using UnityEngine;

namespace Deeploration.Creatures
{
    /// <summary>Stati del leviatano.</summary>
    public enum LeviathanState
    {
        /// <summary>Gira attorno al centro della pattuglia, bocca ristretta.</summary>
        Patrol,
        /// <summary>Va verso l'ultima luce o l'ultimo rumore del sub, bocca a metà.</summary>
        Investigate,
        /// <summary>Si lancia sul sub a bocca allargata e spalancata; se lo prende, lo inghiotte.</summary>
        Attack,
        /// <summary>Dopo l'attacco: bocca chiusa, ignora gli stimoli, torna alla pattuglia.</summary>
        Recover,
        /// <summary>
        /// Death stare: individuato il sub, gli orbita attorno lento fissandolo a bocca larga. Allo scadere, o se il
        /// sub cambia luce, scatta in Attacco.
        /// </summary>
        Stare
    }

    /// <summary>
    /// Leviatano (Pelican Eel gigante, Z4): creatura unica fuori dal pool del <see cref="CreatureManager"/>, da cui
    /// legge solo stimoli e posizione del sub. Pattuglia → Indaga (la luce del sub lo attira, il rumore lo guida) →
    /// Death stare (orbita e fissa il sub) → Attacco (inghiotte: ossigeno a zero, il respawn lo fa
    /// <see cref="DiverRespawn"/>) → Recupero.
    /// Il corpo lo anima <see cref="SwimChain"/>, la bocca <see cref="LeviathanJaw"/>; qui si muove solo la radice.
    /// </summary>
    public sealed class Leviathan : MonoBehaviour
    {
        [Header("Riferimenti")]
        [Tooltip("Manager della scena: stimoli del frame e posizione del sub.")]
        [SerializeField] private CreatureManager manager;
        [Tooltip("Ossigeno del sub: l'inghiottimento lo porta a zero.")]
        [SerializeField] private OxygenSystem diverOxygen;
        [Tooltip("Torcia del sub: nel death stare un cambio di luce (modo, accesa/spenta, riparo) fa scattare l'attacco.")]
        [SerializeField] private DiverFlashlight diverLight;
        [Tooltip("Bocca da guidare.")]
        [SerializeField] private LeviathanJaw jaw;
        [Tooltip("Punti del corpo da cui il leviatano vede la luce (es. metà corpo), oltre alla radice.")]
        [SerializeField] private Transform[] senses = new Transform[0];
        [Tooltip("Luce dell'esca in punta alla coda (facoltativa): pulsa.")]
        [SerializeField] private Light lure;
        [Tooltip("Suono di presenza in loop (facoltativo): volume e tono seguono lo stato.")]
        [SerializeField] private AudioSource presence;
        [Tooltip("Mesh con le pinne (facoltativa), shader Deeplonauts/Fish: riceve fase e ampiezza dell'ondulazione.")]
        [SerializeField] private Renderer body;

        [Header("Pinne")]
        [Tooltip("Velocità dell'onda sulle pinne in pattuglia (rad/s); Indaga ×1.6, Death stare ×0.7, Attacco ×0.5.")]
        [SerializeField, Min(0f)] private float finFrequency = 1.5f;
        [Tooltip("Ampiezza relativa delle pinne nello scatto d'attacco: schiacciate, silhouette più leggibile.")]
        [SerializeField, Range(0f, 1f)] private float finAttackAmount = 0.3f;

        [Header("Pattuglia")]
        [Tooltip("Centro della pattuglia; se nullo, la posizione di partenza.")]
        [SerializeField] private Transform patrolCenter;
        [SerializeField, Min(1f)] private float patrolRadius = 22f;
        [SerializeField, Min(0f)] private float cruiseSpeed = 3f;

        [Header("Sensi")]
        [Tooltip("Moltiplica la portata dei rumori del sub.")]
        [SerializeField, Min(0f)] private float hearingSensitivity = 2f;
        [Tooltip("Moltiplica la portata delle luci del sub (le luci lo attirano).")]
        [SerializeField, Min(0f)] private float lightSensitivity = 1.5f;
        [Tooltip("Secondi per cui ricorda l'ultimo stimolo.")]
        [SerializeField, Min(0f)] private float memory = 6f;

        [Header("Indagine e attacco")]
        [SerializeField, Min(0f)] private float investigateSpeed = 4.5f;
        [Tooltip("Entro questa distanza dalla bocca, con il sub percepito, passa al death stare (m).")]
        [SerializeField, Min(0f)] private float attackRange = 28f;
        [SerializeField, Min(0f)] private float strikeSpeed = 10f;
        [Tooltip("Accelerazione dello scatto (m/s²): dall'orbita lenta alla velocità d'attacco in meno di un secondo.")]
        [SerializeField, Min(0.1f)] private float strikeAcceleration = 15f;
        [Tooltip("Durata massima dello slancio (s).")]
        [SerializeField, Min(0.5f)] private float attackDuration = 6f;
        [Tooltip("Centro della bocca davanti alla radice (m, asse Z locale).")]
        [SerializeField] private float mouthForward = 6f;
        [Tooltip("Raggio entro cui il sub viene inghiottito (m).")]
        [SerializeField, Min(0f)] private float gulpRadius = 9f;
        [SerializeField, Min(0f)] private float recoverTime = 12f;

        [Header("Death stare")]
        [Tooltip("Raggio dell'orbita attorno alla testa del sub (m, misurato dalla radice del leviatano).")]
        [SerializeField, Min(1f)] private float stareDistance = 15f;
        [SerializeField, Min(0f)] private float stareSpeed = 2f;
        [Tooltip("Durata del death stare prima dello scatto (s).")]
        [SerializeField, Min(0f)] private float stareDuration = 10f;
        [Tooltip("Quanto la testa si gira dal moto verso il sub (°). In orbita il sub è a 90° dal moto: con 60 la testa lo guarda a 30°, ma il collo si piega più della catena (maxBend).")]
        [SerializeField, Range(0f, 80f)] private float stareLookAngle = 60f;

        [Header("Bocca")]
        [Tooltip("Periodo del respiro della bocca in pattuglia, fra Idle e IdleOpen (s).")]
        [SerializeField, Min(0.5f)] private float breathPeriod = 8f;

        [Header("Moto")]
        [Tooltip("Virata in crociera (°/s); in attacco il doppio.")]
        [SerializeField, Min(1f)] private float turnRate = 25f;
        [SerializeField, Min(0.1f)] private float acceleration = 2f;
        [Tooltip("Beccheggio massimo (°).")]
        [SerializeField, Range(0f, 60f)] private float maxPitch = 25f;
        [Tooltip("Altezza del sub sopra la sua posizione (m): dove punta la bocca.")]
        [SerializeField] private float diverAimHeight = 1.4f;

        private Vector3 center;
        private Vector3 heading;
        private float speed;
        private Vector3 target;
        private float lastSensed = float.NegativeInfinity;
        private float stateTime;
        private float lureBase;
        private (FlashlightMode mode, bool on) stareLight;
        private float finPhase;
        private float finAmount = 1f;
        private MaterialPropertyBlock finBlock;
        private static readonly int FinPhaseId = Shader.PropertyToID("_FinPhase");
        private static readonly int FinAmountId = Shader.PropertyToID("_FinAmount");

        /// <summary>Stato attuale.</summary>
        public LeviathanState State { get; private set; }

        /// <summary>Velocità attuale (m/s).</summary>
        public float Speed => speed;

        /// <summary>Centro della bocca nel mondo.</summary>
        public Vector3 MouthCenter => transform.position + transform.forward * mouthForward;

        /// <summary>Chiamato quando il sub viene inghiottito.</summary>
        public event Action OnGulp;

        private void Awake()
        {
            center = patrolCenter != null ? patrolCenter.position : transform.position;
            if (lure != null) lureBase = lure.intensity;
        }

        private void OnEnable()
        {
            heading = transform.forward;
            speed = cruiseSpeed;
            Enter(LeviathanState.Patrol);
        }

        private void Enter(LeviathanState state)
        {
            State = state;
            stateTime = 0f;
            // Riparte da dove guarda la testa: uscendo dal death stare lo scatto parte dritto sul sub, senza salto.
            heading = transform.forward;
            if (state == LeviathanState.Stare) stareLight = DiverLight();
        }

        // Luce del sub come la vede il death stare: modo e fascio acceso (alimentato e fuori dai cespugli).
        private (FlashlightMode, bool) DiverLight() =>
            diverLight == null ? default : (diverLight.CurrentMode, diverLight.BeamPowered && !diverLight.Hidden);

        private void Update()
        {
            float dt = Time.deltaTime;
            float now = Time.time;
            stateTime += dt;
            bool sensed = State != LeviathanState.Recover && Sense(now);
            Vector3 diver = manager != null && manager.HasPlayer
                ? manager.PlayerPosition + Vector3.up * diverAimHeight
                : transform.position + transform.forward * 1000f;
            float toMouth = Vector3.Distance(diver, MouthCenter);
            bool recent = now - lastSensed <= memory;

            float desiredSpeed = cruiseSpeed;
            float turn = turnRate;
            float accel = acceleration;
            Vector3 goal;
            switch (State)
            {
                case LeviathanState.Patrol:
                    goal = PatrolPoint(center, patrolRadius);
                    if (sensed) Enter(toMouth <= attackRange ? LeviathanState.Stare : LeviathanState.Investigate);
                    break;
                case LeviathanState.Investigate:
                    goal = target;
                    desiredSpeed = investigateSpeed;
                    if (recent && toMouth <= attackRange) Enter(LeviathanState.Stare);
                    else if (!recent) Enter(LeviathanState.Patrol);
                    break;
                case LeviathanState.Stare:
                    // Inseguendo un punto 35° avanti sul cerchio R l'orbita si stabilizza a R·cos35°: compenso.
                    goal = PatrolPoint(diver, stareDistance / Mathf.Cos(35f * Mathf.Deg2Rad));
                    desiredSpeed = stareSpeed;
                    // shortcut: la fuga del sub non fa ancora scattare l'attacco (da decidere con Manu: velocità o
                    // distanza); oggi lo fanno solo il cambio di luce e lo scadere del tempo.
                    if (stateTime >= stareDuration || !DiverLight().Equals(stareLight)) Enter(LeviathanState.Attack);
                    break;
                case LeviathanState.Attack:
                    goal = diver;
                    desiredSpeed = strikeSpeed;
                    accel = strikeAcceleration;
                    turn = turnRate * 2f;
                    if (toMouth <= gulpRadius) Gulp();
                    else if (stateTime >= attackDuration) Enter(LeviathanState.Recover);
                    break;
                default:
                    goal = PatrolPoint(center, patrolRadius);
                    if (stateTime >= recoverTime) Enter(LeviathanState.Patrol);
                    break;
            }

            Steer(goal, desiredSpeed, turn, accel, dt);
            // Nel death stare la testa si gira verso il sub (entro stareLookAngle dal moto): lo fissa mentre orbita.
            if (State == LeviathanState.Stare && manager != null && manager.HasPlayer)
            {
                Vector3 look = Vector3.RotateTowards(heading, (diver - transform.position).normalized,
                    stareLookAngle * Mathf.Deg2Rad, 0f);
                transform.rotation = Quaternion.LookRotation(look, Vector3.up);
            }
            if (jaw != null)
            {
                float breath = 0.5f - 0.5f * Mathf.Cos(now * Mathf.PI * 2f / breathPeriod);
                switch (State)
                {
                    case LeviathanState.Stare:
                        jaw.SetPose(LeviathanPose.StareStart, LeviathanPose.StareEnd, stateTime / Mathf.Max(stareDuration, 0.01f));
                        break;
                    case LeviathanState.Attack: jaw.SetPose(LeviathanPose.Strike); break;
                    case LeviathanState.Recover: jaw.SetPose(LeviathanPose.Idle); break;
                    default: jaw.SetPose(LeviathanPose.Idle, LeviathanPose.IdleOpen, breath); break;
                }
                jaw.responsiveness = State == LeviathanState.Attack ? 6f : State == LeviathanState.Recover ? 3f : 1.5f;
            }
            if (lure != null) lure.intensity = lureBase * (0.6f + 0.4f * Mathf.Sin(now * 1.7f));
            if (presence != null)
            {
                float loud = State == LeviathanState.Attack ? 1f
                    : State == LeviathanState.Investigate || State == LeviathanState.Stare ? 0.7f : 0.4f;
                presence.volume = Mathf.MoveTowards(presence.volume, loud, dt);
                presence.pitch = Mathf.MoveTowards(presence.pitch, State == LeviathanState.Attack ? 1.2f : 1f, dt);
            }
            if (body != null)
            {
                // Fase integrata: al cambio di stato cambia la velocità dell'onda, la fase non salta.
                float rate = State == LeviathanState.Attack ? 0.5f : State == LeviathanState.Investigate ? 1.6f
                    : State == LeviathanState.Stare ? 0.7f : 1f;
                finPhase = (finPhase + finFrequency * rate * dt) % (Mathf.PI * 2f);
                finAmount = Mathf.MoveTowards(finAmount, State == LeviathanState.Attack ? finAttackAmount : 1f, dt);
                finBlock ??= new MaterialPropertyBlock();
                body.GetPropertyBlock(finBlock);
                finBlock.SetFloat(FinPhaseId, finPhase);
                finBlock.SetFloat(FinAmountId, finAmount);
                body.SetPropertyBlock(finBlock);
            }
        }

        // Punto sul cerchio orizzontale (centro, raggio) 35° più avanti della testa, nel verso in cui gira: cerchio
        // regolare. Serve alla pattuglia e all'orbita del death stare attorno al sub.
        private Vector3 PatrolPoint(Vector3 center, float radius)
        {
            Vector3 radial = transform.position - center;
            radial.y = 0f;
            if (radial.sqrMagnitude < 1e-4f) radial = Vector3.forward;
            float angle = Mathf.Atan2(radial.z, radial.x);
            // Atan2(z, x) cresce da +X verso +Z, cioè con Cross(radiale, direzione).y negativo.
            float dir = Vector3.Cross(radial, heading).y > 0f ? -1f : 1f;
            angle += dir * 35f * Mathf.Deg2Rad;
            return center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }

        private void Steer(Vector3 goal, float desiredSpeed, float turn, float accel, float dt)
        {
            Vector3 to = goal - transform.position;
            if (to.sqrMagnitude > 1e-4f)
            {
                Vector3 wanted = to.normalized;
                float flat = new Vector2(wanted.x, wanted.z).magnitude;
                float pitch = Mathf.Clamp(Mathf.Atan2(wanted.y, flat) * Mathf.Rad2Deg, -maxPitch, maxPitch);
                Vector3 flatDir = flat > 1e-4f ? new Vector3(wanted.x, 0f, wanted.z) / flat : heading;
                wanted = Quaternion.AngleAxis(-pitch, Vector3.Cross(Vector3.up, flatDir).normalized) * flatDir;
                heading = Vector3.RotateTowards(heading, wanted, turn * Mathf.Deg2Rad * dt, 0f).normalized;
            }
            speed = Mathf.MoveTowards(speed, desiredSpeed, accel * dt);
            // shortcut: niente evitamento di rocce e fondale, il bacino è aperto e la pattuglia sta a mezz'acqua;
            // se il leviatano deve passare per gole o vicino alle pareti serve un probe come in Creature.
            transform.SetPositionAndRotation(transform.position + heading * (speed * dt),
                Quaternion.LookRotation(heading, Vector3.up));
        }

        // Legge gli stimoli del sub del frame. Il rumore passa attraverso tutto; la luce si vede dalla radice o dai
        // punti in senses, dentro il fascio o nell'alone. Aggiorna target e lastSensed, true se ha percepito.
        private bool Sense(float now)
        {
            if (manager == null) return false;
            IReadOnlyList<CreatureStimulus> stimuli = manager.Stimuli;
            bool any = false;
            for (int i = 0; i < stimuli.Count; i++)
            {
                CreatureStimulus s = stimuli[i];
                if (!s.FromPlayer) continue;
                bool hit = s.IsLight ? SeesLight(s, transform.position) : Hears(s);
                for (int k = 0; !hit && s.IsLight && k < senses.Length; k++)
                    if (senses[k] != null) hit = SeesLight(s, senses[k].position);
                if (!hit) continue;
                target = s.Position;
                any = true;
            }
            if (any) lastSensed = now;
            return any;
        }

        private bool Hears(CreatureStimulus s) =>
            Vector3.Distance(MouthCenter, s.Position) <= s.Radius * hearingSensitivity;

        private bool SeesLight(CreatureStimulus s, Vector3 point)
        {
            Vector3 to = point - s.Position;
            float d = to.magnitude;
            if (d > s.Radius * lightSensitivity) return false;
            if (s.ConeCos <= CreatureStimulus.Omnidirectional || d <= s.HaloRadius * lightSensitivity) return true;
            // shortcut: niente linea di vista, il bacino è aperto; con ostacoli fra sub e leviatano serve un Raycast.
            return d > 1e-3f && Vector3.Dot(s.Direction, to / d) >= s.ConeCos;
        }

        private void Gulp()
        {
            if (diverOxygen != null && !diverOxygen.Invulnerable) diverOxygen.Consume(diverOxygen.CurrentOxygen + 1f);
            OnGulp?.Invoke();
            Enter(LeviathanState.Recover);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 c = Application.isPlaying ? center : patrolCenter != null ? patrolCenter.position : transform.position;
            Gizmos.color = Color.cyan;
            const int n = 48;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * patrolRadius,
                    c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * patrolRadius);
            }
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(MouthCenter, gulpRadius);
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(MouthCenter, attackRange);
        }
    }
}
