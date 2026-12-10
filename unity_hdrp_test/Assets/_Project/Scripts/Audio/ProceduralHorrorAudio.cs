using UnityEngine;

namespace DistopiaGames.Stillness.Audio
{
    /// <summary>
    /// Synthesizes winter wind, electric neon hum, and surface-aware footsteps procedurally
    /// so atmospheric audio works without external audio assets.
    /// </summary>
    public class ProceduralHorrorAudio : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField, Range(0f, 1f)] private float windVolume = 0.22f;
        [SerializeField, Range(0f, 1f)] private float humVolume = 0.08f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.28f;
        [SerializeField] private float stepIntervalWalk = 0.48f;
        [SerializeField] private float stepIntervalRun = 0.30f;

        private AudioSource _windSource;
        private AudioSource _humSource;
        private AudioSource _sfxSource;
        private AudioClip _snowStepClip;
        private AudioClip _asphaltStepClip;
        private PlayerController _player;
        private float _stepTimer;
        private bool _wasMoving;

        private void Awake()
        {
            if (playerTransform == null)
            {
                var p = GameObject.Find("Player");
                if (p != null) playerTransform = p.transform;
            }
            if (playerTransform != null) _player = playerTransform.GetComponent<PlayerController>();

            _windSource = CreateLoopSource("WindAmbience", windVolume, CreateWindClip());
            _humSource = CreateLoopSource("NeonHum", humVolume, CreateHumClip());
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _snowStepClip = CreateStepClip(true);
            _asphaltStepClip = CreateStepClip(false);
        }

        private void Update()
        {
            if (_player == null) return;
            if (!_player.IsMoving)
            {
                _wasMoving = false;
                _stepTimer = 0.05f;
                return;
            }

            if (!_wasMoving)
            {
                _wasMoving = true;
                PlayFootstep();
            }

            float interval = _player.IsSprinting ? stepIntervalRun : stepIntervalWalk;
            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = interval;
                PlayFootstep();
            }
        }

        private void PlayFootstep()
        {
            if (_sfxSource == null || playerTransform == null) return;
            bool onAsphalt = Physics.Raycast(playerTransform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1.5f)
                && hit.collider != null
                && hit.collider.gameObject.name.Contains("Street");

            _sfxSource.pitch = Random.Range(0.92f, 1.08f);
            _sfxSource.PlayOneShot(onAsphalt ? _asphaltStepClip : _snowStepClip, footstepVolume);
        }

        private AudioSource CreateLoopSource(string label, float vol, AudioClip clip)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = vol;
            src.spatialBlend = 0f;
            src.Play();
            return src;
        }

        private static AudioClip CreateWindClip()
        {
            const int sr = 22050;
            const int len = sr * 3;
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = Random.Range(-1f, 1f);
                lp = lp * 0.96f + white * 0.04f;
                float gust = 0.65f + 0.35f * Mathf.Sin(i / (float)sr * Mathf.PI * 2f / 3f);
                data[i] = lp * gust * 1.4f;
            }
            var clip = AudioClip.Create("ProceduralWind", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHumClip()
        {
            const int sr = 22050;
            const int len = sr;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                data[i] = (Mathf.Sin(t * 120f * Mathf.PI * 2f) * 0.6f + Mathf.Sin(t * 240f * Mathf.PI * 2f) * 0.25f) * 0.35f;
            }
            var clip = AudioClip.Create("ProceduralNeonHum", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateStepClip(bool snow)
        {
            const int sr = 22050;
            int len = sr / 6;
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float env = Mathf.Exp(-i / (len * (snow ? 0.38f : 0.18f)));
                float raw = Random.Range(-1f, 1f);
                lp = snow ? (lp * 0.72f + raw * 0.28f) : (lp * 0.90f + raw * 0.10f);
                data[i] = lp * env;
            }
            var clip = AudioClip.Create(snow ? "StepSnow" : "StepAsphalt", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
