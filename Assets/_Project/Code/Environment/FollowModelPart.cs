using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Solo in Editor: tiene l'oggetto nella stessa posa relativa a un pezzo del modello importato (es. la casa
    /// dell'escavatore nel .blend), cercato per nome. Se il pezzo si sposta nel .blend, al reimport l'oggetto lo segue;
    /// il nome sopravvive anche al riparenting dentro il modello, i riferimenti diretti no.
    /// Spostando a mano l'oggetto, la nuova posa diventa quella relativa. La scala del pezzo è ignorata.
    /// </summary>
    [ExecuteAlways]
    public sealed class FollowModelPart : MonoBehaviour
    {
        [Tooltip("Radice del modello importato (es. World/MapBlocking).")]
        [SerializeField] private Transform model;
        [Tooltip("Nome dell'oggetto nel modello (nome nel .blend).")]
        [SerializeField] private string partName = "";
        [Tooltip("Posa relativa al pezzo. La scrive il componente: non serve toccarla.")]
        [SerializeField] private Vector3 localPosition;
        [SerializeField] private Quaternion localRotation = Quaternion.identity;
        [SerializeField, HideInInspector] private bool bound;

#if UNITY_EDITOR
        private Transform part;
        private Vector3 lastPos;
        private Quaternion lastRot;
        private bool warned;

        private Transform Part()
        {
            if (part != null) return part;
            if (model == null || string.IsNullOrEmpty(partName)) return null;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == partName) { part = t; lastPos = t.position; lastRot = t.rotation; return part; }
            if (!warned) { Debug.LogWarning($"FollowModelPart: '{partName}' non trovato in {model.name}", this); warned = true; }
            return null;
        }

        private void OnEnable() { part = null; warned = false; transform.hasChanged = false; }

        private void Update()
        {
            if (Application.isPlaying) return;
            Transform p = Part();
            if (p == null) return;
            if (!bound) Bind();
            else if (p.position != lastPos || p.rotation != lastRot) Apply();
            else if (transform.hasChanged) Bind();
            lastPos = p.position; lastRot = p.rotation;
            transform.hasChanged = false;
        }

        [ContextMenu("Aggancia nella posa attuale")]
        private void Bind()
        {
            Transform p = Part();
            if (p == null) return;
            UnityEditor.Undo.RecordObject(this, "Aggancia al pezzo");
            Quaternion inv = Quaternion.Inverse(p.rotation);
            localPosition = inv * (transform.position - p.position);
            localRotation = inv * transform.rotation;
            bound = true;
        }

        private void Apply()
        {
            Transform p = part;
            UnityEditor.Undo.RecordObject(transform, "Segue il pezzo");
            transform.SetPositionAndRotation(p.position + p.rotation * localPosition, p.rotation * localRotation);
        }
#endif
    }
}
