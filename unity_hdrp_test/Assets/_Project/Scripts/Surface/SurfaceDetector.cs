using System.Collections.Generic;
using DistopiaGames.Stillness;
using UnityEngine;

namespace DistopiaGames.Stillness.Surface
{
    /// <summary>
    /// Detects the active terrain/collider surface under feet or wheels,
    /// drives procedural surface-matched footsteps, and applies snow/ice speed & slip modifiers.
    /// </summary>
    public class SurfaceDetector : MonoBehaviour
    {
        [SerializeField] private SurfaceProfileSO profile;
        [SerializeField] private bool controlPlayerFootsteps = true;
        [SerializeField] private float walkStepInterval = 0.52f;
        [SerializeField] private float sprintStepInterval = 0.34f;

        private Terrain _terrain;
        private TerrainData _terrainData;
        private CharacterController _cc;
        private PlayerController _playerController;
        private AudioSource _footstepSource;
        private float _stepTimer;
        private Vector3 _lastPos;
        private Vector3 _slipVel;

        private static readonly Dictionary<SurfaceType, AudioClip> _clips = new Dictionary<SurfaceType, AudioClip>();
        private static Transform[] _icePuddles;

        public SurfaceType CurrentSurface { get; private set; } = SurfaceType.SnowFresh;
        public bool IsDeepDrift { get; private set; }
        public SurfaceProfileSO Profile => profile;

        private void Awake()
        {
            _terrain = Terrain.activeTerrain;
            if (_terrain != null) _terrainData = _terrain.terrainData;
            _cc = GetComponent<CharacterController>();
            _playerController = GetComponent<PlayerController>();

            if (controlPlayerFootsteps)
            {
                _footstepSource = gameObject.AddComponent<AudioSource>();
                _footstepSource.spatialBlend = 0.25f;
                _footstepSource.playOnAwake = false;
                EnsureClipsGenerated();
            }

            CacheIcePuddles();
            _lastPos = transform.position;
        }

        private static void CacheIcePuddles()
        {
            if (_icePuddles != null) return;
            var root = GameObject.Find("IcePuddles_Root");
            if (root != null)
            {
                int count = root.transform.childCount;
                _icePuddles = new Transform[count];
                for (int i = 0; i < count; i++)
                    _icePuddles[i] = root.transform.GetChild(i);
            }
            else
            {
                _icePuddles = new Transform[0];
            }
        }

        private void Update()
        {
            CurrentSurface = DetectSurfaceAt(transform.position, out bool deepDrift);
            IsDeepDrift = deepDrift;

            if (!controlPlayerFootsteps || _cc == null || _playerController == null)
                return;

            ApplySnowSlowdownAndIceSlip();
            UpdateFootsteps();
        }

        private void ApplySnowSlowdownAndIceSlip()
        {
            Vector3 frameDelta = transform.position - _lastPos;
            frameDelta.y = 0f;
            _lastPos = transform.position;

            SurfaceEntry entry = profile != null ? profile.GetEntry(CurrentSurface) : default;
            float targetMult = profile != null ? entry.playerSpeedMultiplier : 1f;
            if (IsDeepDrift && CurrentSurface == SurfaceType.SnowFresh)
            {
                targetMult = 0.70f; // -30% in deep drifts
            }

            if (_playerController.IsMoving && targetMult < 0.99f && frameDelta.sqrMagnitude > 0.00001f)
            {
                float dragRatio = 1f - targetMult;
                _cc.Move(-frameDelta * dragRatio);
            }

            if (CurrentSurface == SurfaceType.Ice && _playerController.IsMoving)
            {
                float chance = profile != null ? entry.slipChancePerSec : 0.35f;
                if (Random.value < chance * Time.deltaTime)
                {
                    Vector3 side = transform.right * Random.Range(-1.4f, 1.4f) + transform.forward * 0.9f;
                    _slipVel = side;
                }
            }
            else
            {
                _slipVel = Vector3.MoveTowards(_slipVel, Vector3.zero, 4.5f * Time.deltaTime);
            }

            if (_slipVel.sqrMagnitude > 0.001f)
            {
                _cc.Move(_slipVel * Time.deltaTime);
            }
        }

        private void UpdateFootsteps()
        {
            if (!_cc.isGrounded || !_playerController.IsMoving)
            {
                _stepTimer = 0.1f;
                return;
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = _playerController.IsSprinting ? sprintStepInterval : walkStepInterval;
                PlayFootstep(CurrentSurface);
            }
        }

