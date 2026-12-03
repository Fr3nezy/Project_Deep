using Deeploration.Player;
using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Scala a pioli: finché il busto del diver sta nel volume <see cref="zone"/>, il diver sale con avanti e scende
    /// con indietro (<see cref="DiverController.ClimbSpeed"/>). Si entra camminando contro la scala, si esce in cima
    /// camminando avanti sul pavimento o in fondo tornando indietro. Nessun tasto nuovo.
    /// Il volume va dal fondo a ~1 m sopra il pavimento d'arrivo e sporge di ~0.8 m dalla scala verso il diver.
    /// </summary>
    public sealed class Ladder : MonoBehaviour
    {
        [Tooltip("Volume della scala (BoxCollider, meglio trigger). Vuoto = quello su questo oggetto.")]
        [SerializeField] private BoxCollider zone;

        [Tooltip("Velocità di salita e discesa (m/s).")]
        [SerializeField, Min(0.1f)] private float climbSpeed = 1.6f;

        [Tooltip("Altezza (m) sopra i piedi del punto del diver che deve stare nel volume.")]
        [SerializeField, Min(0f)] private float chestHeight = 0.9f;

        [Tooltip("Diver. Vuoto = il primo in scena.")]
        [SerializeField] private DiverController diver;

        private bool inside;

        /// <summary>True mentre il diver è sulla scala.</summary>
        public bool Climbing => inside;

        private void Awake()
        {
            if (zone == null) zone = GetComponent<BoxCollider>();
            if (diver == null) diver = FindAnyObjectByType<DiverController>();
        }

        private void OnDisable() => Leave();

        // Controllo per posizione, non OnTrigger: un teletrasporto (respawn, warp) non lancia OnTriggerExit.
        private void Update()
        {
            if (zone == null || diver == null) return;
            Vector3 chest = diver.transform.position + Vector3.up * chestHeight;
            bool now = diver.enabled && (zone.ClosestPoint(chest) - chest).sqrMagnitude < 1e-6f;
            if (now == inside) return;
            if (now) { inside = true; diver.ClimbSpeed = climbSpeed; }
            else Leave();
        }

        private void Leave()
        {
            if (!inside) return;
            inside = false;
            if (diver != null) diver.ClimbSpeed = 0f;
        }
    }
}
