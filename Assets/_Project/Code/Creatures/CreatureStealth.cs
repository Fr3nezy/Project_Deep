using System;
using UnityEngine;

namespace Deeploration.Creatures
{
    /// <summary>
    /// Predatore stealth (viperfish della chiusa 2): vede le luci del sub solo nel suo cono visivo e con la linea di
    /// vista libera, e decide un livello d'allerta (<see cref="StealthAlert"/>). In Neutrale lascia ragionare la
    /// <see cref="Creature"/> da sola (vaga attorno al nido, caccia); in Indaga e Attacco, e mentre si allontana dopo
    /// aver perso interesse, la guida con <see cref="Creature.Guide"/>. <see cref="Creature.Tick"/> chiama
    /// <see cref="Step"/> a ogni frame, con il flag di ragionamento del LOD del manager.
    /// Spec: docs/specs/ViperfishStealth.md.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Creature))]
    public sealed class CreatureStealth : MonoBehaviour
    {
        [Header("Vista")]
        [Tooltip("Semi-angolo del cono visivo attorno al muso (°).")]
        [SerializeField, Range(5f, 180f)] private float viewHalfAngle = 60f;
        [Tooltip("Portata massima a cui vede una luce del sub (m); sotto vale la portata dello stimolo.")]
        [SerializeField, Min(0f)] private float maxSightRange = 25f;
        [Tooltip("Portata a cui vede il corpo del sub muoversi (m).")]
        [SerializeField, Min(0f)] private float motionSightRange = 12f;
        [Tooltip("Velocità del sub (m/s) oltre la quale conta come movimento.")]
        [SerializeField, Min(0f)] private float motionThreshold = 0.3f;
        [Tooltip("Semi-angolo (°) attorno alla direzione «via dal pesce»: in Indaga il sub che si allontana così non lo fa " +
                 "attaccare; verso di lui o di lato sì.")]
        [SerializeField, Range(0f, 90f)] private float awayAngle = 60f;

        [Header("Indagine")]
        [Tooltip("Secondi senza stimoli validi dopo cui perde interesse e torna Neutrale.")]
        [SerializeField, Min(0f)] private float giveUpTime = 5f;
        [Tooltip("Distanza (m) a cui gira attorno al punto indagato.")]
        [SerializeField, Min(0.5f)] private float inspectDistance = 5.5f;
        [Tooltip("Velocità (m/s) verso il punto indagato.")]
        [SerializeField, Min(0.1f)] private float investigateSpeed = 1.2f;
        [Tooltip("Distanza minima (m) dal punto indagato a cui si allontana dopo aver perso interesse.")]
        [SerializeField, Min(0f)] private float leaveDistance = 10f;

        [Header("Attacco")]
        [Tooltip("Velocità (m/s) verso il sub in Attacco.")]
        [SerializeField, Min(0.1f)] private float approachSpeed = 3.5f;
        [Tooltip("Secondi di Avvicinamento senza vedere il casco (linea di vista libera) dopo cui torna a indagare. " +
                 "Finché lo vede non rinuncia.")]
        [SerializeField, Min(0f)] private float attackGiveUpTime = 8f;
        [Tooltip("Altezza del casco sopra i piedi del sub (m).")]
        [SerializeField, Min(0f)] private float helmetHeight = 1.3f;
        [Tooltip("Semi-angolo (°) del cono frontale del sub da cui può partire la carica.")]
        [SerializeField, Range(5f, 120f)] private float frontAngle = 45f;
        [Tooltip("Distanza (m) davanti al casco a cui si posiziona prima di caricare.")]
        [SerializeField, Min(1f)] private float frontDistance = 3.5f;
        [Tooltip("Durata della carica (s) prima dello scatto.")]
        [SerializeField, Min(0.1f)] private float windupTime = 0.8f;
        [Tooltip("Velocità dello scatto verso il casco (m/s).")]
        [SerializeField, Min(0.5f)] private float strikeSpeed = 6f;
        [Tooltip("Durata massima dello scatto (s) prima di tornare in Avvicinamento.")]
        [SerializeField, Min(0.1f)] private float strikeMaxDuration = 1.5f;
        [Tooltip("Secondi senza poter riattaccare dopo un morso.")]
        [SerializeField, Min(0f)] private float biteCooldown = 20f;
        [Tooltip("Durata della fuga (s) dopo un morso.")]
        [SerializeField, Min(0.5f)] private float fleeDuration = 3f;

