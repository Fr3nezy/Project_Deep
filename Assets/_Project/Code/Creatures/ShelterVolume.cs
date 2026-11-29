using System.Collections.Generic;
using UnityEngine;

namespace Deeploration.Creatures
{
    /// <summary>
    /// Volume di riparo (cespugli di vermi tubicoli in Z2) in cui il viperfish (<see cref="CreatureStealth"/>) non vede
    /// né le luci né il movimento del sub. Il collider definisce solo la forma ed è interrogato su richiesta senza
    /// callback di trigger, così restano sicuri disattivazioni in volo, teletrasporti e Play senza domain reload.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class ShelterVolume : MonoBehaviour
    {
        private static readonly List<ShelterVolume> active = new List<ShelterVolume>();

        [Tooltip("Cespuglio: dentro la torcia del sub si spegne e il CRT del casco mostra HIDDEN (DiverFlashlight.Hidden). " +
                 "Falso per le zone sicure, che proteggono senza togliere la luce.")]
        [SerializeField] private bool hidesDiver = true;

        private Collider volumeCollider;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => active.Clear();

        private void Reset() => EnsureTrigger();
        private void OnValidate() => EnsureTrigger();

        private void OnEnable()
        {
            if (volumeCollider == null) volumeCollider = GetComponent<Collider>();
            if (!active.Contains(this)) active.Add(this);
        }

        private void OnDisable() => active.Remove(this);

        /// <summary>Vero se almeno un volume di riparo attivo contiene <paramref name="position"/>.</summary>
        public static bool IsSheltered(Vector3 position) => Contains(position, false);

        /// <summary>Vero se <paramref name="position"/> è dentro un riparo con hidesDiver (cespuglio, non zona sicura).</summary>
        public static bool IsHiding(Vector3 position) => Contains(position, true);

        private static bool Contains(Vector3 position, bool onlyHiding)
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (onlyHiding && !active[i].hidesDiver) continue;
                Collider col = active[i].volumeCollider;
                if (col == null || !col.enabled) continue;
                if (!col.bounds.Contains(position)) continue;
                if ((col.ClosestPoint(position) - position).sqrMagnitude < 1e-6f) return true;
            }
            return false;
        }

        private void EnsureTrigger()
        {
            Collider col = GetComponent<Collider>();
            if (col != null && !col.isTrigger) col.isTrigger = true;
        }

        private void OnDrawGizmos()
        {
            Collider col = volumeCollider != null ? volumeCollider : GetComponent<Collider>();
            if (col == null) return;

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.color = new Color(0.2f, 0.9f, 0.75f, 0.85f);

            switch (col)
            {
                case BoxCollider box:
                    Gizmos.matrix = transform.localToWorldMatrix;
                    Gizmos.DrawWireCube(box.center, box.size);
                    break;
                case SphereCollider sphere:
                    Gizmos.matrix = transform.localToWorldMatrix;
                    Gizmos.DrawWireSphere(sphere.center, sphere.radius);
                    break;
                case CapsuleCollider capsule:
                    Gizmos.matrix = transform.localToWorldMatrix;
                    DrawWireCapsule(capsule);
                    break;
                case MeshCollider mesh when mesh.sharedMesh != null:
                    Gizmos.matrix = transform.localToWorldMatrix;
                    Gizmos.DrawWireMesh(mesh.sharedMesh);
                    break;
                default:
                    Gizmos.matrix = Matrix4x4.identity;
                    Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
                    break;
            }

            Gizmos.matrix = previousMatrix;
        }

        private static void DrawWireCapsule(CapsuleCollider capsule)
        {
            Vector3 axis = capsule.direction == 0 ? Vector3.right
                : capsule.direction == 2 ? Vector3.forward : Vector3.up;
            Vector3 orthoA = capsule.direction == 0 ? Vector3.up : Vector3.right;
            Vector3 orthoB = Vector3.Cross(axis, orthoA);
            float halfSpan = Mathf.Max(0f, capsule.height * 0.5f - capsule.radius);
            Vector3 top = capsule.center + axis * halfSpan;
            Vector3 bottom = capsule.center - axis * halfSpan;

            Gizmos.DrawWireSphere(top, capsule.radius);
            Gizmos.DrawWireSphere(bottom, capsule.radius);
            if (halfSpan <= 0f) return;

            Gizmos.DrawLine(top + orthoA * capsule.radius, bottom + orthoA * capsule.radius);
            Gizmos.DrawLine(top - orthoA * capsule.radius, bottom - orthoA * capsule.radius);
            Gizmos.DrawLine(top + orthoB * capsule.radius, bottom + orthoB * capsule.radius);
            Gizmos.DrawLine(top - orthoB * capsule.radius, bottom - orthoB * capsule.radius);
        }
    }
}
