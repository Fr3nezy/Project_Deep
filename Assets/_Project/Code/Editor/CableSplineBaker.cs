using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace Deeplonauts.EditorTools
{
    // Piega un pezzo del kit (cavo a terra, binario) lungo la spline selezionata e lo cuoce in una mesh statica unica:
    // niente fessure sulle curve (i pezzi dritti di SplineInstantiate si aprivano) e il pezzo segue il fondale.
    [InitializeOnLoad]
    public static class CableSplineBaker
    {
        // auto-bake: a ogni modifica di una spline già cotta (ha il figlio del bake) la ricuoce appena il mouse è
        // rilasciato e la spline resta ferma AutoDelay secondi; il bake finisce nello stesso Undo della modifica
        const string AutoKey = "Deeplonauts.CableSplineBaker.Auto";
        const string AutoMenu = "Deeplonauts/Cavo/Cuoci in automatico quando la spline cambia";
        const double AutoDelay = 0.4;
        static readonly HashSet<SplineContainer> pending = new();
        static double due;
        static int undoGroup = -1;

        static CableSplineBaker()
        {
            Spline.Changed += OnSplineChanged;
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        // Undo/Redo non lancia Spline.Changed e rimette i tratti del bake precedente, le cui mesh il bake energia ha
        // già cancellato: ricuoce le spline cotte con forma diversa dall'ultimo bake o con mesh mancanti
        static readonly Dictionary<SplineContainer, int> bakedShape = new();

        static int Shape(SplineContainer sc)
        {
            int h = sc.transform.localToWorldMatrix.GetHashCode();
            foreach (var s in sc.Splines) { h = h * 31 + s.Closed.GetHashCode(); foreach (var k in s.Knots) h = h * 31 + k.GetHashCode(); }
            return h;
        }

        static void OnUndoRedo()
        {
            if (!Auto || EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var sc in Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None))
            {
                var child = sc.transform.Find(EnergyChild) ?? sc.transform.Find(RailChild) ?? sc.transform.Find(MeshChild);
                if (child == null) continue;
                bool missing = false;
                foreach (var mf in child.GetComponentsInChildren<MeshFilter>()) missing |= mf.sharedMesh == null;
                if (missing || (bakedShape.TryGetValue(sc, out int h) && h != Shape(sc))) pending.Add(sc);
            }
            if (pending.Count == 0) return;
            undoGroup = -1;  // non fondere il ribake nell'Undo appena fatto
            due = EditorApplication.timeSinceStartup;
            EditorApplication.update -= AutoTick;
            EditorApplication.update += AutoTick;
        }

        static bool Auto => EditorPrefs.GetBool(AutoKey, true);

        [MenuItem(AutoMenu)]
        static void ToggleAuto() => EditorPrefs.SetBool(AutoKey, !Auto);

        [MenuItem(AutoMenu, true)]
        static bool ToggleAutoValid() { Menu.SetChecked(AutoMenu, Auto); return true; }

        static void OnSplineChanged(Spline spline, int knot, SplineModification mod)
        {
            if (!Auto || EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var sc in Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None))
            {
                if (sc.transform.Find(EnergyChild) == null && sc.transform.Find(RailChild) == null && sc.transform.Find(MeshChild) == null) continue;
                foreach (var s in sc.Splines) if (s == spline) pending.Add(sc);
            }
            if (pending.Count == 0) return;
            if (undoGroup < 0) undoGroup = Undo.GetCurrentGroup();
            due = EditorApplication.timeSinceStartup + AutoDelay;
            EditorApplication.update -= AutoTick;
            EditorApplication.update += AutoTick;
        }

        static void AutoTick()
        {
            // hotControl: un gizmo è ancora trascinato
            if (EditorApplication.timeSinceStartup < due || GUIUtility.hotControl != 0) return;
            EditorApplication.update -= AutoTick;
            var list = new List<SplineContainer>(pending);
            pending.Clear();
            foreach (var sc in list)
            {
                if (sc == null) continue;
                if (sc.transform.Find(EnergyChild) != null) BakeEnergy(sc);
                else if (sc.transform.Find(RailChild) != null) BakeRail(sc);
                else Bake(sc);
            }
            if (undoGroup >= 0) Undo.CollapseUndoOperations(undoGroup);
            undoGroup = -1;
        }

        const string PiecePrefab = "Assets/_Project/Prefabs/Environment/PF_KS_Cavo_Terra.prefab";
        const string RailPrefab = "Assets/_Project/Prefabs/Environment/PF_KG_Binario.prefab";
        const float RailSmooth = 1.5f;         // il binario è rigido: quota del fondale mediata su 1.5 m
        const string OutDir = "Assets/_Project/Assets/Models/Generated";
        const string GroundPrefix = "Cliff";   // solo il fondale: rocce e prop non sollevano il cavo
        const float Step = 0.05f;              // passo dei campioni della linea centrale, m
        const string MeshChild = "CableMesh";
        const string RailChild = "RailMesh";
        const string EnergyPrefab = "Assets/_Project/Prefabs/Environment/PF_KS_CavoEnergia.prefab";
        const string EnergyChild = "Segmenti";
        const float EnergySegment = 2f;        // m per tratto: LampChain accende un tratto alla volta, dalla sorgente
        const string ArrowChild = "Frecce";
        const float ArrowStart = 0.9f, ArrowEvery = 3f;  // m: frecce del cavo guida, dalla sorgente
        const int AudioEvery = 4;              // un ronzio ogni 4 tratti (~8 m)
        const float CapTol = 0.003f;           // m: una faccia assiale è un tappo solo se sta su un capo del pezzo

        [MenuItem("Deeplonauts/Cavo/Cuoci cavo lungo la spline selezionata")]
        static void BakeSelected()
        {
            var sc = Selection.activeGameObject.GetComponent<SplineContainer>();
            var mesh = Bake(sc);
            Debug.Log($"CableSplineBaker: {sc.name} → {AssetDatabase.GetAssetPath(mesh)}, {mesh.vertexCount} vertici");
        }

        [MenuItem("Deeplonauts/Cavo/Cuoci cavo energia lungo la spline selezionata")]
        static void BakeEnergySelected()
        {
            var sc = Selection.activeGameObject.GetComponent<SplineContainer>();
            var meshes = BakeEnergy(sc);
            Debug.Log($"CableSplineBaker: {sc.name} → {meshes.Length} tratti in {AssetDatabase.GetAssetPath(meshes[0])}");
        }

        [MenuItem("Deeplonauts/Cavo/Cuoci cavo lungo la spline selezionata", true)]
        [MenuItem("Deeplonauts/Cavo/Cuoci binario lungo la spline selezionata", true)]
        [MenuItem("Deeplonauts/Cavo/Cuoci cavo energia lungo la spline selezionata", true)]
        static bool BakeSelectedValid() =>
            Selection.activeGameObject != null && Selection.activeGameObject.GetComponent<SplineContainer>() != null;

        [MenuItem("Deeplonauts/Cavo/Cuoci binario lungo la spline selezionata")]
        static void BakeRailSelected()
        {
            var sc = Selection.activeGameObject.GetComponent<SplineContainer>();
            var mesh = BakeRail(sc);
            Debug.Log($"CableSplineBaker: {sc.name} → {AssetDatabase.GetAssetPath(mesh)}, {mesh.vertexCount} vertici");
        }

        public static Mesh Bake(SplineContainer sc) => Bake(sc, PiecePrefab, 0f, true, "Cable", MeshChild)[0];
        public static Mesh BakeRail(SplineContainer sc) => Bake(sc, RailPrefab, RailSmooth, false, "Rail", RailChild)[0];
        public static Mesh[] BakeEnergy(SplineContainer sc) => Bake(sc, EnergyPrefab, 0f, true, "Energy", EnergyChild, EnergySegment);

        // piecePrefab: pezzo con l'asse lungo +Z e sezione centrata in X. smooth: finestra in metri della media
        // della quota del fondale (0 = segue ogni campione). endCapsOnly: tiene le facce lungo l'asse solo ai capi.
        // segLen > 0: tratti di circa segLen metri, figli Seg_000… del contenitore childName con LampChain.
        public static Mesh[] Bake(SplineContainer sc, string piecePrefab, float smooth, bool endCapsOnly, string prefix, string childName, float segLen = 0f)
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
            // tappi (normale lungo l'asse e tutti i vertici su un capo del pezzo) solo ai due capi del cavo: fra pezzi
            // contigui sarebbero facce nascoste. Le facce assiali interne (gradini delle fasce) restano. Una lista per submesh.
            int subs = src.subMeshCount;
            var tris = new List<int>[subs]; var capMin = new List<int>[subs]; var capMax = new List<int>[subs];
            for (int sm = 0; sm < subs; sm++)
            {
                tris[sm] = new List<int>(); capMin[sm] = new List<int>(); capMax[sm] = new List<int>();
                var st = src.GetTriangles(sm);
                for (int i = 0; i < st.Length; i += 3)
                {
                    Vector3 a = pv[st[i]], b = pv[st[i + 1]], d = pv[st[i + 2]];
                    var n = Vector3.Cross(b - a, d - a).normalized;
                    bool atMin = Mathf.Max(a.z, b.z, d.z) < zMin + CapTol, atMax = Mathf.Min(a.z, b.z, d.z) > zMax - CapTol;
                    var list = !endCapsOnly || Mathf.Abs(n.z) < 0.9f || !(atMin || atMax) ? tris[sm] : atMin ? capMin[sm] : capMax[sm];
                    list.AddRange(new[] { st[i], st[i + 1], st[i + 2] });
                }
            }

            // linea centrale campionata ogni Step, appoggiata sul fondale
            var spline = sc.Spline;
            // tabella t → distanza propria: GetPointAtLinearDistance salta tratti sulle spline lunghe (CavoEnergia_Z2,
            // 2026-12-16: a 26 m saltava 25 m di curva e si fermava a 70 m su 135), e un pezzo si stirava sul buco
            int fine = Mathf.CeilToInt(spline.GetLength() / Step) * 4 + 1;
            var tt = new float[fine + 1]; var dd = new float[fine + 1];
            Vector3 prev = (Vector3)spline.EvaluatePosition(0f);
            for (int j = 1; j <= fine; j++)
            {
                tt[j] = j / (float)fine;
                var q = (Vector3)spline.EvaluatePosition(tt[j]);
                dd[j] = dd[j - 1] + Vector3.Distance(prev, q); prev = q;
            }
            float len = dd[fine];
            int samples = Mathf.CeilToInt(len / Step) + 1;
            var c = new Vector3[samples];
            for (int i = 0, j = 0; i < samples; i++)
            {
                float target = Mathf.Min(i * Step, len);
                while (j < fine - 1 && dd[j + 1] < target) j++;
                float t = Mathf.Lerp(tt[j], tt[j + 1], Mathf.InverseLerp(dd[j], dd[j + 1], target));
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

            // frecce (figli di ArrowChild): sulla linea centrale cotta ogni ArrowEvery m da ArrowStart, orientate sulla tangente
            var arrows = sc.transform.Find(ArrowChild);
            if (arrows != null)
                for (int i = 0; i < arrows.childCount; i++)
                {
                    float f = Mathf.Clamp((ArrowStart + ArrowEvery * i) / Step, 0f, samples - 1.001f);
                    int a = (int)f; float u = f - a;
                    var tr = arrows.GetChild(i);
                    Undo.RecordObject(tr, "Bake cable");
                    tr.SetPositionAndRotation(Vector3.Lerp(c[a], c[a + 1], u), Quaternion.Slerp(rot[a], rot[a + 1], u));
                }

            // pezzi interi: la lunghezza si adatta di poco perché l'ultimo finisca sul nodo finale
            int pieces = Mathf.Max(1, Mathf.RoundToInt(len / pieceLen));
            float stretch = len / (pieces * pieceLen);
            // segLen > 0: pezzi raggruppati in tratti, un renderer per tratto, dalla sorgente (primo nodo) in avanti
            int perSeg = segLen > 0f ? Mathf.Max(1, Mathf.RoundToInt(segLen / pieceLen)) : pieces;
            int segCount = Mathf.CeilToInt(pieces / (float)perSeg);
            var srcUv = src.uv;
            var toLocal = sc.transform.worldToLocalMatrix;
            string baseName = $"{prefix}_{sc.gameObject.scene.name}_{sc.name}";
            var meshes = new Mesh[segCount];
            for (int sg = 0; sg < segCount; sg++)
            {
                var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
                var idx = new List<int>[subs];
                for (int sm = 0; sm < subs; sm++) idx[sm] = new List<int>();
                for (int k = sg * perSeg; k < Mathf.Min(pieces, (sg + 1) * perSeg); k++)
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
                    for (int sm = 0; sm < subs; sm++)
                    {
                        foreach (var t in tris[sm]) idx[sm].Add(baseV + t);
                        if (k == 0) foreach (var t in capMin[sm]) idx[sm].Add(baseV + t);
                        if (k == pieces - 1) foreach (var t in capMax[sm]) idx[sm].Add(baseV + t);
                    }
                }
                var mesh = new Mesh { name = segLen > 0f ? $"{baseName}_{sg:000}" : baseName, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
                mesh.subMeshCount = subs;
                for (int sm = 0; sm < subs; sm++) mesh.SetTriangles(idx[sm], sm);
                mesh.RecalculateBounds(); mesh.RecalculateTangents();
                Unwrapping.GenerateSecondaryUVSet(mesh);
                meshes[sg] = mesh;
            }

            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/_Project/Assets/Models", "Generated");
            string path = $"{OutDir}/{baseName}.asset";
            var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
            if (segLen <= 0f)
            {
                // salva sopra l'asset esistente per tenere il GUID
                var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (asset == null) { AssetDatabase.CreateAsset(meshes[0], path); asset = meshes[0]; }
                else
                {
                    // non CopySerialized: aggiorna i dati ma non la mesh sulla GPU, la Scene view mostrava il bake vecchio
                    var m = meshes[0];
                    asset.Clear();
                    asset.indexFormat = m.indexFormat;
                    asset.SetVertices(m.vertices); asset.SetNormals(m.normals); asset.SetTangents(m.tangents);
                    asset.SetUVs(0, m.uv); asset.SetUVs(1, m.uv2);
                    asset.subMeshCount = m.subMeshCount;
                    for (int sm = 0; sm < m.subMeshCount; sm++) asset.SetTriangles(m.GetTriangles(sm), sm);
                    asset.RecalculateBounds();
                    EditorUtility.SetDirty(asset);
                    Object.DestroyImmediate(m);
                }
                AssetDatabase.SaveAssets();
                var child = sc.transform.Find(childName);
                if (child == null)
                {
                    child = new GameObject(childName, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    Undo.RegisterCreatedObjectUndo(child.gameObject, "Bake cable");
                    child.SetParent(sc.transform, false);
                }
                SetupRenderer(child.gameObject, asset, mats);
                bakedShape[sc] = Shape(sc);
                return new[] { asset };
            }

            // tratti: un solo .asset con i tratti come sotto-asset; a ogni bake si rifà da zero (lo usano solo questi figli)
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(meshes[0], path);
            for (int sg = 1; sg < segCount; sg++) AssetDatabase.AddObjectToAsset(meshes[sg], path);
            AssetDatabase.SaveAssets();
            var root = sc.transform.Find(childName);
            if (root == null)
            {
                root = new GameObject(childName).transform;
                Undo.RegisterCreatedObjectUndo(root.gameObject, "Bake cable");
                root.SetParent(sc.transform, false);
            }
            for (int i = root.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(root.GetChild(i).gameObject);
            // AudioSource sul contenitore = modello del ronzio, copiato ogni AudioEvery tratti; il modello resta spento
            var hum = root.GetComponent<AudioSource>();
            if (hum != null) hum.enabled = false;
            for (int sg = 0; sg < segCount; sg++)
            {
                var seg = new GameObject($"Seg_{sg:000}", typeof(MeshFilter), typeof(MeshRenderer));
                Undo.RegisterCreatedObjectUndo(seg, "Bake cable");
                seg.transform.SetParent(root, false);
                SetupRenderer(seg, meshes[sg], mats);
                if (hum != null && sg % AudioEvery == AudioEvery / 2)
                {
                    // la sorgente sta sul centro del tratto, non sull'origine del contenitore
                    var go = new GameObject("Hum"); go.transform.SetParent(seg.transform, false);
                    go.transform.localPosition = meshes[sg].bounds.center;
                    var a = go.AddComponent<AudioSource>(); EditorUtility.CopySerialized(hum, a); a.enabled = true;
                }
            }
            if (root.GetComponent<Deeploration.Environment.LampChain>() == null)
                Undo.AddComponent<Deeploration.Environment.LampChain>(root.gameObject);
            EditorUtility.SetDirty(root.gameObject);
            bakedShape[sc] = Shape(sc);
            return meshes;
        }

        static void SetupRenderer(GameObject go, Mesh mesh, Material[] mats)
        {
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
            EditorUtility.SetDirty(go);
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
