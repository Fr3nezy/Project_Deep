using UnityEngine;

namespace Deeploration.Creatures
{
    /// <summary>
    /// Bocca del leviatano (Pelican Eel): due parametri da 0 a 1. <see cref="targetOpen"/> apre le fauci in verticale
    /// (JawTop su, JawBot giù); <see cref="targetSpread"/> a 1 lascia la bocca allargata della posa di riposo, a 0 la
    /// ristringe ripiegando all'indietro le ossa del bordo (UpperJaw*/LowerJaw*) attorno al muso.
    /// Gli angoli sono negli assi della radice (X destra, Y alto, Z avanti) e convertiti negli assi locali di ogni osso
    /// dalla posa di riposo, quindi non dipendono dal roll delle ossa di Blender. Scrive solo se il renderer è visibile.
    /// Il <see cref="Leviathan"/> scrive i target; senza, si tarano a mano dall'Inspector in Play.
    /// </summary>
    public sealed class LeviathanJaw : MonoBehaviour
    {
        [Tooltip("Osso della mascella superiore (JawTop), figlio della testa.")]
        [SerializeField] private Transform jawTop;
        [Tooltip("Osso della mandibola (JawBot), figlio della testa.")]
        [SerializeField] private Transform jawBottom;
        [Tooltip("Primi tratti del bordo, dal muso verso l'angolo della bocca (UpperJawL/R, LowerJawL/R).")]
        [SerializeField] private Transform[] rim = new Transform[0];
        [Tooltip("Secondi tratti del bordo, fino all'angolo della bocca (UpperJawEndL/R, LowerJawEndL/R).")]
        [SerializeField] private Transform[] rimEnds = new Transform[0];

        [Tooltip("Gradi di cui sale la mascella superiore a bocca spalancata.")]
        [SerializeField, Range(0f, 60f)] private float topOpenAngle = 20f;
        [Tooltip("Gradi di cui scende la mandibola a bocca spalancata.")]
        [SerializeField, Range(0f, 80f)] private float bottomOpenAngle = 35f;
        [Tooltip("Gradi di cui il bordo si ripiega all'indietro a bocca ristretta (targetSpread 0).")]
        [SerializeField, Range(0f, 80f)] private float narrowAngle = 35f;
        [Tooltip("Gradi in più per i secondi tratti del bordo a bocca ristretta.")]
        [SerializeField, Range(0f, 45f)] private float narrowEndAngle = 10f;

        [Tooltip("Apertura voluta: 0 chiusa, 1 spalancata.")]
        [Range(0f, 1f)] public float targetOpen;
        [Tooltip("Allargamento voluto: 1 la posa di riposo (larga), 0 ristretta all'indietro.")]
        [Range(0f, 1f)] public float targetSpread = 1f;
        [Tooltip("Velocità con cui apertura e allargamento inseguono i target (1/s).")]
        [Min(0.1f)] public float responsiveness = 2f;
        [Tooltip("Se assegnato, le ossa si scrivono solo quando è visibile.")]
        [SerializeField] private Renderer visibilityRenderer;

        private struct Bone
        {
            public Transform T;
            public Quaternion Rest;
            public Vector3 Axis;
            public float Sign;
        }

        private Bone top, bottom;
        private Bone[] rims, ends;

        /// <summary>Apertura attuale, 0-1.</summary>
        public float Open { get; private set; }

        /// <summary>Allargamento attuale, 0 ristretta - 1 riposo.</summary>
        public float Spread { get; private set; } = 1f;

        private void Awake()
        {
            top = Make(jawTop, Vector3.right);
            bottom = Make(jawBottom, Vector3.right);
            rims = MakeAll(rim);
            ends = MakeAll(rimEnds);
        }

        private Bone[] MakeAll(Transform[] bones)
        {
            var result = new Bone[bones.Length];
            for (int i = 0; i < bones.Length; i++) result[i] = Make(bones[i], Vector3.up);
            return result;
        }

        private Bone Make(Transform bone, Vector3 rootAxis)
        {
            if (bone == null) return default;
            Quaternion relative = Quaternion.Inverse(transform.rotation) * bone.rotation;
            // Lato del tratto: dalla punta (il figlio) se c'è, altrimenti dall'osso stesso. Il ripiegamento
            // all'indietro è +Y per il lato destro (+X porta verso -Z) e -Y per il sinistro.
            Vector3 probe = bone.childCount > 0 ? bone.GetChild(0).position : bone.position;
            float side = transform.InverseTransformPoint(probe).x;
            return new Bone
            {
                T = bone, Rest = bone.localRotation, Axis = Quaternion.Inverse(relative) * rootAxis,
                Sign = side >= 0f ? 1f : -1f
            };
        }

        private void OnEnable()
        {
            Open = targetOpen;
            Spread = targetSpread;
        }

        private void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-responsiveness * Time.deltaTime);
            Open += (targetOpen - Open) * k;
            Spread += (targetSpread - Spread) * k;
            if (visibilityRenderer != null && !visibilityRenderer.isVisible) return;

            Apply(top, -topOpenAngle * Open);
            Apply(bottom, bottomOpenAngle * Open);
            float narrow = 1f - Spread;
            for (int i = 0; i < rims.Length; i++) Apply(rims[i], rims[i].Sign * narrowAngle * narrow);
            for (int i = 0; i < ends.Length; i++) Apply(ends[i], ends[i].Sign * narrowEndAngle * narrow);
        }

        private static void Apply(Bone bone, float angle)
        {
            if (bone.T == null) return;
            bone.T.localRotation = bone.Rest * Quaternion.AngleAxis(angle, bone.Axis);
        }
    }
}
