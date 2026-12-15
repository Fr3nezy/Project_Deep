using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace Deeplonauts.EditorTools
{
    // Piega un pezzo del kit (cavo a terra, binario) lungo la spline selezionata e lo cuoce in una mesh statica unica:
    // niente fessure sulle curve (i pezzi dritti di SplineInstantiate si aprivano) e il pezzo segue il fondale.
    public static class CableSplineBaker
    {
        const string PiecePrefab = "Assets/_Project/Prefabs/Environment/PF_KS_Cavo_Terra.prefab";
        const string RailPrefab = "Assets/_Project/Prefabs/Environment/PF_KG_Binario.prefab";
        const float RailSmooth = 1.5f;         // il binario è rigido: quota del fondale mediata su 1.5 m
        const string OutDir = "Assets/_Project/Assets/Models/Generated";
        const string GroundPrefix = "Cliff";   // solo il fondale: rocce e prop non sollevano il cavo
        const float Step = 0.05f;              // passo dei campioni della linea centrale, m
        const string MeshChild = "CableMesh";
        const string RailChild = "RailMesh";

        [MenuItem("Deeplonauts/Cavo/Cuoci cavo lungo la spline selezionata")]
        static void BakeSelected()
        {
            var sc = Selection.activeGameObject.GetComponent<SplineContainer>();
            var mesh = Bake(sc);
            Debug.Log($"CableSplineBaker: {sc.name} → {AssetDatabase.GetAssetPath(mesh)}, {mesh.vertexCount} vertici");
        }

        [MenuItem("Deeplonauts/Cavo/Cuoci cavo lungo la spline selezionata", true)]
        [MenuItem("Deeplonauts/Cavo/Cuoci binario lungo la spline selezionata", true)]
        static bool BakeSelectedValid() =>
            Selection.activeGameObject != null && Selection.activeGameObject.GetComponent<SplineContainer>() != null;

        [MenuItem("Deeplonauts/Cavo/Cuoci binario lungo la spline selezionata")]
        static void BakeRailSelected()
        {
            var sc = Selection.activeGameObject.GetComponent<SplineContainer>();
            var mesh = BakeRail(sc);
            Debug.Log($"CableSplineBaker: {sc.name} → {AssetDatabase.GetAssetPath(mesh)}, {mesh.vertexCount} vertici");
        }

        public static Mesh Bake(SplineContainer sc) => Bake(sc, PiecePrefab, 0f, true, "Cable", MeshChild);
        public static Mesh BakeRail(SplineContainer sc) => Bake(sc, RailPrefab, RailSmooth, false, "Rail", RailChild);

        // piecePrefab: pezzo con l'asse lungo +Z e sezione centrata in X. smooth: finestra in metri della media
        // della quota del fondale (0 = segue ogni campione). endCapsOnly: tiene le facce lungo l'asse solo ai capi.
        public static Mesh Bake(SplineContainer sc, string piecePrefab, float smooth, bool endCapsOnly, string prefix, string childName)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(piecePrefab);
            var mf = pf.GetComponentInChildren<MeshFilter>();
            var src = mf.sharedMesh;
            // spazio del prefab: asse lungo +Z centrato sull'origine, sezione in XY
            var toPiece = pf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var pv = src.vertices; var pn = src.normals;
            float zMin = float.MaxValue, zMax = float.MinValue, yMin = float.MaxValue;
            for (int i = 0; i < pv.Length; i++)
            {
                pv[i] = toPiece.MultiplyPoint3x4(pv[i]);
                pn[i] = toPiece.MultiplyVector(pn[i]).normalized;
                zMin = Mathf.Min(zMin, pv[i].z); zMax = Mathf.Max(zMax, pv[i].z);
                yMin = Mathf.Min(yMin, pv[i].y);
            }
            float pieceLen = zMax - zMin;
            // tappi (normale lungo l'asse) solo ai due capi del cavo: fra pezzi contigui sarebbero facce nascoste
            var tris = new List<int>(); var capMin = new List<int>(); var capMax = new List<int>();
            var st = src.triangles;
            float zMid = (zMin + zMax) * 0.5f;
            for (int i = 0; i < st.Length; i += 3)
            {
                var n = Vector3.Cross(pv[st[i + 1]] - pv[st[i]], pv[st[i + 2]] - pv[st[i]]).normalized;
                var list = !endCapsOnly || Mathf.Abs(n.z) < 0.9f ? tris : (pv[st[i]].z < zMid ? capMin : capMax);
                list.AddRange(new[] { st[i], st[i + 1], st[i + 2] });
            }

            // linea centrale campionata ogni Step, appoggiata sul fondale
            var spline = sc.Spline;
            float len = spline.GetLength();
            int samples = Mathf.CeilToInt(len / Step) + 1;
            var c = new Vector3[samples];
            for (int i = 0; i < samples; i++)
            {
                spline.GetPointAtLinearDistance(0f, Mathf.Min(i * Step, len), out float t);
                var p = sc.transform.TransformPoint((Vector3)spline.EvaluatePosition(t));
                c[i] = Ground(p, out float gy) ? new Vector3(p.x, gy - yMin, p.z) : p;
            }
            int half = Mathf.RoundToInt(smooth * 0.5f / Step);
            if (half > 0)
            {
                var y = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float sum = 0f; int n = 0;
                    for (int j = Mathf.Max(0, i - half); j <= Mathf.Min(samples - 1, i + half); j++) { sum += c[j].y; n++; }
                    y[i] = sum / n;
                }
                for (int i = 0; i < samples; i++) c[i].y = y[i];
            }
            var rot = new Quaternion[samples];
            for (int i = 0; i < samples; i++)
            {
                var tan = (c[Mathf.Min(i + 1, samples - 1)] - c[Mathf.Max(i - 1, 0)]).normalized;
                rot[i] = Quaternion.LookRotation(tan, Vector3.up);
            }

            // pezzi interi: la lunghezza si adatta di poco perché l'ultimo finisca sul nodo finale
            int pieces = Mathf.Max(1, Mathf.RoundToInt(len / pieceLen));
            float stretch = len / (pieces * pieceLen);
            var verts = new List<Vector3>(); var norms = new List<Vector3>();
            var uvs = new List<Vector2>(); var idx = new List<int>();
            var srcUv = src.uv;
            var toLocal = sc.transform.worldToLocalMatrix;
            for (int k = 0; k < pieces; k++)
            {
                int baseV = verts.Count;
                for (int i = 0; i < pv.Length; i++)
                {
                    float s = (k * pieceLen + (pv[i].z - zMin)) * stretch;
                    float f = Mathf.Clamp(s / Step, 0f, samples - 1.001f);
                    int a = (int)f; float u = f - a;
                    var centre = Vector3.Lerp(c[a], c[a + 1], u);
                    var q = Quaternion.Slerp(rot[a], rot[a + 1], u);
                    verts.Add(toLocal.MultiplyPoint3x4(centre + q * new Vector3(pv[i].x, pv[i].y, 0f)));
                    norms.Add(toLocal.MultiplyVector(q * pn[i]).normalized);
                    uvs.Add(srcUv[i]);
                }
                foreach (var t in tris) idx.Add(baseV + t);
                if (k == 0) foreach (var t in capMin) idx.Add(baseV + t);
                if (k == pieces - 1) foreach (var t in capMax) idx.Add(baseV + t);
            }

            var mesh = new Mesh { name = $"{prefix}_{sc.gameObject.scene.name}_{sc.name}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(idx, 0);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh);

            // salva sopra l'asset esistente per tenere il GUID
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/_Project/Assets/Models", "Generated");
            string path = $"{OutDir}/{mesh.name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (asset == null) { AssetDatabase.CreateAsset(mesh, path); asset = mesh; }
            else { EditorUtility.CopySerialized(mesh, asset); Object.DestroyImmediate(mesh); }
            AssetDatabase.SaveAssets();

            var child = sc.transform.Find(childName);
            if (child == null)
            {
                child = new GameObject(childName, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                Undo.RegisterCreatedObjectUndo(child.gameObject, "Bake cable");
                child.SetParent(sc.transform, false);
            }
            child.GetComponent<MeshFilter>().sharedMesh = asset;
            child.GetComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
            GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
            EditorUtility.SetDirty(child.gameObject);
            return asset;
        }

        // quota del fondale (collider che iniziano con GroundPrefix) più vicina alla quota della spline
        static bool Ground(Vector3 p, out float y)
        {
            y = 0f; float best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 5f, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!h.collider.name.StartsWith(GroundPrefix)) continue;
                float d = Mathf.Abs(h.point.y - p.y);
                if (d < best) { best = d; y = h.point.y; }
            }
            return best < float.MaxValue;
        }
    }
}
