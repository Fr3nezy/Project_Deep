#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Deeploration.Editor
{
    /// <summary>
    /// All'import di un modello crea i collider dagli oggetti con prefisso stile Unreal
    /// (UBX_ box, USP_ sfera, UCP_ capsula, UCX_ mesh convessa, UMC_ mesh non convessa),
    /// li mette sull'oggetto stesso e toglie i renderer. Il prefisso basta: i suffissi (.001) sono ignorati.
    /// </summary>
    public class ColliderPrefixPostprocessor : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root.transform) continue;
                string n = t.name;
                bool primitive = n.StartsWith("UBX_") || n.StartsWith("USP_") || n.StartsWith("UCP_");
                bool meshCol = n.StartsWith("UCX_") || n.StartsWith("UMC_");
                if (!primitive && !meshCol) continue;

                MeshFilter mf = t.GetComponent<MeshFilter>();
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null)
                {
                    Debug.LogWarning($"[Collider] {n}: nessuna mesh, collider non creato ({assetPath})");
                    continue;
                }

                Bounds b = mesh.bounds;
                GameObject go = t.gameObject;
                if (n.StartsWith("UBX_"))
                {
                    BoxCollider c = go.AddComponent<BoxCollider>();
                    c.center = b.center;
                    c.size = b.size;
                }
                else if (n.StartsWith("USP_"))
                {
                    SphereCollider c = go.AddComponent<SphereCollider>();
                    c.center = b.center;
                    c.radius = Mathf.Max(b.extents.x, b.extents.y, b.extents.z);
                }
                else if (n.StartsWith("UCP_"))
                {
                    Vector3 s = b.size;
                    int dir = s.x >= s.y && s.x >= s.z ? 0 : (s.y >= s.z ? 1 : 2);
                    float other = 0f;
                    for (int i = 0; i < 3; i++) if (i != dir) other = Mathf.Max(other, s[i]);
                    CapsuleCollider c = go.AddComponent<CapsuleCollider>();
                    c.center = b.center;
                    c.direction = dir;
                    c.height = s[dir];
                    c.radius = other * 0.5f;
                }
                else
                {
                    MeshCollider c = go.AddComponent<MeshCollider>();
                    c.sharedMesh = mesh;
                    c.convex = n.StartsWith("UCX_");
                }

                MeshRenderer mr = t.GetComponent<MeshRenderer>();
                if (mr != null) Object.DestroyImmediate(mr);
                if (primitive) Object.DestroyImmediate(mf);
            }
        }
    }
}
#endif
