using UnityEngine;

namespace UltraRealism.Weather
{
    /// <summary>
    /// Maintains a 512x512 top-down snow deformation RenderTexture around the player/car
    /// for footsteps and tyre tracks without per-frame GC allocations.
    /// </summary>
    public class SnowDeformationTracker : MonoBehaviour
    {
        [SerializeField] private float coverageMeters = 40f;
        [SerializeField] private int resolution = 512;

        private RenderTexture _rt;
        private Texture2D _stampTex;
        private Material _blitMat;
        private Transform _player;
        private Transform _car;

        private static readonly int PropTex = Shader.PropertyToID("_SnowDeformTex");
        private static readonly int PropBounds = Shader.PropertyToID("_SnowDeformBounds");

        private void Awake()
        {
            _rt = new RenderTexture(resolution, resolution, 0, RenderTextureFormat.R8);
            _rt.wrapMode = TextureWrapMode.Clamp;
            _rt.Create();

            _stampTex = new Texture2D(16, 16, TextureFormat.R8, false);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float dx = (x - 7.5f) / 7.5f;
                    float dy = (y - 7.5f) / 7.5f;
                    float v = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    _stampTex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            _stampTex.Apply();
            Shader.SetGlobalTexture(PropTex, _rt);
        }

        private void OnDestroy()
        {
            if (_rt != null) _rt.Release();
            if (_stampTex != null) Destroy(_stampTex);
        }

        private void Update()
        {
            if (_player == null)
            {
                var p = GameObject.Find("Player");
                if (p != null) _player = p.transform;
            }
            if (_car == null)
            {
                var c = GameObject.Find("BlackGullwing300SL");
                if (c != null) _car = c.transform;
            }

            Vector3 center = _player != null && _player.gameObject.activeInHierarchy
                ? _player.position
                : (_car != null ? _car.position : Vector3.zero);

            Shader.SetGlobalVector(PropBounds, new Vector4(center.x, center.z, coverageMeters, 0f));

            // Stamp active footprint / tyre positions onto RT cleanly
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, resolution, resolution, 0);
            if (_player != null && _player.gameObject.activeInHierarchy)
                StampWorldPos(center, _player.position, 0.35f);
            if (_car != null)
            {
                StampWorldPos(center, _car.TransformPoint(new Vector3(-0.7f, 0f, 1.3f)), 0.45f);
                StampWorldPos(center, _car.TransformPoint(new Vector3( 0.7f, 0f, 1.3f)), 0.45f);
                StampWorldPos(center, _car.TransformPoint(new Vector3(-0.7f, 0f, -1.0f)), 0.45f);
                StampWorldPos(center, _car.TransformPoint(new Vector3( 0.7f, 0f, -1.0f)), 0.45f);
            }
            GL.PopMatrix();
            RenderTexture.active = prev;
        }

        private void StampWorldPos(Vector3 center, Vector3 worldPos, float radiusM)
        {
            float u = (worldPos.x - center.x) / coverageMeters + 0.5f;
            float v = 1f - ((worldPos.z - center.z) / coverageMeters + 0.5f);
            if (u < 0.02f || u > 0.98f || v < 0.02f || v > 0.98f) return;
            float px = u * resolution;
            float py = v * resolution;
            float sz = (radiusM / coverageMeters) * resolution * 2f;
            Graphics.DrawTexture(new Rect(px - sz * 0.5f, py - sz * 0.5f, sz, sz), _stampTex);
        }
    }
}