        [Header("Avvicinamento a scatti")]
        [Tooltip("Velocità degli scatti rispetto a approachSpeed.")]
        [SerializeField, Min(1f)] private float dartSpeedMultiplier = 2f;
        [Tooltip("Velocità delle pause fra uno scatto e l'altro rispetto a approachSpeed.")]
        [SerializeField, Range(0f, 1f)] private float dartPauseSpeed = 0.35f;
        [Tooltip("Durata di uno scatto (s): minimo e massimo, scelta a caso.")]
        [SerializeField] private Vector2 dartDuration = new Vector2(0.25f, 0.5f);
        [Tooltip("Durata della pausa dopo uno scatto (s): minimo e massimo, scelta a caso.")]
        [SerializeField] private Vector2 dartPause = new Vector2(0.2f, 0.7f);
        [Tooltip("Scarto laterale massimo (m) del bersaglio di ogni scatto: la traiettoria a zig-zag.")]
        [SerializeField, Min(0f)] private float dartJitter = 1.5f;

        // Fuga: distanza dal casco del punto di fuga (m) e direzioni provate, in gradi dalla direzione opposta al sub.
        private const float FleeDistance = 8f;
        private static readonly float[] FleeAngles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };
        // Allontanamento: durata massima; distanza orizzontale a cui il punto è raggiunto.
        private const float LeaveMaxTime = 15f;
        private const float LeaveArriveDistance = 1.5f;
        // Il raggio di vista si ferma prima della sorgente: la cella in mano è sul layer Default (obstacleMask).
        private const float SightRayMargin = 0.5f;
        // Punto del corpo del sub controllato per il movimento (m sopra i piedi).
        private const float TorsoHeight = 1f;
        // Passo angolare del giro attorno al punto indagato (°).
        private const float OrbitStep = 40f;
        // Quota del giro sopra il punto indagato (m).
        private const float InspectLift = 0.5f;
        // Margine (°) oltre frontAngle prima che carica e scatto si annullino: piccoli giri di testa non li fermano.
        private const float FrontAngleMargin = 20f;
        // Seno massimo dell'inclinazione della camera seguita in Avvicinamento: si mette nella luce, non sopra la testa.
        private const float MaxLookPitch = 0.6f;
        // Discesa massima (m) del punto sotto il casco quando il sub guarda in basso: resta all'altezza del petto.
        private const float MaxLookDrop = 0.6f;

        private Creature creature;
        private CreatureManager manager;
        private Transform cachedTransform;
        private Vector3 home;
        private float leashRadius;

        private enum AttackPhase { Approach, Windup, Strike }

        private StealthAlert alert;
        private AttackPhase attackPhase;
        private Vector3 lastSeen;
        private float lastStimulusTime;
        private float attackStartTime;
        private float phaseStartTime;
        private float noAttackUntil;
        private bool fleeing;
        private float fleeEndTime;
        private Vector3 fleeTarget;
        private Vector3 approachTarget;
        private bool hasLastFreeApproach;
        private Vector3 lastFreeApproach;
        private bool missingCameraWarned;
        private bool leaving;
        private Vector3 leavePoint;
        private float leaveStartTime;
        private float orbitSign = 1f;
        private bool darting;
        private float dartSwitchTime;
        private Vector3 dartOffset;

