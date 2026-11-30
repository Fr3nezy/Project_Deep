using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deeploration.Creatures
{
    /// <summary>Pose della bocca del leviatano, con i nomi salvati in Blender (pannello LV_poses.py).</summary>
    public enum LeviathanPose
    {
        /// <summary>Bocca ritratta all'indietro e chiusa: la posa base.</summary>
        Idle,
        /// <summary>Come Idle con la mandibola aperta di 11°: il respiro in pattuglia.</summary>
        IdleOpen,
        /// <summary>Death stare, inizio: bocca larga e appena aperta.</summary>
        StareStart,
        /// <summary>Death stare, fine: bordo più ricurvo, mandibola un po' più aperta.</summary>
        StareEnd,
        /// <summary>Fauci spalancate dello scatto.</summary>
        Strike
    }

    /// <summary>
    /// Bocca del leviatano (Pelican Eel) a pose: le pose della bocca fatte da Manu in Blender, esportate in
    /// <see cref="poseData"/> dal pannello di LV_poses.py. Il <see cref="Leviathan"/> sceglie con
    /// <see cref="SetPose"/> una posa o una miscela di due; le ossa la inseguono con <see cref="responsiveness"/>.
    /// Ogni posa nel JSON è, per osso, la rotazione rispetto al rest nello spazio del modello Unity: in Awake diventa
    /// una rotazione locale rispetto alla posa di riposo, così non dipende dal roll delle ossa.
    /// Scrive le ossa solo se il renderer è visibile.
    /// </summary>
    public sealed class LeviathanJaw : MonoBehaviour
    {
        [Tooltip("LV_JawPoses.json scritto da Blender (Pose bocca > Esporta per Unity).")]
        [SerializeField] private TextAsset poseData;
        [Tooltip("Modello importato (padre dello scheletro): lo spazio in cui sono scritte le pose.")]
        [SerializeField] private Transform model;
        [Tooltip("Velocità con cui le ossa inseguono la posa voluta (1/s).")]
        [Min(0.1f)] public float responsiveness = 2f;
        [Tooltip("Se assegnato, le ossa si scrivono solo quando è visibile.")]
        [SerializeField] private Renderer visibilityRenderer;

        [Serializable]
        private sealed class PoseFile
        {
            public string[] bones;
            public PoseEntry[] poses;
        }

        [Serializable]
        private sealed class PoseEntry
        {
            public string name;
            public float[] rotations;
        }

        private Transform[] bones = new Transform[0];
        private Quaternion[] rest;
        // [posa][osso]: rotazione locale rispetto al riposo.
        private Quaternion[][] deltas;
        private Quaternion[] current, target;

        private void Awake()
        {
            int poseCount = Enum.GetValues(typeof(LeviathanPose)).Length;
            if (poseData == null || model == null)
            {
                Debug.LogWarning($"{name}: LeviathanJaw senza poseData o model, bocca ferma.", this);
                enabled = false;
                return;
            }
            PoseFile file = JsonUtility.FromJson<PoseFile>(poseData.text);
            var byName = new Dictionary<string, Transform>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) byName.TryAdd(t.name, t);

            int n = file.bones.Length;
            bones = new Transform[n];
            rest = new Quaternion[n];
            // Rotazioni di riposo nello spazio del modello: le ossa sono ancora nella posa di riposo del prefab.
            var restModel = new Dictionary<Transform, Quaternion>();
            Quaternion toModel = Quaternion.Inverse(model.rotation);
            for (int i = 0; i < n; i++)
            {
                if (!byName.TryGetValue(file.bones[i], out bones[i]))
                    Debug.LogWarning($"{name}: osso {file.bones[i]} non trovato sotto {model.name}.", this);
                else
                {
                    rest[i] = bones[i].localRotation;
                    restModel[bones[i]] = toModel * bones[i].rotation;
                }
            }

            deltas = new Quaternion[poseCount][];
            for (int p = 0; p < poseCount; p++)
            {
                string poseName = ((LeviathanPose)p).ToString();
                PoseEntry entry = Array.Find(file.poses, e => e.name == poseName);
                if (entry == null) Debug.LogWarning($"{name}: posa {poseName} assente in {poseData.name}.", this);
                deltas[p] = Deltas(entry, restModel, toModel);
            }
            current = (Quaternion[])deltas[0].Clone();
            target = (Quaternion[])deltas[0].Clone();
        }

        // Rotazione nel modello della posa → rotazione locale rispetto al riposo, dal padre ai figli (l'ordine del
        // JSON). Il figlio ha già dentro la rotazione del padre: posato = D × riposo, locale = padre posato⁻¹ × posato.
        private Quaternion[] Deltas(PoseEntry entry, Dictionary<Transform, Quaternion> restModel, Quaternion toModel)
        {
            var result = new Quaternion[bones.Length];
            var posed = new Dictionary<Transform, Quaternion>();
            for (int i = 0; i < bones.Length; i++)
            {
                result[i] = Quaternion.identity;
                Transform b = bones[i];
                if (b == null || entry == null || entry.rotations.Length < (i + 1) * 4) continue;
                var d = new Quaternion(entry.rotations[i * 4], entry.rotations[i * 4 + 1], entry.rotations[i * 4 + 2],
                    entry.rotations[i * 4 + 3]);
                Quaternion world = d * restModel[b];
                posed[b] = world;
                Quaternion parent = b.parent == null ? Quaternion.identity
                    : posed.TryGetValue(b.parent, out Quaternion pp) ? pp : toModel * b.parent.rotation;
                result[i] = Quaternion.Inverse(rest[i]) * (Quaternion.Inverse(parent) * world);
            }
            return result;
        }

        /// <summary>Posa voluta: <paramref name="a"/> mescolata verso <paramref name="b"/> di <paramref name="t"/> (0-1).</summary>
        public void SetPose(LeviathanPose a, LeviathanPose b, float t)
        {
            if (deltas == null) return;
            Quaternion[] da = deltas[(int)a], db = deltas[(int)b];
            t = Mathf.Clamp01(t);
            for (int i = 0; i < target.Length; i++) target[i] = Quaternion.Slerp(da[i], db[i], t);
        }

        /// <summary>Posa voluta singola.</summary>
        public void SetPose(LeviathanPose pose) => SetPose(pose, pose, 0f);

        private void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-responsiveness * Time.deltaTime);
            for (int i = 0; i < current.Length; i++) current[i] = Quaternion.Slerp(current[i], target[i], k);
            if (visibilityRenderer != null && !visibilityRenderer.isVisible) return;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) bones[i].localRotation = rest[i] * current[i];
        }
    }
}
