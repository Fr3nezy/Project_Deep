using System.Collections.Generic;
using Deeploration.Creatures;
using Deeploration.Environment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deeploration.Player
{
    /// <summary>
    /// Idrofono diegetico sul CRT sinistro del casco: raccoglie stimoli, creature e ping
    /// e aggiorna la texture 66x70 tramite <see cref="HydrophoneRaster"/>.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class HelmetHydrophone : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly Color32 AmberInk = new(255, 176, 64, 255);
        private static readonly Color32 RedInk = new(255, 69, 51, 255);

        [Header("Riferimenti")]
        [SerializeField] private HelmetInstruments instruments;
        [SerializeField] private Renderer radarQuad;
        [SerializeField] private CreatureManager creatures;
        [SerializeField] private SonarPing ping;
        [SerializeField] private DiverController diver;
        [SerializeField] private Transform headingSource;
        [SerializeField] private DiverFlashlight flashlight;

        [Header("Profili e avviso")]
        [SerializeField] private CreatureProfile lizardProfile;
        [SerializeField] private CreatureProfile isopodProfile;
        [SerializeField] private Texture2D keyIcon;
        [SerializeField] private string noticeTitle = "TO LISTEN";
        [SerializeField, Min(0.5f)] private float noticeSeconds = 8f;

        [Header("Parametri radar")]
        [SerializeField] private bool unlocked;
        [SerializeField, Min(1f)] private float rangeMeters = 15f;
        [SerializeField, Min(0.5f)] private float buriedRange = 8f;
        [SerializeField, Min(1f)] private float refreshRate = 20f;
        [SerializeField, Min(0.05f)] private float ownNoiseDistance = 0.3f;

        private readonly HydrophoneRaster _raster = new();
        private readonly Color32[] _pixels = new Color32[HydrophoneRaster.Width * HydrophoneRaster.Height];
        private readonly List<Vector2Int> _drawnIsopods = new();
        private readonly Dictionary<Creature, List<Vector3>> _trails = new();

        private Texture2D _texture;
        private MaterialPropertyBlock _block;
        private bool _isOpen;
        private bool _pendingUnlockNotice;
        private float _nextRefreshTime;
        private float _stepWaveStart = -1f;
        private Vector3 _lastDiverPos;
        private bool _hasLastDiverPos;

        public bool IsUnlocked => unlocked;
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (instruments == null) instruments = GetComponentInParent<HelmetInstruments>();
            if (diver == null) diver = FindFirstObjectByType<DiverController>();
            if (flashlight == null) flashlight = FindFirstObjectByType<DiverFlashlight>();
            if (creatures == null) creatures = FindFirstObjectByType<CreatureManager>();
            if (ping == null) ping = FindFirstObjectByType<SonarPing>();
            if (headingSource == null && Camera.main != null) headingSource = Camera.main.transform;

            _texture = new Texture2D(HydrophoneRaster.Width, HydrophoneRaster.Height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            _block = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (diver != null) diver.OnFootstep += HandleFootstep;
        }

        private void OnDisable()
        {
            if (diver != null) diver.OnFootstep -= HandleFootstep;
        }

        private void OnDestroy()
        {
            if (_texture != null)
            {
                Destroy(_texture);
                _texture = null;
            }
        }

        public void Unlock()
        {
            if (unlocked) return;
            unlocked = true;
            _pendingUnlockNotice = true;
        }

        public void SetOpen(bool open)
        {
            if (!unlocked || instruments == null || !instruments.CrtOn) return;
            if (_isOpen == open) return;

            _isOpen = open;
            instruments.SetRadarPage(open);
            if (open)
            {
                ResetState();
                RedrawNow();
            }
        }

        private void HandleFootstep()
        {
            if (_isOpen) _stepWaveStart = Time.time;
        }

        private void ResetState()
        {
            _trails.Clear();
            _stepWaveStart = -1f;
            if (diver != null)
            {
                _lastDiverPos = diver.transform.position;
                _hasLastDiverPos = true;
            }
        }

        // LateUpdate a ordine 150: stimoli già raccolti e camera già mossa.
        private void LateUpdate()
        {
            bool inControl = diver != null && diver.enabled;
            if (_pendingUnlockNotice && inControl && instruments != null && instruments.CrtOn && Time.timeScale > 0f)
            {
                _pendingUnlockNotice = false;
                instruments.ShowNotice(keyIcon, noticeTitle, false, noticeSeconds);
            }

            if (Time.timeScale <= 0f || !unlocked || instruments == null || !instruments.CrtOn)
                return;

            // Senza controllo (sequenze) si blocca solo il tasto: il radar aperto resta vivo.
            bool pressed = inControl && ((Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) ||
                                         (Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame));
            if (pressed) SetOpen(!_isOpen);

            if (_isOpen && radarQuad != null && radarQuad.gameObject.activeInHierarchy && Time.unscaledTime >= _nextRefreshTime)
                RedrawNow();
        }

        private void RedrawNow()
        {
            if (radarQuad == null || _texture == null) return;
            _nextRefreshTime = Time.unscaledTime + 1f / refreshRate;

            Vector3 diverPos = diver != null ? diver.transform.position : transform.position;
            if (_hasLastDiverPos && (diverPos - _lastDiverPos).sqrMagnitude > 25f)
                ResetState();
            _lastDiverPos = diverPos;
            _hasLastDiverPos = true;

            Vector3 forward = headingSource != null ? headingSource.forward : (diver != null ? diver.transform.forward : transform.forward);
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            else forward.Normalize();
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);

            float texelsPerMeter = (HydrophoneRaster.Width * 0.5f) / rangeMeters;
            float lizardHearing = lizardProfile != null ? lizardProfile.hearingSensitivity : 1f;

            _raster.Clear();
            float ownNoiseRadius = 0f;

            if (creatures != null)
            {
                var stimuli = creatures.Stimuli;
                for (int i = 0; i < stimuli.Count; i++)
                {
                    CreatureStimulus s = stimuli[i];
                    if (s.Category != StimulusCategory.Noise) continue;

                    if (s.FromPlayer)
                    {
                        if (creatures.IsPlayerNoiseMasked(s.Position)) continue;
                        if (Vector3.Distance(s.Position, diverPos) <= ownNoiseDistance)
                        {
                            if (s.Radius > ownNoiseRadius) ownNoiseRadius = s.Radius;
                        }
                        else
                        {
                            Vector2Int p = Project(s.Position, diverPos, right, forward, texelsPerMeter);
                            _raster.DrawRemoteNoise(p.x, p.y, s.Radius * lizardHearing * texelsPerMeter, Time.time);
                        }
                    }
                }
            }

            float ownNoiseTexels = ownNoiseRadius * lizardHearing * texelsPerMeter;
            _raster.DrawNoise(ownNoiseTexels, 0.85f);

            if (_stepWaveStart >= 0f)
            {
                float u = (Time.time - _stepWaveStart) / 0.3f; // deve arrivare al bordo prima del passo dopo, anche in corsa
                if (u < 1f) _raster.DrawStepWave(ownNoiseTexels, u);
                else _stepWaveStart = -1f;
            }

            // Covering è solo temporale: l'onda vale solo se il sub è davvero sotto la copertura.
            if (ping != null && ping.Covering && creatures != null && creatures.IsPlayerNoiseMasked(diverPos))
            {
                Vector3 toTower = ping.transform.position - diverPos;
                toTower.y = 0f;
                float ox = 0f, oy = 33f;
                if (toTower.sqrMagnitude >= 0.01f)
                {
                    toTower.Normalize();
                    ox = Vector3.Dot(toTower, right) * 33f;
                    oy = Vector3.Dot(toTower, forward) * 33f;
                }
                _raster.DrawPingWave(ox, oy, ping.CoverProgress);
            }

            if (creatures != null)
            {
                _drawnIsopods.Clear();
                var list = creatures.ActiveCreatures;
                // Prima tutti gli aloni, poi le icone: così un alone non cancella un'altra icona.
                for (int i = 0; i < list.Count; i++)
                {
                    Creature c = list[i];
                    if (c == null || !c.isActiveAndEnabled || lizardProfile == null || !ReferenceEquals(c.Profile, lizardProfile)) continue;
                    Vector3 d = c.transform.position - diverPos;
                    d.y = 0f;
                    if (IsBuried(c) && d.sqrMagnitude > buriedRange * buriedRange) continue;
                    Vector2Int p = Project(c.transform.position, diverPos, right, forward, texelsPerMeter);
                    _raster.ClearHex(p.x, p.y, 8.5f);
                }

                var noises = creatures.Stimuli;
                for (int i = 0; i < noises.Count; i++)
                {
                    CreatureStimulus s = noises[i];
                    if (s.Category != StimulusCategory.Noise || s.FromPlayer || lizardProfile == null || !ReferenceEquals(s.OnlySpecies, lizardProfile)) continue;
                    Vector2Int p = Project(s.Position, diverPos, right, forward, texelsPerMeter);
                    _raster.DrawLure(p.x, p.y, Time.time);
                }

                for (int i = 0; i < list.Count; i++)
                {
                    Creature c = list[i];
                    if (c == null || !c.isActiveAndEnabled) continue;

                    if (isopodProfile != null && ReferenceEquals(c.Profile, isopodProfile))
                    {
                        if (c.Swallowed) continue;
                        Vector2Int p = Project(c.transform.position, diverPos, right, forward, texelsPerMeter);
                        if (!IsNearDrawnIsopod(p))
                        {
                            _drawnIsopods.Add(p);
                            _raster.DrawIsopod(p.x, p.y, 0.9f);
                        }
                    }
                    else if (lizardProfile != null && ReferenceEquals(c.Profile, lizardProfile))
                    {
                        Vector3 pos = c.transform.position;
                        Vector2Int p = Project(pos, diverPos, right, forward, texelsPerMeter);
                        bool buried = IsBuried(c);
                        bool heard = IsLizardHearing(pos, lizardHearing);
                        bool blinkOn = Mathf.Sin(Time.time * 10f) > 0f;

                        if (buried)
                        {
                            _trails.Remove(c);
                            Vector3 xz = pos - diverPos;
                            xz.y = 0f;
                            if (xz.sqrMagnitude <= buriedRange * buriedRange && (!heard || blinkOn))
                                _raster.DrawBuriedLizard(p.x, p.y, Time.time / 1.6f);
                        }
                        else
                        {
                            UpdateAndDrawTrail(c, pos, diverPos, right, forward, texelsPerMeter);
                            float v = heard ? (blinkOn ? 1f : 0.45f) : 0.95f;
                            _raster.DrawLizard(p.x, p.y, v);
                        }
                    }
                }
            }

            _raster.DrawPlayer();

            Color32 ink = flashlight != null && flashlight.CurrentMode == FlashlightMode.Red ? RedInk : AmberInk;
            _raster.WritePixels(_pixels, new Color32(255, 255, 255, 255));
            _texture.SetPixels32(_pixels);
            _texture.Apply(false, false);

            radarQuad.GetPropertyBlock(_block);
            _block.SetTexture(BaseMapId, _texture);
            _block.SetColor(BaseColorId, ink);
            radarQuad.SetPropertyBlock(_block);
        }

        private static bool IsBuried(Creature c) =>
            c.Ambush != null && (c.Ambush.Phase == AmbushPhase.Buried || c.Ambush.IsShuffling);

        private bool IsNearDrawnIsopod(Vector2Int p)
        {
            for (int i = 0; i < _drawnIsopods.Count; i++)
            {
                Vector2Int d = _drawnIsopods[i] - p;
                if (d.x * d.x + d.y * d.y < 64) return true; // sotto 8 texel le icone si fonderebbero
            }
            return false;
        }

        private void UpdateAndDrawTrail(Creature c, Vector3 pos, Vector3 diverPos, Vector3 right, Vector3 forward, float texelsPerMeter)
        {
            if (!_trails.TryGetValue(c, out List<Vector3> trail))
            {
                trail = new List<Vector3>(3);
                _trails[c] = trail;
            }

            if (trail.Count == 0 || (pos - trail[trail.Count - 1]).sqrMagnitude >= 1.44f)
            {
                if (trail.Count >= 3) trail.RemoveAt(0);
                trail.Add(pos);
            }

            // L'ultimo punto è quasi sotto l'icona: si disegnano solo i due precedenti.
            for (int i = 0; i < trail.Count - 1; i++)
            {
                Vector2Int p = Project(trail[i], diverPos, right, forward, texelsPerMeter);
                _raster.DrawTrail(p.x, p.y, i == trail.Count - 2 ? 0.45f : 0.28f);
            }
        }

        private bool IsLizardHearing(Vector3 lizardPos, float sensitivity)
        {
            if (creatures == null) return false;
            var stimuli = creatures.Stimuli;
            for (int i = 0; i < stimuli.Count; i++)
            {
                CreatureStimulus s = stimuli[i];
                if (s.Category != StimulusCategory.Noise) continue;
                if (s.FromPlayer && creatures.IsPlayerNoiseMasked(s.Position)) continue;
                if (!s.FromPlayer && (lizardProfile == null || !ReferenceEquals(s.OnlySpecies, lizardProfile))) continue;

                Vector3 d = s.Position - lizardPos;
                d.y = 0f;
                float reach = s.Radius * sensitivity;
                if (d.sqrMagnitude <= reach * reach) return true;
            }
            return false;
        }

        private static Vector2Int Project(Vector3 worldPos, Vector3 diverPos, Vector3 right, Vector3 forward, float texelsPerMeter)
        {
            Vector3 d = worldPos - diverPos;
            d.y = 0f;
            int x = Mathf.RoundToInt(Vector3.Dot(d, right) * texelsPerMeter);
            int y = Mathf.RoundToInt(Vector3.Dot(d, forward) * texelsPerMeter);
            return new Vector2Int(x, y);
        }
    }
}