        // Movimento del sub: ultimo campione e velocità misurata sul tempo reale fra due ragionamenti.
        private bool hasDiverSample;
        private Vector3 lastDiverPosition;
        private float lastDiverSampleTime;
        private float diverSpeed;
        private Vector3 diverVelocity;

        /// <summary>Livello d'allerta attuale.</summary>
        public StealthAlert Alert => alert;

        /// <summary>Vero durante carica e scatto (dopo <see cref="OnWindup"/>, fino al morso o al ritorno ad Approach).</summary>
        public bool IsCharging => alert == StealthAlert.Attack && attackPhase != AttackPhase.Approach;

        /// <summary>Vero se il sub è entro <paramref name="distance"/> metri (falso senza sub o prima di Begin).</summary>
        public bool IsPlayerWithin(float distance) =>
            manager != null && manager.HasPlayer && (manager.PlayerPosition - transform.position).sqrMagnitude <= distance * distance;

        /// <summary>Ultimo punto in cui ha visto una luce del sub (il punto indagato).</summary>
        public Vector3 LastSeenPoint => lastSeen;

        /// <summary>A ogni cambio di livello d'allerta.</summary>
        public event Action<StealthAlert> OnAlertChanged;

        /// <summary>
        /// Come <see cref="OnAlertChanged"/> ma statico, per chi non può iscriversi a creature in pool:
        /// (creatura, nuovo livello). Non si azzera da solo: chi si iscrive deve disiscriversi in OnDisable.
        /// </summary>
        public static event Action<CreatureStealth, StealthAlert> AnyAlertChanged;

        /// <summary>All'inizio della carica, subito prima dello scatto: il momento in cui il sub può ancora reagire.</summary>
        public event Action OnWindup;

        /// <summary>Quando lo scatto arriva sul casco e il morso conta (pesce sullo schermo).</summary>
        public event Action OnBite;

        /// <summary>Prepara il driver alla creatura appena uscita dal pool.</summary>
        internal void Begin(Creature owner, CreatureManager creatureManager, Vector3 homePosition, float leash)
        {
            creature = owner;
            manager = creatureManager;
            cachedTransform = transform;
            home = homePosition;
            leashRadius = leash;
            alert = StealthAlert.Neutral;
            attackPhase = AttackPhase.Approach;
            lastSeen = homePosition;
            lastStimulusTime = float.NegativeInfinity;
            attackStartTime = 0f;
            phaseStartTime = 0f;
            noAttackUntil = 0f;
            fleeing = false;
            fleeEndTime = 0f;
            hasLastFreeApproach = false;
            missingCameraWarned = false;
            leaving = false;
            orbitSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            hasDiverSample = false;
            diverSpeed = 0f;
            diverVelocity = Vector3.zero;
            darting = false;
            dartSwitchTime = 0f;
        }

        /// <summary>Un passo: percezione e scelte nei frame di ragionamento, guida del nuoto a ogni frame.</summary>
        internal void Step(float deltaTime, bool think)
        {
            if (creature == null || manager == null) return;
            float now = Time.time;
            if (think) Think(now);

            switch (alert)
            {
                case StealthAlert.Investigate:
                    creature.Guide(InvestigateTarget(), investigateSpeed, CreatureState.Stalk, 0f, lastSeen);
                    break;
                case StealthAlert.Attack:
                    StepAttack(now);
                    break;
                default:
                    if (fleeing)
                    {
                        if (now >= fleeEndTime)
                        {
                            fleeing = false;
                            lastSeen = manager.PlayerPosition + Vector3.up * helmetHeight;
                            StartLeaving(now);
                        }
                        else creature.Guide(fleeTarget, creature.Profile.fleeSpeed, CreatureState.Flee, 0f, null);
                        break;
                    }
                    if (!leaving) break;
                    Vector3 toLeave = leavePoint - cachedTransform.position;
                    toLeave.y = 0f;
                    if (toLeave.sqrMagnitude < LeaveArriveDistance * LeaveArriveDistance ||
                        now - leaveStartTime > LeaveMaxTime)
                    {
                        leaving = false;
                        creature.Release();
                    }
                    else creature.Guide(leavePoint, creature.Profile.cruiseSpeed, CreatureState.Wander, 0f, null);
                    break;
            }
        }

