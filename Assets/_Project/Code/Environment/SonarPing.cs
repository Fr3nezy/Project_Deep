using Deeploration.Creatures;
using Deeploration.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Deeploration.Environment
{
    /// <summary>
    /// Ping del sonar attivo della Vedetta (Z3): ogni <see cref="period"/> secondi copre il rumore del sub entro
    /// <see cref="coverRadius"/> per <see cref="coverDuration"/> secondi (<see cref="CreatureManager.MaskPlayerNoise"/>).
    /// A vista parte un'onda dalla sorgente (sfera additiva che si allarga e svanisce) e, se assegnato, un campo di forza
    /// spinge la neve marina al passaggio del fronte. Quando il fronte arriva al diver, se la linea dalla sorgente alla
    /// sua testa è libera l'onda lo stordisce (<see cref="SonarStun"/>, mai letale); dietro una roccia o nell'ombra della
    /// cabina (colonna di <see cref="shadowRadius"/> m sotto la sorgente: pozzo, base e cabina della torre) è al riparo. <see cref="StopPinging"/> lo spegne per sempre (leva del relè).
    /// Una spia rossa sulla cabina si carica fino al ping, così il giocatore lo vede arrivare.
    /// </summary>
    public sealed class SonarPing : MonoBehaviour
    {
        [Tooltip("Manager delle creature. Vuoto = il primo in scena.")]
        [SerializeField] private CreatureManager creatures;

        [Tooltip("Secondi fra due ping.")]
        [SerializeField, Min(1f)] private float period = 12f;

        [Tooltip("Secondi dal via del gioco al primo ping.")]
        [SerializeField, Min(0f)] private float firstDelay = 4f;

        [Tooltip("Secondi per cui il ping copre il rumore del sub.")]
        [SerializeField, Min(0f)] private float coverDuration = 2.5f;

        [Tooltip("Raggio (m) della copertura attorno alla sorgente: deve prendere tutta la zona.")]
        [SerializeField, Min(0f)] private float coverRadius = 90f;

        [Header("Onda visibile")]
        [Tooltip("Sfera con materiale additivo (CherenkovGlow): scalata da 0 al raggio dell'onda. Vuoto = niente onda.")]
        [SerializeField] private Renderer wave;

        [Tooltip("Raggio finale (m) dell'onda visibile.")]
        [SerializeField, Min(0.1f)] private float waveRadius = 60f;

        [Tooltip("Secondi per cui l'onda si allarga fino al raggio finale.")]
        [SerializeField, Min(0.1f)] private float waveDuration = 2.5f;

        [Tooltip("Intensità del materiale dell'onda (_Intensity) al via; scende a 0 alla fine.")]
        [SerializeField, Min(0f)] private float waveIntensity = 1.5f;

        [Tooltip("Campo di forza che segue il fronte dell'onda e spinge la neve marina (il sistema deve avere External Forces). Vuoto = niente.")]
        [SerializeField] private ParticleSystemForceField snowPush;

        [Tooltip("Spinta del campo di forza al via (negativa = verso l'esterno).")]
        [SerializeField] private float snowPushStrength = -6f;

        [Header("Scansione a schermo (SonarScanFeature sul renderer)")]
        [Tooltip("Colore della scansione; alpha = intensità al via (scende a 0 alla fine dell'onda). Alpha 0 = niente scansione.")]
        [SerializeField, ColorUsage(true, true)] private Color scanColor = new Color(0.11f, 0.01f, 0.023f, 6f); // cabernet (lineare); alpha = intensità del bordo

        [Tooltip("Spessore (m) del bordo d'attacco netto.")]
        [SerializeField, Min(0.01f)] private float scanEdge = 0.6f;

        [Tooltip("Lunghezza (m) della coda che sfuma dietro il fronte.")]
        [SerializeField, Min(0.1f)] private float scanTail = 12f;

        [Tooltip("Oltre questa distanza (m) dalla camera la scansione svanisce.")]
        [SerializeField, Min(1f)] private float scanMaxDistance = 90f;

        [Tooltip("Passo (m) della griglia in coordinate mondo.")]
        [SerializeField, Min(0.05f)] private float gridSize = 1.5f;

        [Tooltip("Spessore delle linee della griglia (frazione del passo).")]
        [SerializeField, Range(0f, 0.5f)] private float gridLine = 0.03f;

        [Tooltip("Quantità della griglia nella coda (0 = niente griglia).")]
        [SerializeField, Min(0f)] private float gridAmount = 0.35f;

        [Tooltip("Quantità del riempimento pieno nella coda.")]
        [SerializeField, Min(0f)] private float tailFill = 0.15f;

        [Header("Onda di pressione")]
        [Tooltip("Stordimento del diver. Vuoto = il primo in scena; senza, l'onda non colpisce.")]
        [SerializeField] private SonarStun stun;

        [Tooltip("Layer che fanno da riparo fra la sorgente e la testa del diver (rocce, torre).")]
        [SerializeField] private LayerMask shelterMask = ~0;

        [Tooltip("Collider della torre che non fanno da riparo fuori dall'ombra (il tetto della cabina coprirebbe tutta la dolina).")]
        [SerializeField] private Collider[] notShelter;

        [Tooltip("Raggio orizzontale (m) dell'ombra sotto la sorgente: dentro e almeno shadowDepth più in basso, al riparo.")]
        [SerializeField, Min(0f)] private float shadowRadius = 7f;

        [Tooltip("Metri sotto la sorgente da cui comincia l'ombra.")]
        [SerializeField, Min(0f)] private float shadowDepth = 3f;

        [Tooltip("Altezza (m) della testa sopra i piedi del diver, punto che l'onda deve vedere.")]
        [SerializeField, Min(0f)] private float headHeight = 1.6f;

        [Tooltip("Forza del colpo al bordo dell'onda (al centro vale 1).")]
        [SerializeField, Range(0f, 1f)] private float edgeForce = 0.35f;

        [Header("Spia del ping")]
        [Tooltip("Lampade della spia (materiale Landmark, emissione via _EmissionColor). Vuoto = niente.")]
        [SerializeField] private Renderer[] warningLamps;

        [Tooltip("Luce della spia. Vuoto = niente.")]
        [SerializeField] private Light warningLight;

        [Tooltip("Emissione della lampada a carica piena (HDR).")]
        [SerializeField, ColorUsage(false, true)] private Color warningColor = new Color(6f, 0.25f, 0.15f);

        [Tooltip("Intensità della luce a carica piena.")]
        [SerializeField, Min(0f)] private float warningLightIntensity = 8f;

        [Tooltip("Esponente della carica: >1 resta bassa a lungo e sale in fretta verso il ping.")]
        [SerializeField, Min(0.1f)] private float warningCurve = 2.5f;

        [Tooltip("Secondi in cui la spia si spegne dopo il ping.")]
        [SerializeField, Min(0.01f)] private float warningRelease = 0.6f;

        [Tooltip("Suono del ping (registrazione), 3D sulla sorgente. Vuoto = muto.")]
        [SerializeField] private AudioSource pingAudio;

        public UnityEvent onPing = new UnityEvent();

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int ScanColorId = Shader.PropertyToID("_SonarColor");
        private static readonly int ScanCenterId = Shader.PropertyToID("_SonarCenter");
        private static readonly int ScanShapeId = Shader.PropertyToID("_SonarShape");
        private static readonly int ScanGridId = Shader.PropertyToID("_SonarGrid");
        private MaterialPropertyBlock block;
        private float nextPing;
        private float waveStart = float.NegativeInfinity;
        private bool diverReached;
        private readonly RaycastHit[] shelterHits = new RaycastHit[16];

        /// <summary>False dopo <see cref="StopPinging"/>.</summary>
        public bool Pinging { get; private set; } = true;

        /// <summary>Istante dell'ultimo ping; -infinito se nessuno.</summary>
        public float LastPingTime { get; private set; } = float.NegativeInfinity;

        /// <summary>True durante la finestra di copertura dell'ultimo ping.</summary>
        public bool Covering => Time.time - LastPingTime < coverDuration;
        public float CoverProgress => coverDuration > 0f ? Mathf.Clamp01((Time.time - LastPingTime) / coverDuration) : 1f;

        /// <summary>Secondi al prossimo ping (infinito se spento).</summary>
        public float TimeToNextPing => Pinging ? Mathf.Max(0f, nextPing - Time.time) : float.PositiveInfinity;

        /// <summary>Esito dell'ultimo passaggio del fronte sul diver: true se era al riparo.</summary>
        public bool LastPassSheltered { get; private set; }

        private void Awake()
        {
            if (creatures == null) creatures = FindAnyObjectByType<CreatureManager>();
            if (stun == null) stun = FindAnyObjectByType<SonarStun>();
            block = new MaterialPropertyBlock();
            ShowWave(-1f);
            ShowWarning(0f);
        }

        private void OnEnable() => nextPing = Time.time + firstDelay;

        private void OnDisable() => Shader.SetGlobalVector(ScanColorId, Vector4.zero);

        private void Update()
        {
            float now = Time.time;
            if (Pinging && now >= nextPing) Ping();
            if (now - waveStart <= waveDuration)
            {
                float t = (now - waveStart) / waveDuration;
                ShowWave(t);
                CheckDiver(waveRadius * t);
            }
            else if (waveStart > float.NegativeInfinity) { ShowWave(-1f); waveStart = float.NegativeInfinity; }
            ShowWarning(WarningLevel(now));
        }

        // Carica della spia: sale da 0 a 1 fino al ping, poi si spegne in warningRelease secondi; 0 da spento.
        private float WarningLevel(float now)
        {
            if (!Pinging) return 0f;
            float release = 1f - (now - LastPingTime) / warningRelease;
            float charge = Mathf.Pow(Mathf.Clamp01(1f - (nextPing - now) / period), warningCurve);
            return Mathf.Max(charge, release);
        }

        private void ShowWarning(float v)
        {
            if (warningLamps != null)
                foreach (var lamp in warningLamps)
                {
                    if (lamp == null) continue;
                    lamp.GetPropertyBlock(block);
                    block.SetColor(EmissionId, warningColor * v);
                    lamp.SetPropertyBlock(block);
                }
            if (warningLight != null)
            {
                warningLight.intensity = warningLightIntensity * v;
                warningLight.enabled = v > 0.001f;
            }
        }

        /// <summary>Fa un ping subito e riparte il conto (anche da prove e trigger).</summary>
        public void Ping()
        {
            float now = Time.time;
            nextPing = now + period;
            LastPingTime = now;
            waveStart = now;
            diverReached = false;
            if (creatures != null && coverDuration > 0f) creatures.MaskPlayerNoise(transform.position, coverRadius, coverDuration);
            if (pingAudio != null) pingAudio.Play();
            onPing?.Invoke();
        }

        /// <summary>Spegne il ping per sempre: niente più copertura (leva del relè).</summary>
        public void StopPinging() => Pinging = false;

        // Il fronte arriva al diver una volta per ping: riparato se qualcosa sta fra la sorgente e la sua testa.
        private void CheckDiver(float front)
        {
            if (diverReached || stun == null) return;
            Vector3 head = stun.transform.position + Vector3.up * headHeight;
            float distance = Vector3.Distance(transform.position, head);
            if (distance > front) return;
            diverReached = true;
            LastPassSheltered = IsSheltered(head, distance);
            if (!LastPassSheltered) stun.Hit(Mathf.Lerp(1f, edgeForce, distance / waveRadius));
        }

        /// <summary>True se fra la sorgente e <paramref name="point"/> c'è un collider solido che non è del diver.</summary>
        public bool IsSheltered(Vector3 point) => IsSheltered(point, Vector3.Distance(transform.position, point));

        private bool IsSheltered(Vector3 point, float distance)
        {
            Vector3 flat = point - transform.position;
            if (-flat.y >= shadowDepth && new Vector2(flat.x, flat.z).sqrMagnitude <= shadowRadius * shadowRadius) return true;
            Vector3 dir = (point - transform.position) / Mathf.Max(distance, 0.001f);
            int n = Physics.RaycastNonAlloc(transform.position, dir, shelterHits, distance, shelterMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (stun != null && shelterHits[i].transform.IsChildOf(stun.transform)) continue;
                if (notShelter != null && System.Array.IndexOf(notShelter, shelterHits[i].collider) >= 0) continue;
                return true;
            }
            return false;
        }

        // t in [0,1] mentre l'onda corre; t < 0 la nasconde.
        private void ShowWave(float t)
        {
            bool on = t >= 0f;
            // Globali per SonarScanFeature: alpha 0 spegne il pass.
            Color c = scanColor;
            c.a = on ? scanColor.a * (1f - t) : 0f;
            Shader.SetGlobalVector(ScanColorId, c);
            if (on)
            {
                Vector3 p = transform.position;
                Shader.SetGlobalVector(ScanCenterId, new Vector4(p.x, p.y, p.z, waveRadius * t));
                Shader.SetGlobalVector(ScanShapeId, new Vector4(scanTail, scanEdge, scanMaxDistance, 0f));
                Shader.SetGlobalVector(ScanGridId, new Vector4(gridSize, gridLine, gridAmount, tailFill));
            }
            if (wave != null)
            {
                wave.enabled = on;
                if (on)
                {
                    wave.transform.position = transform.position;
                    wave.transform.localScale = Vector3.one * (2f * waveRadius * t);
                    wave.GetPropertyBlock(block);
                    block.SetFloat(IntensityId, waveIntensity * (1f - t));
                    wave.SetPropertyBlock(block);
                }
            }
            if (snowPush != null)
            {
                snowPush.enabled = on;
                if (on)
                {
                    snowPush.transform.position = transform.position;
                    float r = waveRadius * t;
                    snowPush.endRange = r + 1.5f;
                    snowPush.startRange = Mathf.Max(0f, r - 1.5f);
                    snowPush.gravity = snowPushStrength * (1f - t);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, coverRadius);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.6f);
            Gizmos.DrawWireCube(transform.position + Vector3.down * (shadowDepth + 15f), new Vector3(2f * shadowRadius, 30f, 2f * shadowRadius));
        }
    }
}
