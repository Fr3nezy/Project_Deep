using UnityEngine;
using UnityEngine.Events;

namespace Deeploration.Environment
{
    /// <summary>
    /// Macchina ancora in funzione (ruota dell'escavatore): fa girare le parti attorno a un asse locale del pivot che
    /// passa per pivot (così ruotando il pivot l'asse lo segue), con detriti e rumore di scavo opzionali. Stop() la rallenta fino a fermarla in stopDuration secondi:
    /// rumore e detriti calano con la velocità, poi parte onStopped. Le parti possono essere fratelli dentro un
    /// modello importato: non serve riparentarle.
    /// </summary>
    public sealed class MachineSpin : MonoBehaviour
    {
        [Tooltip("Parti che girano insieme (ruota e benne). Non devono essere Static.")]
        [SerializeField] private Transform[] parts = new Transform[0];
        [Tooltip("Centro di rotazione. Vuoto = questo oggetto.")]
        [SerializeField] private Transform pivot;
        [Tooltip("Asse di rotazione nelle coordinate locali del pivot.")]
        [SerializeField] private Vector3 axis = Vector3.right;
        [Tooltip("Velocità a regime, in gradi al secondo (segno = verso).")]
        [SerializeField] private float degreesPerSecond = 6f;
        [SerializeField, Min(0f)] private float stopDuration = 3f;
        [Tooltip("Detriti di scavo: emissione scalata con la velocità, fermati allo stop.")]
        [SerializeField] private ParticleSystem debris;
        [Tooltip("Loop del rumore di scavo (3D): volume e tono calano con la velocità, fermato allo stop.")]
        [SerializeField] private AudioSource digLoop;
        [SerializeField, Range(0f, 1f)] private float minPitch = 0.6f;
        public UnityEvent onStopped = new UnityEvent();

        private float speed = 1f; // 0..1 della velocità a regime
        private bool stopping;
        private float baseVolume, baseRate;

        public bool Running => speed > 0f;

        private void Awake()
        {
            if (pivot == null) pivot = transform;
            if (digLoop != null) baseVolume = digLoop.volume;
            if (debris != null) baseRate = debris.emission.rateOverTimeMultiplier;
        }

        private void Update()
        {
            if (speed <= 0f) return;
            if (stopping)
            {
                speed = stopDuration > 0f ? Mathf.Max(0f, speed - Time.deltaTime / stopDuration) : 0f;
                if (digLoop != null) { digLoop.volume = baseVolume * speed; digLoop.pitch = Mathf.Lerp(minPitch, 1f, speed); }
                if (debris != null) { var e = debris.emission; e.rateOverTimeMultiplier = baseRate * speed; }
                if (speed <= 0f)
                {
                    if (digLoop != null) digLoop.Stop();
                    if (debris != null) debris.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    onStopped?.Invoke();
                    return;
                }
            }
            float angle = degreesPerSecond * speed * Time.deltaTime;
            foreach (Transform part in parts)
                if (part != null) part.RotateAround(pivot.position, pivot.TransformDirection(axis), angle);
        }

        /// <summary>Rallenta fino a fermarsi (una volta sola). La chiama per esempio la leva di arresto.</summary>
        public void Stop() => stopping = true;
    }
}