        public void PlayFootstep(SurfaceType surface)
        {
            if (_footstepSource == null) return;
            EnsureClipsGenerated();
            if (_clips.TryGetValue(surface, out AudioClip clip) && clip != null)
            {
                SurfaceEntry entry = profile != null ? profile.GetEntry(surface) : default;
                _footstepSource.pitch = Random.Range(0.90f, 1.12f);
                _footstepSource.volume = profile != null ? entry.footstepVolume : 0.55f;
                _footstepSource.PlayOneShot(clip);
            }
        }

        public SurfaceType DetectSurfaceAt(Vector3 worldPos, out bool isDeepDrift)
        {
            isDeepDrift = false;
            CacheIcePuddles();

            if (_icePuddles != null)
            {
                for (int i = 0; i < _icePuddles.Length; i++)
                {
                    Transform p = _icePuddles[i];
                    if (p == null) continue;
                    Vector3 local = p.InverseTransformPoint(worldPos);
                    if (Mathf.Abs(local.x) <= 0.55f && Mathf.Abs(local.y) <= 0.55f)
                        return SurfaceType.Ice;
                }
            }

            if (Physics.Raycast(worldPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2.0f))
            {
                string n = hit.collider.gameObject.name.ToLowerInvariant();
                if (n.Contains("ice") || n.Contains("creek"))
                    return SurfaceType.Ice;
                if (n.Contains("bridge") || n.Contains("porch") || n.Contains("wood"))
                    return SurfaceType.SnowPacked;
            }

            if (_terrain == null) _terrain = Terrain.activeTerrain;
            if (_terrain != null && _terrainData == null) _terrainData = _terrain.terrainData;
            if (_terrain == null || _terrainData == null) return SurfaceType.SnowFresh;

            Vector3 tPos = _terrain.transform.position;
            Vector3 tSize = _terrainData.size;
            float nx = Mathf.Clamp01((worldPos.x - tPos.x) / tSize.x);
            float nz = Mathf.Clamp01((worldPos.z - tPos.z) / tSize.z);
            int ax = Mathf.Clamp(Mathf.RoundToInt(nx * (_terrainData.alphamapWidth - 1)), 0, _terrainData.alphamapWidth - 1);
            int az = Mathf.Clamp(Mathf.RoundToInt(nz * (_terrainData.alphamapHeight - 1)), 0, _terrainData.alphamapHeight - 1);

            float[,,] alpha = _terrainData.GetAlphamaps(ax, az, 1, 1);
            int layers = alpha.GetLength(2);
            int bestIdx = 0;
            float bestW = -1f;
            for (int i = 0; i < layers; i++)
            {
                if (alpha[0, 0, i] > bestW)
                {
                    bestW = alpha[0, 0, i];
                    bestIdx = i;
                }
            }

            // Layer order from Step C: 0=snow_fresh, 1=snow_compacted_dirty, 2=packed_dirt_gravel, 3=mud_frozen, 4=road_rut_blend
            switch (bestIdx)
            {
                case 0:
                    float mainZ = 5.5f + Mathf.Sin(worldPos.x * 0.022f) * 14.0f;
                    isDeepDrift = Mathf.Abs(worldPos.z - mainZ) > 4.2f;
                    return SurfaceType.SnowFresh;
                case 1:
                case 4:
                    return SurfaceType.SnowPacked;
                case 2:
                    return SurfaceType.Gravel;
                case 3:
                    return SurfaceType.DirtMud;
                default:
                    return SurfaceType.SnowFresh;
            }
        }

        private static void EnsureClipsGenerated()
        {
            if (_clips.Count >= 5) return;
            _clips[SurfaceType.SnowFresh] = BuildClip("FS_SnowFresh", 0.16f, 0.9f, 320f, 0.75f);
            _clips[SurfaceType.SnowPacked] = BuildClip("FS_SnowPacked", 0.12f, 0.35f, 160f, 0.45f);
            _clips[SurfaceType.Ice] = BuildClip("FS_Ice", 0.14f, 0.65f, 920f, 0.90f);
            _clips[SurfaceType.DirtMud] = BuildClip("FS_DirtMud", 0.18f, 0.55f, 130f, 0.35f);
            _clips[SurfaceType.Gravel] = BuildClip("FS_Gravel", 0.15f, 0.85f, 540f, 0.82f);
        }

        private static AudioClip BuildClip(string name, float duration, float noiseAmt, float toneHz, float crispness)
        {
            int sr = 22050;
            int samples = Mathf.RoundToInt(sr * duration);
            float[] data = new float[samples];
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.PI * ((float)i / samples));
                env *= env;
                float n = (Random.value * 2f - 1f) * noiseAmt;
                float tone = Mathf.Sin(2f * Mathf.PI * toneHz * t) * (1f - noiseAmt * 0.6f);
                float raw = (n + tone) * env;
                prev = Mathf.Lerp(prev, raw, crispness);
                data[i] = Mathf.Clamp(prev, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
