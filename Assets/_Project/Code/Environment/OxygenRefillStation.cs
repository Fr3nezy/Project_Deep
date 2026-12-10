using UnityEngine;
using UnityEngine.Events;
using Deeploration.Player;
using Deeploration.Quests;

namespace Deeploration.Environment
{
    [RequireComponent(typeof(Collider))]
    public class OxygenRefillStation : MonoBehaviour
    {
        [Header("Parametri Ricarica")]
        [SerializeField] private float refillRatePerSecond = 10f; // Litri o % al secondo
        [SerializeField] private string questObjectiveId = "o2_beacon";

        [Header("Alimentazione")]
        [Tooltip("Spenta, la stazione non ricarica finché qualcuno non chiama PowerOn (per esempio una cella inserita).")]
        [SerializeField] private bool startsPowered = true;
        public UnityEvent onPowered = new UnityEvent();
        [Tooltip("Ogni volta che il diver si aggancia alla stazione accesa (inizio ricarica).")]
        public UnityEvent onDocked = new UnityEvent();

        [Header("Checkpoint")]
        [Tooltip("Punto di respawn registrato su DiverRespawn quando il diver entra a stazione accesa. Vuoto = questo transform.")]
        [SerializeField] private Transform respawnPoint;

        [Header("Feedback Visivo")]
        [SerializeField] private Light stationBeaconLight;
        [SerializeField] private Color standbyColor = new Color(1f, 0.8f, 0.3f);
        [SerializeField] private Color activeColor = new Color(0.2f, 1f, 0.6f);
        [Tooltip("Lente del beacon: emissione col colore della luce, spenta senza corrente. Opzionale.")]
        [SerializeField] private Renderer beaconLens;
        [Tooltip("Moltiplicatore HDR dell'emissione della lente.")]
        [SerializeField, Min(0f)] private float lensIntensity = 4f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock lensBlock;

        private bool hasNotifiedQuest;
        private bool isPowered;
        private OxygenSystem playerOxygen;

        public bool IsPowered => isPowered;
        /// <summary>Vero mentre il diver è nel trigger con la stazione accesa (in ricarica).</summary>
        public bool IsDocked => isPowered && playerOxygen != null;
        /// <summary>Ossigeno del diver nel trigger, o null.</summary>
        public OxygenSystem DockedOxygen => playerOxygen;

        private void Awake()
        {
            isPowered = startsPowered;
            if (respawnPoint == null) respawnPoint = transform;
            if (stationBeaconLight != null)
            {
                stationBeaconLight.color = standbyColor;
                stationBeaconLight.enabled = isPowered;
            }
            SetLens(isPowered ? standbyColor : Color.black);
        }

        private void SetLens(Color color)
        {
            if (beaconLens == null) return;
            lensBlock ??= new MaterialPropertyBlock();
            beaconLens.GetPropertyBlock(lensBlock);
            lensBlock.SetColor(EmissionColorId, color * lensIntensity);
            beaconLens.SetPropertyBlock(lensBlock);
        }

        /// <summary>Accende la stazione; se il diver è già dentro, inizia subito a ricaricare.</summary>
        public void PowerOn()
        {
            if (isPowered) return;
            isPowered = true;
            if (stationBeaconLight != null) stationBeaconLight.enabled = true;
            SetLens(standbyColor);
            onPowered?.Invoke();
            if (playerOxygen != null) Dock(playerOxygen);
        }

        /// <summary>Spegne la stazione (cella sfilata): smette di ricaricare. Il checkpoint già preso resta.</summary>
        public void PowerOff()
        {
            if (!isPowered) return;
            isPowered = false;
            if (stationBeaconLight != null)
            {
                stationBeaconLight.color = standbyColor;
                stationBeaconLight.enabled = false;
            }
            SetLens(Color.black);
        }

        private void OnTriggerEnter(Collider other)
        {
            OxygenSystem oxy = other.GetComponentInParent<OxygenSystem>() ?? other.GetComponent<OxygenSystem>();
            if (oxy == null) return;

            playerOxygen = oxy;
            if (isPowered) Dock(oxy);
        }

        private void Dock(OxygenSystem oxy)
        {
            if (!hasNotifiedQuest && !string.IsNullOrEmpty(questObjectiveId) && QuestManager.Instance != null)
            {
                hasNotifiedQuest = true;
                QuestManager.Instance.AdvanceObjective(questObjectiveId, 1);
            }

            DiverRespawn respawn = oxy.GetComponent<DiverRespawn>();
            if (respawn != null) respawn.SetCheckpoint(respawnPoint);

            // Agganciarsi a una stazione accesa ripara anche il vetro del casco.
            // shortcut: il casco sta sotto MainCamera, fuori dal PlayerCapsule; un solo diver in scena. Con più diver, riferimento esplicito.
            HelmetDamage helmet = FindAnyObjectByType<HelmetDamage>();
            if (helmet != null) helmet.ResetDamage();

            if (stationBeaconLight != null)
                stationBeaconLight.color = activeColor;
            SetLens(activeColor);
            onDocked?.Invoke();
        }

        private void OnTriggerStay(Collider other)
        {
            if (isPowered && playerOxygen != null)
            {
                playerOxygen.Refill(Time.deltaTime);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            OxygenSystem oxy = other.GetComponentInParent<OxygenSystem>() ?? other.GetComponent<OxygenSystem>();
            if (oxy == playerOxygen)
            {
                playerOxygen = null;
                if (stationBeaconLight != null)
                    stationBeaconLight.color = standbyColor;
                if (isPowered) SetLens(standbyColor);
            }
        }
    }
}
