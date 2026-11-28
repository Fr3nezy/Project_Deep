using System.Collections.Generic;
using Deeploration.Creatures;
using UnityEngine;

namespace Deeploration.Environment
{
    /// <summary>
    /// Pubblica come dati globali degli shader i punti in cui il Diver e le creature vicine disturbano l'acqua. I
    /// materiali <c>Deeplonauts/Coral</c> con Retract attivo (vermi tubicoli) ritirano i pennacchi quando il fronte di
    /// un punto li raggiunge, li tengono chiusi finché la sorgente resta lì e li riaprono piano dopo. Il raggio cresce
    /// con la velocità: chi corre chiude anche i cespugli vicini. Solo visivo: nessun evento, nessuno stimolo per le
    /// creature.
    /// Va sul GameObject che si muove con il Diver e ha il pivot ai piedi (<c>PlayerCapsule</c>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TubeWormDisturbance : MonoBehaviour
    {
        /// <summary>Punti totali; deve coincidere con CORAL_TUBEWORM_POINTS in Coral.shader.</summary>
        public const int MaxPoints = 32;

        /// <summary>Punti riservati al Diver (indici 0..DiverPoints-1); il resto va alle creature.</summary>
        public const int DiverPoints = 12;

        private static readonly int PointsId = Shader.PropertyToID("_TubeWormPoints");
        private static readonly int RadiiId = Shader.PropertyToID("_TubeWormRadii");
        private static readonly int EndsId = Shader.PropertyToID("_TubeWormEnds");
        private static readonly int CountId = Shader.PropertyToID("_TubeWormCount");
        private static readonly int TimeId = Shader.PropertyToID("_TubeWormTime");

        [Tooltip("Manager delle creature; se vuoto viene cercato in scena. Senza manager reagisce solo al Diver.")]
        [SerializeField] private CreatureManager creatureManager;

        [Tooltip("Altezza (m) sopra i piedi da cui parte il disturbo del Diver: all'incirca il busto.")]
        [SerializeField, Min(0f)] private float diverHeight = 1f;

        [Tooltip("Raggio (m) del disturbo del Diver fermo o lento.")]
        [SerializeField, Min(0.1f)] private float diverRadius = 2.2f;

        [Tooltip("Raggio (m) del disturbo di una creatura ferma o lenta.")]
        [SerializeField, Min(0.1f)] private float creatureRadius = 2.5f;

        [Tooltip("Metri di raggio in più per ogni m/s di velocità (Diver e creature).")]
        [SerializeField, Min(0f)] private float radiusPerSpeed = 0.8f;

        [Tooltip("Raggio massimo (m) di un punto.")]
        [SerializeField, Min(0.1f)] private float maxRadius = 5f;

        [Tooltip("Distanza minima (m) percorsa da una sorgente prima di un nuovo punto; finché resta entro questa " +
                 "distanza allunga il punto che ha già.")]
        [SerializeField, Min(0.05f)] private float stampSpacing = 1f;

        [Tooltip("Secondi di marcia tra due punti quando la sorgente è veloce: la distanza tra punti diventa " +
                 "velocità × questo valore, così una sorgente non crea più di 1/valore punti al secondo.")]
        [SerializeField, Min(0.05f)] private float spacingPerSpeed = 0.6f;

        [Tooltip("Durata (s) di un punto dopo che la sorgente se ne va: deve coprire ritardo del fronte, ritardo " +
                 "casuale, Hold e Reopen del materiale (con i valori di M_TubeWorm circa 7.3 s). Regola quanti " +
                 "punti al secondo possono creare le creature senza scalzare punti ancora vivi.")]
        [SerializeField, Min(0.1f)] private float pointLifetime = 7.5f;

        [Tooltip("Solo le creature entro questa distanza (m) dal Diver disturbano i tubicoli.")]
        [SerializeField, Min(0f)] private float creatureRange = 30f;

        private struct Source
        {
            public Vector3 lastStamp;
            public int slot;
            public float slotStart;
            public bool hasSlot;
        }

        private readonly Vector4[] points = new Vector4[MaxPoints];
        private readonly float[] radii = new float[MaxPoints];
        private readonly float[] ends = new float[MaxPoints];
        private readonly Dictionary<Creature, Source> creatures = new Dictionary<Creature, Source>();
        private readonly List<Creature> stale = new List<Creature>();
        // Centro e raggio (xyz, w) dei cespugli con Retract: le creature lontane da tutti non usano punti, così
        // un banco di pesci vicino al Diver non consuma il budget.
        private readonly List<Vector4> bushes = new List<Vector4>();
        private Source diver;
        private Vector3 previousFeet;
        private float diverSpeed;
        private float creatureTokens;

        private void OnEnable()
        {
            System.Array.Clear(points, 0, MaxPoints);
            System.Array.Clear(radii, 0, MaxPoints);
            System.Array.Clear(ends, 0, MaxPoints);
            creatureTokens = 1f;
            creatures.Clear();
            previousFeet = transform.position;
            diver = default;
            if (creatureManager == null) creatureManager = FindAnyObjectByType<CreatureManager>();
            CollectBushes();
            Upload();
            Shader.SetGlobalFloat(CountId, MaxPoints);
        }

        private void OnDisable() => Shader.SetGlobalFloat(CountId, 0f);

        private void Update()
        {
            Vector3 feet = transform.position;
            float dt = Time.deltaTime;
            if (dt > 0f)
                diverSpeed = Mathf.Lerp(diverSpeed, (feet - previousFeet).magnitude / dt, 1f - Mathf.Exp(-8f * dt));
            previousFeet = feet;

            Visit(ref diver, feet + Vector3.up * diverHeight, diverRadius, diverSpeed, 0, DiverPoints, false);

            if (creatureManager != null)
            {
                int creatureSlots = MaxPoints - DiverPoints;
                creatureTokens = Mathf.Min(creatureTokens + dt * creatureSlots / pointLifetime, 2f);
                IReadOnlyList<Creature> active = creatureManager.ActiveCreatures;
                float rangeSqr = creatureRange * creatureRange;
                for (int i = 0; i < active.Count; i++)
                {
                    Creature creature = active[i];
                    if (creature == null) continue;
                    Vector3 position = creature.transform.position;
                    if ((position - feet).sqrMagnitude > rangeSqr || !NearBush(position)) continue;
                    creatures.TryGetValue(creature, out Source source);
                    Visit(ref source, position, creatureRadius, creature.Speed, DiverPoints, creatureSlots, true);
                    creatures[creature] = source;
                }

                // Dimentica le creature tornate nel pool, uscite dal raggio o lontane dai cespugli: il loro punto
                // smette di allungarsi e si riapre da solo.
                stale.Clear();
                foreach (KeyValuePair<Creature, Source> known in creatures)
                {
                    Creature c = known.Key;
                    if (c == null || !c.isActiveAndEnabled || (c.transform.position - feet).sqrMagnitude > rangeSqr ||
                        !NearBush(c.transform.position))
                        stale.Add(c);
                }
                for (int i = 0; i < stale.Count; i++) creatures.Remove(stale[i]);
            }

            Upload();
            Shader.SetGlobalFloat(TimeId, Time.time);
        }

        // Allunga il punto della sorgente se non si è spostata abbastanza, altrimenti ne apre uno nuovo nel suo gruppo
        // di slot, riusando lo slot finito da più tempo. Le creature (budgeted) spendono un token per punto: senza token tengono il punto che hanno.
        private void Visit(ref Source source, Vector3 position, float baseRadius, float speed, int first, int length,
            bool budgeted)
        {
            float now = Time.time;
            // shortcut: proprietà dello slot riconosciuta dal tempo di inizio; due sorgenti che prendono lo stesso slot
            // nello stesso frame si confonderebbero (solo con tutto il gruppo occupato).
            bool owns = source.hasSlot && points[source.slot].w == source.slotStart;
            float spacing = Mathf.Max(stampSpacing, speed * spacingPerSpeed);
            if (owns && (position - source.lastStamp).sqrMagnitude < spacing * spacing)
            {
                ends[source.slot] = now;
                return;
            }

            if (budgeted)
            {
                if (creatureTokens < 1f)
                {
                    if (owns) ends[source.slot] = now;
                    return;
                }
                creatureTokens -= 1f;
            }

            // Slot del gruppo finito da più tempo (vuoti prima): un punto ancora allungato da una sorgente presente
            // viene preso solo se tutti lo sono.
            int slot = first;
            for (int i = first + 1; i < first + length; i++)
                if (ends[i] < ends[slot]) slot = i;
            points[slot] = new Vector4(position.x, position.y, position.z, now);
            radii[slot] = Mathf.Min(baseRadius + speed * radiusPerSpeed, maxRadius);
            ends[slot] = now;
            source = new Source { lastStamp = position, slot = slot, slotStart = now, hasSlot = true };
        }

        private void Upload()
        {
            Shader.SetGlobalVectorArray(PointsId, points);
            Shader.SetGlobalFloatArray(RadiiId, radii);
            Shader.SetGlobalFloatArray(EndsId, ends);
        }

        // shortcut: cespugli letti una volta in OnEnable; se un giorno nascono a runtime, serve un registro.
        private void CollectBushes()
        {
            bushes.Clear();
            foreach (LODGroup group in FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
            {
                LOD[] lods = group.GetLODs();
                if (lods.Length == 0 || lods[0].renderers.Length == 0 || lods[0].renderers[0] == null) continue;
                Renderer renderer = lods[0].renderers[0];
                Material material = renderer.sharedMaterial;
                if (material == null || !material.IsKeywordEnabled("_CORAL_RETRACT")) continue;
                Bounds bounds = renderer.bounds;
                Vector3 c = bounds.center;
                bushes.Add(new Vector4(c.x, c.y, c.z, bounds.extents.magnitude + creatureRadius));
            }
        }

        private bool NearBush(Vector3 position)
        {
            for (int i = 0; i < bushes.Count; i++)
            {
                Vector4 b = bushes[i];
                float dx = position.x - b.x, dy = position.y - b.y, dz = position.z - b.z;
                if (dx * dx + dy * dy + dz * dz < b.w * b.w) return true;
            }
            return false;
        }
    }
}
