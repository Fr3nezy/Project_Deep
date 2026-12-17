using System.Collections;
using Deeploration.HelmMenu;
using Deeploration.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Deeploration.Prologue
{
    /// <summary>
    /// Regia della discesa in SCN_Intro. La Timeline anima i campi di «Regia»; qui diventano movimento.
    /// Capsula e diver non si spostano mai: a muoversi e a inclinarsi è l'esterno visto dall'oblò.
    /// Tutto deriva dalla profondità, quindi pausa, salto e spostamenti sulla Timeline restano coerenti.
    /// </summary>
    // Dopo DiverController (0), che riscrive la posa della testa a ogni frame, e prima di CinemachineBrain (100).
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(PlayableDirector))]
    public sealed class IntroDescent : MonoBehaviour
    {
        [Header("Regia (animati dalla Timeline)")]
        [Tooltip("Metri. La velocità di neve e cavo è la sua pendenza.")]
        [SerializeField] private float depth;
        [Tooltip("Inclinazione laterale della capsula, gradi.")]
        [SerializeField] private float roll;
        [Tooltip("Muso verso il basso, gradi.")]
        [SerializeField] private float nose;
        [Tooltip("Scarto laterale della capsula, metri.")]
        [SerializeField] private float sway;
        [SerializeField] private float shake;
        [SerializeField] private float cabinLight = 1f;
        [SerializeField] private float emergencyLight;
        [Tooltip("Luce dall'alto: 1 in superficie, 0 al buio.")]
        [SerializeField] private float daylight = 1f;
        [Tooltip("Cavi integri: tre principali e uno di sicurezza.")]
        [SerializeField] private float cables = 4f;
        [SerializeField] private float black;
        [Tooltip("Contatto sul radar di BATHY: distanza in unità del radar (0 = nessuno, oltre 88 fuori dal riquadro).")]
        [SerializeField] private float contactRange;
        [Tooltip("Rilevamento del contatto, gradi in senso orario dall'alto.")]
        [SerializeField] private float contactBearing;

        [Header("Vista dal sedile")]
        [SerializeField] private DiverController diver;
        [SerializeField] private float restPitch = -17f;
        [Tooltip("Gradi a destra e a sinistra del sedile.")]
        [SerializeField, Min(0f)] private float yawLimit = 20f;
        [Tooltip("Limiti verticali: negativo = in alto.")]
        [SerializeField] private Vector2 pitchLimits = new(-22f, -6f);
        [SerializeField, Min(0f)] private float shakePosition = 0.02f;
        [SerializeField, Min(0f)] private float shakeRotation = 1.6f;
        [SerializeField, Min(0f)] private float shakeFrequency = 14f;

        [Header("Abitacolo")]
        [SerializeField] private BathyScreen screen;
        [SerializeField] private Light cabin;
        [SerializeField] private Light emergency;
        [Tooltip("Cartellino appeso: resta a piombo mentre la capsula si inclina.")]
        [SerializeField] private Transform hangingTag;

        [Header("Esterno")]
        [SerializeField] private DescentSnow snow;
        [Tooltip("Pivot inclinato al contrario della capsula: cavo guida, cavo tranciato e fondale.")]
        [SerializeField] private Transform exterior;
        [Tooltip("Segnali del cavo guida (lampada e quota), riusati in ciclo.")]
        [SerializeField] private TMP_Text[] markers = new TMP_Text[0];
        [SerializeField, Min(1f)] private float markerSpacing = 10f;
        [SerializeField] private Transform severedCable;
        [SerializeField] private float severedCableDepth = 1420f;
        [SerializeField] private Transform seabed;
        [SerializeField] private float seabedDepth = 2000f;
        [SerializeField] private Light surfaceLight;
        [SerializeField] private Camera view;
        [SerializeField] private Color surfaceWater = new(0.03f, 0.2f, 0.32f);
        [SerializeField] private Color deepWater = new(0.001f, 0.003f, 0.006f);

        [Header("Uscita")]
        [SerializeField] private CanvasGroup blackout;
        [SerializeField, Min(0.1f)] private float skipSeconds = 1.5f;
        [Tooltip("Per quanto resta il comando di salto dopo l'ultimo tasto.")]
        [SerializeField, Min(0f)] private float skipPromptSeconds = 3f;
        [SerializeField] private string nextScene = "SCN_Gameplay";

        private static bool arrived;

        private PlayableDirector director;
        private float cabinIntensity, emergencyIntensity, surfaceIntensity;
        private float lastDepth, lastSway, skipHeld, promptLeft;
        private bool leaving;

        /// <summary>Discesa in corso e ancora visibile: la pausa è permessa anche a tuta spenta.</summary>
        public bool IsPlaying => !leaving && black < 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => arrived = false;

        /// <summary>Vero una volta sola, nella scena caricata dall'intro: HelmetMenu salta il menu e parte il risveglio.</summary>
        public static bool ConsumeArrival()
        {
            bool value = arrived;
            arrived = false;
            return value;
        }

        private void Awake()
        {
            director = GetComponent<PlayableDirector>();
            cabinIntensity = cabin.intensity;
            emergencyIntensity = emergency.intensity;
            surfaceIntensity = surfaceLight.intensity;
            blackout.alpha = 0f;
        }

        private void OnEnable() => director.stopped += OnDirectorStopped;
        private void OnDisable() => director.stopped -= OnDirectorStopped;

        private void Start()
        {
            float yaw = diver.transform.eulerAngles.y;
            diver.LimitView(new Vector2(yaw - yawLimit, yaw + yawLimit), pitchLimits);
            diver.SetViewPitch(restPitch);
        }

        private void Update()
        {
            // A tempo fermo c'è un menu aperto: i suoi tasti non sono per la scena.
            Keyboard keys = Keyboard.current;
            if (leaving || black >= 0.5f || Time.deltaTime <= 0f || (keys == null && !PadInput.Connected)) return;

            bool keyWake = keys != null && keys.anyKey.wasPressedThisFrame && !keys.escapeKey.wasPressedThisFrame;
            bool padWake = PadInput.AnyPressed && !PadInput.Pressed(PadInput.Pause);
            if (keyWake || padWake) promptLeft = skipPromptSeconds;
            promptLeft -= Time.deltaTime;
            bool holding = ((keys != null && keys.spaceKey.isPressed) || PadInput.Held(PadInput.Skip)) && promptLeft > -skipSeconds;
            if (holding) promptLeft = Mathf.Max(promptLeft, 0.5f);
            skipHeld = Mathf.MoveTowards(skipHeld, holding ? skipSeconds : 0f, Time.deltaTime * (holding ? 1f : 3f));
            screen.ShowSkip(promptLeft > 0f || skipHeld > 0f, skipHeld / skipSeconds);
            if (skipHeld >= skipSeconds) Leave();
        }

        private void LateUpdate()
        {
            blackout.alpha = leaving ? 1f : black;
            screen.SetStatus(depth, Mathf.RoundToInt(cables), shake, contactRange, contactBearing);

            // Su per chi sta fuori, visto da una capsula inclinata.
            Quaternion outside = Quaternion.Euler(nose, 0f, roll);
            float travelled = depth - lastDepth;
            Vector3 drift = outside * Vector3.up * travelled + Vector3.right * (sway - lastSway);
            lastDepth = depth;
            lastSway = sway;
            snow.Move(drift, Time.deltaTime);

            exterior.localRotation = outside;
            hangingTag.localRotation = Quaternion.Euler(0f, 0f, roll);
            MoveMarkers();
            severedCable.localPosition = new Vector3(severedCable.localPosition.x, depth - severedCableDepth, severedCable.localPosition.z);
            seabed.localPosition = new Vector3(seabed.localPosition.x, depth - seabedDepth, seabed.localPosition.z);

            cabin.intensity = cabinIntensity * cabinLight;
            emergency.intensity = emergencyIntensity * emergencyLight;
            surfaceLight.intensity = surfaceIntensity * daylight;
            Color water = Color.Lerp(deepWater, surfaceWater, daylight);
            RenderSettings.fogColor = view.backgroundColor = water;

            Shake();
        }

        private void MoveMarkers()
        {
            // Il primo segnale è sotto la capsula, gli altri seguono verso l'alto.
            int first = Mathf.FloorToInt(depth / markerSpacing) + markers.Length / 2;
            for (int i = 0; i < markers.Length; i++)
            {
                float mark = (first - i) * markerSpacing;
                Transform marker = markers[i].transform.parent;
                marker.localPosition = new Vector3(marker.localPosition.x, depth - mark, marker.localPosition.z);
                markers[i].SetText("{0:0}", mark);
            }
        }

        private void Shake()
        {
            if (shake <= 0f) return;
            float t = Time.time * shakeFrequency;
            var noise = new Vector3(Noise(t, 0f), Noise(t, 10f), Noise(t, 20f));
            Transform head = diver.CameraTarget;
            head.localPosition += noise * (shakePosition * shake);
            head.localRotation *= Quaternion.Euler(new Vector3(noise.y, noise.x, noise.z) * (shakeRotation * shake));
        }

        private static float Noise(float t, float row) => Mathf.PerlinNoise(t, row) * 2f - 1f;

        private void OnDirectorStopped(PlayableDirector _) => Leave();

        private void Leave()
        {
            if (leaving || !isActiveAndEnabled || !gameObject.scene.isLoaded) return;
            leaving = true;
            screen.Silence();
            StartCoroutine(LoadNext());
        }

        private IEnumerator LoadNext()
        {
            // Un frame già nero: il caricamento blocca l'immagine su quello.
            yield return null;
            yield return null;
            arrived = true;
            SceneManager.LoadScene(nextScene);
        }
    }
}