        private void Think(float now)
        {
            SampleDiver(now);
            if (fleeing) return;

            if (TrySeeLight(out Vector3 point))
            {
                lastSeen = point;
                lastStimulusTime = now;
                if (alert == StealthAlert.Neutral) SetAlert(StealthAlert.Investigate);
            }

            if (alert == StealthAlert.Investigate)
            {
                if (now >= noAttackUntil && DiverMovingInSight())
                {
                    SetAlert(StealthAlert.Attack);
                    attackPhase = AttackPhase.Approach;
                    phaseStartTime = now;
                    attackStartTime = now;
                    hasLastFreeApproach = false;
                }
                else if (now - lastStimulusTime > giveUpTime) StartLeaving(now);
            }
            else if (alert == StealthAlert.Attack)
            {
                float far = motionSightRange * 2f;
                if (!manager.HasPlayer ||
                    (manager.PlayerPosition - cachedTransform.position).sqrMagnitude > far * far)
                    StartLeaving(now);
                // Sub nel riparo: lo perde prima dello scatto e torna alla perdita d'interesse normale.
                else if (attackPhase != AttackPhase.Strike && IsPlayerSheltered())
                {
                    lastSeen = manager.PlayerPosition;
                    lastStimulusTime = now;
                    SetAlert(StealthAlert.Investigate);
                }
                // Finché vede il casco non rinuncia: il tempo conta solo da quando la roccia lo nasconde.
                else if (attackPhase == AttackPhase.Approach && SeesHelmet()) attackStartTime = now;
                else if (attackPhase == AttackPhase.Approach && now - attackStartTime > attackGiveUpTime)
                {
                    lastSeen = manager.PlayerPosition;
                    lastStimulusTime = now;
                    SetAlert(StealthAlert.Investigate);
                }
            }
        }

        private void StepAttack(float now)
        {
            Vector3 helmet = manager.PlayerPosition + Vector3.up * helmetHeight;
            Vector3 pos = cachedTransform.position;

            switch (attackPhase)
            {
                case AttackPhase.Approach:
                {
                    Vector3 toFish = pos - helmet;
                    toFish.y = 0f;
                    float horizDist = toFish.magnitude;
                    Vector3 toFishDir = horizDist > 0.01f ? toFish / horizDist : cachedTransform.forward;

                    Vector3 look = FlatLook(toFishDir);

                    approachTarget = FindApproachTarget(helmet, toFishDir, look, pos);
                    StepDart(now, pos);
                    creature.Guide(approachTarget + (darting ? dartOffset : Vector3.zero),
                        approachSpeed * (darting ? dartSpeedMultiplier : dartPauseSpeed), CreatureState.Stalk, 1f,
                        helmet, burst: darting);

                    Vector3 eye = Eye();
                    Vector3 toHelmet = helmet - eye;
                    float distToHelmet = toHelmet.magnitude;
                    if (Vector3.Angle(look, toFishDir) <= frontAngle &&
                        horizDist <= frontDistance + 1f &&
                        LineClear(eye, toHelmet, distToHelmet))
                    {
                        attackPhase = AttackPhase.Windup;
                        phaseStartTime = now;
                        attackStartTime = now;
                        OnWindup?.Invoke();
                    }
                    break;
                }
                case AttackPhase.Windup:
                {
                    // Mai da dietro: se il sub si gira durante la carica, torna a riportarsi davanti.
                    if (!InFrontOfPlayer(helmet, pos, frontAngle + FrontAngleMargin))
                    {
                        BackToApproach(now);
                        break;
                    }
                    Vector3 toHelmet = helmet - pos;
                    Vector3 step = toHelmet.sqrMagnitude > 0.001f ? toHelmet.normalized * 0.3f : cachedTransform.forward * 0.3f;
                    creature.Guide(pos + step, 0.3f, CreatureState.Stalk, 1f, helmet);
                    if (now - phaseStartTime >= windupTime)
                    {
                        attackPhase = AttackPhase.Strike;
                        phaseStartTime = now;
                    }
                    break;
                }
                case AttackPhase.Strike:
                {
                    if (!InFrontOfPlayer(helmet, pos, frontAngle + FrontAngleMargin))
                    {
                        BackToApproach(now);
                        break;
                    }
                    creature.Guide(helmet, strikeSpeed, CreatureState.Strike, 1f, helmet,
                        personalSpace: false, ignoreCeiling: true);
                    // Dal centro del corpo: la bocca è avanti di bodyRadius. Con il solo biteReach lo scatto che
                    // arriva di sbieco passava a 0.6 m dal casco senza mordere e gli girava attorno.
                    if (Vector3.Distance(pos, helmet) < creature.Profile.biteReach + creature.Profile.bodyRadius)
                    {
                        // Il morso conta solo se il pesce è sullo schermo; fuori è uno scatto mancato, non gli passa
                        // attraverso la testa.
                        if (OnScreen(pos))
                        {
                            creature.BiteDiverGuided();
                            OnBite?.Invoke();
                            StartFlee(now, biteCooldown);
                        }
                        else BackToApproach(now);
                    }
                    else if (now - phaseStartTime >= strikeMaxDuration) BackToApproach(now);
                    break;
                }
            }
        }

