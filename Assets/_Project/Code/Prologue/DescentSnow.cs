using UnityEngine;

namespace Deeploration.Prologue
{
    /// <summary>
    /// Neve marina fuori dall'oblò: particelle ferme in un volume che la regia sposta di quanto scende la capsula.
    /// Chi esce da un lato rientra dall'altro. La velocità serve solo al rendering allungato, che le fa diventare righe.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class DescentSnow : MonoBehaviour
    {
        [SerializeField, Min(1)] private int count = 900;
        [Tooltip("Volume in metri, centrato su questo oggetto. Non deve entrare nell'abitacolo.")]
        [SerializeField] private Vector3 size = new(9f, 9f, 10f);
        [SerializeField] private Vector2 grain = new(0.008f, 0.03f);

        private ParticleSystem system;
        private ParticleSystem.Particle[] flakes;

        private void Awake()
        {
            system = GetComponent<ParticleSystem>();
            flakes = new ParticleSystem.Particle[count];
            for (int i = 0; i < count; i++)
            {
                flakes[i].position = Vector3.Scale(size, new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f));
                flakes[i].startSize = Random.Range(grain.x, grain.y);
                flakes[i].startColor = Color.white;
                flakes[i].startLifetime = flakes[i].remainingLifetime = 1e6f;
                flakes[i].randomSeed = (uint)(i + 1);
            }
            system.Pause(); // la simulazione la fa Move: qui si disegna soltanto
        }

        /// <summary>Sposta la neve di delta metri, in spazio locale.</summary>
        public void Move(Vector3 delta, float seconds)
        {
            if (seconds <= 0f) return;
            Vector3 velocity = delta / seconds;
            // Il rendering allungato non disegna nulla a velocità zero: a capsula ferma i fiocchi devono restare visibili.
            if (velocity.sqrMagnitude < 1e-4f) velocity = Vector3.up * 0.01f;
            for (int i = 0; i < flakes.Length; i++)
            {
                Vector3 p = flakes[i].position + delta + size * 0.5f;
                flakes[i].position = new Vector3(Mathf.Repeat(p.x, size.x), Mathf.Repeat(p.y, size.y), Mathf.Repeat(p.z, size.z)) - size * 0.5f;
                flakes[i].velocity = velocity;
            }
            system.SetParticles(flakes);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
