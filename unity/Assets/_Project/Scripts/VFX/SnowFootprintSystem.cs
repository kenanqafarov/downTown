using UnityEngine;

namespace DistopiaGames.Stillness.VFX
{
    /// <summary>
    /// Pooled snow footprint ring-buffer with slope alignment, smooth fade-out, and zero runtime GC allocations.
    /// </summary>
    public class SnowFootprintSystem : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Material footprintMaterial;
        [SerializeField] private int poolSize = 48;
        [SerializeField] private float stepDistance = 0.72f;
        [SerializeField] private float fadeDuration = 10f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Transform[] _pool;
        private Renderer[] _renderers;
        private float[] _spawnTimes;
        private MaterialPropertyBlock _mpb;
        private int _cursor;
        private Vector3 _lastStampPos;
        private bool _leftFoot;

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player != null) _lastStampPos = player.transform.position;

            _pool = new Transform[poolSize];
            _renderers = new Renderer[poolSize];
            _spawnTimes = new float[poolSize];
            _mpb = new MaterialPropertyBlock();

            var container = new GameObject("FootprintPool").transform;
            container.SetParent(transform, false);

            for (int i = 0; i < poolSize; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(quad.GetComponent<Collider>());
                quad.name = $"Footprint_{i}";
                quad.transform.SetParent(container, false);
                quad.transform.localScale = new Vector3(0.18f, 0.34f, 1f);
                quad.SetActive(false);

                var r = quad.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (footprintMaterial != null) r.sharedMaterial = footprintMaterial;

                _pool[i] = quad.transform;
                _renderers[i] = r;
            }
        }

        private void Update()
        {
            if (player == null) return;

            Vector3 p = player.transform.position;
            if (Vector3.Distance(p, _lastStampPos) >= stepDistance)
            {
                _lastStampPos = p;
                StampFootprint(p, player.transform.forward, player.transform.right);
            }

            float now = Time.time;
            for (int i = 0; i < poolSize; i++)
            {
                if (!_pool[i].gameObject.activeSelf) continue;

                float age = now - _spawnTimes[i];
                if (age >= fadeDuration)
                {
                    _pool[i].gameObject.SetActive(false);
                }
                else if (age > fadeDuration * 0.45f)
                {
                    float t = 1f - Mathf.InverseLerp(fadeDuration * 0.45f, fadeDuration, age);
                    _mpb.SetColor(BaseColorId, new Color(1f, 1f, 1f, t * 0.85f));
                    _renderers[i].SetPropertyBlock(_mpb);
                }
            }
        }

        private void StampFootprint(Vector3 playerPos, Vector3 forward, Vector3 right)
        {
            Vector3 offset = right * (_leftFoot ? -0.11f : 0.11f);
            _leftFoot = !_leftFoot;

            if (!Physics.Raycast(playerPos + offset + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 2.0f))
                return;

            Transform fp = _pool[_cursor];
            Renderer rend = _renderers[_cursor];
            _spawnTimes[_cursor] = Time.time;
            _cursor = (_cursor + 1) % poolSize;

            fp.position = hit.point + hit.normal * 0.016f;
            Vector3 flatFwd = Vector3.ProjectOnPlane(forward, hit.normal).normalized;
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = forward;
            fp.rotation = Quaternion.LookRotation(-hit.normal, flatFwd);

            _mpb.SetColor(BaseColorId, new Color(1f, 1f, 1f, 0.85f));
            rend.SetPropertyBlock(_mpb);
            fp.gameObject.SetActive(true);
        }
    }
}