        /// <summary>
        /// Alterna scatti (veloci, con virata rapida e uno scarto laterale a caso) e pause brevi: l'avvicinamento
        /// diventa imprevedibile, la carica resta sempre uguale.
        /// </summary>
        private void StepDart(float now, Vector3 pos)
        {
            if (now < dartSwitchTime) return;
            darting = !darting;
            Vector2 range = darting ? dartDuration : dartPause;
            dartSwitchTime = now + UnityEngine.Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
            if (!darting) return;
            Vector3 toTarget = approachTarget - pos;
            toTarget.y = 0f;
            Vector3 side = toTarget.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, toTarget.normalized) : cachedTransform.right;
            dartOffset = side * UnityEngine.Random.Range(-dartJitter, dartJitter) +
                         Vector3.up * UnityEngine.Random.Range(-0.5f, 0.5f) * dartJitter * 0.4f;
            // Lo scarto non deve portarlo dentro la roccia.
            if (Physics.Linecast(approachTarget, approachTarget + dartOffset, manager.ObstacleMask, QueryTriggerInteraction.Ignore))
                dartOffset = Vector3.zero;
        }

        private bool SeesHelmet()
        {
            Vector3 eye = Eye();
            Vector3 toHelmet = manager.PlayerPosition + Vector3.up * helmetHeight - eye;
            return LineClear(eye, toHelmet, toHelmet.magnitude);
        }

        private void BackToApproach(float now)
        {
            attackPhase = AttackPhase.Approach;
            phaseStartTime = now;
            attackStartTime = now;
        }

        /// <summary>Direzione orizzontale in cui guarda la camera del sub; senza camera la direzione sub→pesce.</summary>
        private Vector3 FlatLook(Vector3 toFishDir)
        {
            if (manager.ViewCamera == null)
            {
                if (!missingCameraWarned)
                {
                    missingCameraWarned = true;
                    Debug.LogWarning("[CreatureStealth] ViewCamera mancante su CreatureManager: uso direzione sub->pesce.", this);
                }
                return toFishDir;
            }
            Vector3 look = manager.ViewCamera.transform.forward;
            look.y = 0f;
            return look.sqrMagnitude > 0.001f ? look.normalized : toFishDir;
        }

        /// <summary>Il pesce sta entro <paramref name="angle"/> gradi dalla direzione in cui guarda il sub (in pianta).</summary>
        private bool InFrontOfPlayer(Vector3 helmet, Vector3 pos, float angle)
        {
            Vector3 toFish = pos - helmet;
            toFish.y = 0f;
            if (toFish.sqrMagnitude < 0.0001f) return true;
            toFish.Normalize();
            return Vector3.Angle(FlatLook(toFish), toFish) <= angle;
        }

        /// <summary>Il pesce è davanti alla camera e dentro i bordi laterali dello schermo; senza camera vale sempre.</summary>
        private bool OnScreen(Vector3 pos)
        {
            if (manager.ViewCamera == null) return true;
            Vector3 viewport = manager.ViewCamera.WorldToViewportPoint(pos);
            return viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f;
        }

        private Vector3 FindApproachTarget(Vector3 helmet, Vector3 toFishDir, Vector3 look, Vector3 currentPos)
        {
            float delta = Vector3.SignedAngle(toFishDir, look, Vector3.up);
            float step = Mathf.Abs(delta) > 150f ? orbitSign * 60f : Mathf.Clamp(delta, -60f, 60f);
            Vector3 desiredDir = Quaternion.AngleAxis(step, Vector3.up) * toFishDir;
            // Segue la torcia anche in alto e in basso: si mette nel fascio, davanti al visore.
            // In basso al massimo MaxLookDrop: guardando a terra il punto finirebbe sotto i piedi.
            float lift = manager.ViewCamera != null
                ? Mathf.Clamp(manager.ViewCamera.transform.forward.y * frontDistance, -MaxLookDrop, MaxLookPitch * frontDistance)
                : 0f;
            Vector3 candidate = helmet + desiredDir * frontDistance + Vector3.up * lift;
            if (!Physics.Linecast(helmet, candidate, manager.ObstacleMask, QueryTriggerInteraction.Ignore))
            {
                lastFreeApproach = candidate;
                hasLastFreeApproach = true;
                return candidate;
            }

            float[] distScales = { 1f, 0.75f, 0.5f };
            float[] angleOffsets = { 20f, -20f, 40f, -40f };
            foreach (float scale in distScales)
            {
                float d = frontDistance * scale;
                foreach (float angle in angleOffsets)
                {
                    Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * look;
                    Vector3 alt = helmet + dir * d;
                    if (!Physics.Linecast(helmet, alt, manager.ObstacleMask, QueryTriggerInteraction.Ignore))
                    {
                        lastFreeApproach = alt;
                        hasLastFreeApproach = true;
                        return alt;
                    }
                }
            }

            return hasLastFreeApproach ? lastFreeApproach : currentPos;
        }

        private void StartFlee(float now, float cooldown)
        {
            SetAlert(StealthAlert.Neutral);
            noAttackUntil = now + cooldown;
            fleeing = true;
            fleeEndTime = now + fleeDuration;
            Vector3 helmet = manager.PlayerPosition + Vector3.up * helmetHeight;
            Vector3 away = cachedTransform.position - helmet;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -cachedTransform.forward;
            away.y = 0f;
            away.Normalize();
            // Lontano dal casco; se in quella direzione c'è roccia entro la fuga, la prima direzione libera più vicina
            // (l'evitamento lo farebbe girare e tornare verso il sub).
            fleeTarget = helmet + away * FleeDistance;
            Vector3 from = cachedTransform.position;
            foreach (float angle in FleeAngles)
            {
                Vector3 candidate = helmet + Quaternion.AngleAxis(angle, Vector3.up) * away * FleeDistance;
                if (Physics.Linecast(from, candidate, manager.ObstacleMask, QueryTriggerInteraction.Ignore)) continue;
                fleeTarget = candidate;
                break;
            }
        }

        private void SetAlert(StealthAlert next)
        {
            if (next == alert) return;
            alert = next;
            leaving = false;
            OnAlertChanged?.Invoke(next);
            AnyAlertChanged?.Invoke(this, next);
        }

        /// <summary>
        /// La luce del sub più vicina che vede: sorgente nel cono, entro la portata dello stimolo (tagliata a
        /// <c>maxSightRange</c>) e con la linea di vista libera. Il rumore non conta.
        /// </summary>
        private bool TrySeeLight(out Vector3 point)
        {
            point = default;
            if (IsPlayerSheltered()) return false;
            var stimuli = manager.Stimuli;
            CreatureProfile profile = creature.Profile;
            Vector3 eye = Eye();
            Vector3 forward = ViewAxis(eye);
            float minCos = Mathf.Cos(viewHalfAngle * Mathf.Deg2Rad);
            float best = float.PositiveInfinity;
            for (int i = 0; i < stimuli.Count; i++)
            {
                CreatureStimulus stimulus = stimuli[i];
                if (!stimulus.FromPlayer || !stimulus.IsLight) continue;
                if (stimulus.OnlySpecies != null && !ReferenceEquals(stimulus.OnlySpecies, profile)) continue;
                Vector3 toSource = stimulus.Position - eye;
                float distance = toSource.magnitude;
                float reach = Mathf.Min(stimulus.Radius * profile.lightSensitivity, maxSightRange);
                if (distance > reach || distance >= best) continue;
                if (!InView(forward, toSource, distance, minCos) || !LineClear(eye, toSource, distance)) continue;
                best = distance;
                point = stimulus.Position;
            }
            return best < float.PositiveInfinity;
        }

        /// <summary>True se il corpo del sub è nel cono, entro <c>motionSightRange</c>, a vista e si muove.</summary>
        private bool DiverMovingInSight()
        {
            if (!manager.HasPlayer || diverSpeed <= motionThreshold || IsPlayerSheltered()) return false;
            // Si allontana da lui: lo lascia andare (la luce fuori portata gli farà perdere interesse).
            Vector3 fromFish = manager.PlayerPosition - cachedTransform.position;
            fromFish.y = 0f;
            Vector3 flatVelocity = new Vector3(diverVelocity.x, 0f, diverVelocity.z);
            if (flatVelocity.sqrMagnitude > 1e-4f && fromFish.sqrMagnitude > 1e-4f &&
                Vector3.Angle(flatVelocity, fromFish) <= awayAngle) return false;
            Vector3 eye = Eye();
            Vector3 toTorso = manager.PlayerPosition + Vector3.up * TorsoHeight - eye;
            float distance = toTorso.magnitude;
            return distance <= motionSightRange &&
                   InView(ViewAxis(eye), toTorso, distance, Mathf.Cos(viewHalfAngle * Mathf.Deg2Rad)) &&
                   LineClear(eye, toTorso, distance);
        }

        private bool IsPlayerSheltered() => manager.HasPlayer && ShelterVolume.IsSheltered(manager.PlayerPosition);

        // Posizione dei piedi del sub, non la camera: girare la camera non è movimento. Tempo reale fra due
        // ragionamenti, così il LOD (un ragionamento ogni 4 o 16 frame) non inventa movimento.
        private void SampleDiver(float now)
        {
            if (!manager.HasPlayer)
            {
                hasDiverSample = false;
                diverSpeed = 0f;
                diverVelocity = Vector3.zero;
                return;
            }
            Vector3 position = manager.PlayerPosition;
            diverVelocity = hasDiverSample && now > lastDiverSampleTime
                ? (position - lastDiverPosition) / (now - lastDiverSampleTime)
                : Vector3.zero;
            diverSpeed = diverVelocity.magnitude;
            lastDiverPosition = position;
            lastDiverSampleTime = now;
            hasDiverSample = true;
        }

        /// <summary>
        /// Perde interesse: torna Neutrale e nuota verso un punto a <c>leaveDistance</c> dal punto indagato, verso
        /// casa (oltre casa se il punto le è vicino), dentro il guinzaglio del nido.
        /// </summary>
        private void StartLeaving(float now)
        {
            SetAlert(StealthAlert.Neutral);
            Vector3 direction = home - lastSeen;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1f)
            {
                Vector2 random = UnityEngine.Random.insideUnitCircle.normalized;
                direction = new Vector3(random.x, 0f, random.y);
            }
            direction.Normalize();
            Vector3 point = lastSeen + direction * leaveDistance;
            Vector3 fromHome = point - home;
            fromHome.y = 0f;
            if (fromHome.magnitude > leashRadius) point = home + fromHome.normalized * (leashRadius * 0.8f);
            point.y = home.y;
            leavePoint = point;
            leaving = true;
            leaveStartTime = now;
        }

        /// <summary>
        /// Punto verso cui nuotare in Indaga: lontano, il punto a <c>inspectDistance</c> dal punto indagato sulla sua
        /// strada; vicino, un passo del giro attorno al punto.
        /// </summary>
        private Vector3 InvestigateTarget()
        {
            Vector3 away = cachedTransform.position - lastSeen;
            away.y = 0f;
            float distance = away.magnitude;
            Vector3 direction = distance > 0.01f ? away / distance : -cachedTransform.forward;
            if (distance <= inspectDistance + 1f)
                direction = Quaternion.AngleAxis(orbitSign * OrbitStep, Vector3.up) * direction;
            return lastSeen + direction * inspectDistance + Vector3.up * InspectLift;
        }

        // Asse del cono visivo: il muso, ma in Indaga gli occhi seguono il punto indagato mentre il corpo ci gira
        // attorno di traverso; col muso la lampada uscirebbe dal cono a ogni giro e perderebbe interesse.
        private Vector3 ViewAxis(Vector3 eye)
        {
            if (alert != StealthAlert.Investigate) return cachedTransform.forward;
            Vector3 toPoint = lastSeen - eye;
            return toPoint.sqrMagnitude > 0.01f ? toPoint.normalized : cachedTransform.forward;
        }

        private Vector3 Eye() =>cachedTransform.position + cachedTransform.forward * creature.Profile.bodyRadius;

        private static bool InView(Vector3 forward, Vector3 toTarget, float distance, float minCos) =>
            distance < 1e-3f || Vector3.Dot(forward, toTarget) / distance >= minCos;

        private bool LineClear(Vector3 eye, Vector3 toTarget, float distance) =>
            distance <= SightRayMargin || !Physics.Raycast(eye, toTarget / distance, distance - SightRayMargin,
                manager.ObstacleMask, QueryTriggerInteraction.Ignore);

        private void OnDrawGizmosSelected()
        {
            Transform t = transform;
            if (alert == StealthAlert.Attack)
            {
                Gizmos.color = attackPhase == AttackPhase.Windup ? Color.yellow
                    : attackPhase == AttackPhase.Strike ? Color.magenta : Color.red;
            }
            else
            {
                Gizmos.color = alert == StealthAlert.Investigate ? new Color(1f, 0.65f, 0f) : new Color(0.2f, 0.5f, 1f);
            }
            Vector3 origin = t.position;
            foreach (Vector3 axis in new[] { t.up, -t.up, t.right, -t.right })
            {
                Vector3 edge = Quaternion.AngleAxis(viewHalfAngle, Vector3.Cross(t.forward, axis)) * t.forward;
                Gizmos.DrawLine(origin, origin + edge * motionSightRange);
            }
            if (!Application.isPlaying) return;
            if (alert == StealthAlert.Attack && attackPhase == AttackPhase.Approach)
            {
                Gizmos.DrawWireSphere(approachTarget, 0.35f);
                Gizmos.DrawLine(origin, approachTarget);
            }
            else if (alert != StealthAlert.Neutral)
            {
                Gizmos.DrawWireSphere(lastSeen, 0.4f);
                Gizmos.DrawLine(origin, lastSeen);
            }
            else if (leaving)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(leavePoint, 0.6f);
                Gizmos.DrawLine(origin, leavePoint);
            }
        }
    }
}
