using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CinematicVideo
{
    [System.Serializable]
    public struct ShotSpec
    {
        public string name;
        public float durationSec;
        public float fov;
        public float focusDistance;
        public Vector3 startPos;
        public Vector3 endPos;
        public Vector3 startLook;
        public Vector3 endLook;
    }

    public class CinematicDirectorAndRecorder : MonoBehaviour
    {
        [SerializeField] private int width = 1080;
        [SerializeField] private int height = 1920;
        [SerializeField] private int fps = 30;
        [SerializeField] private Volume gradeVolume;
        [SerializeField] private bool autoRenderOnPlay = true;

        public ShotSpec[] shots;
        public bool IsFinished { get; private set; }

        private DepthOfField _dof;

        private void Start()
        {
            if (gradeVolume == null) gradeVolume = FindAnyObjectByType<Volume>();
            if (gradeVolume != null && gradeVolume.sharedProfile != null)
                gradeVolume.sharedProfile.TryGet(out _dof);

            if (autoRenderOnPlay)
                StartCoroutine(RenderAllShotsRoutine());
        }

        public IEnumerator RenderAllShotsRoutine()
        {
            var cam = Camera.main;
            if (cam == null || shots == null || shots.Length == 0)
            {
                IsFinished = true;
                yield break;
            }

            Time.captureFramerate = fps;
            string baseOut = Path.GetFullPath(Path.Combine(Application.dataPath, "../Cinematic/renders"));
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);

            for (int s = 0; s < shots.Length; s++)
            {
                ShotSpec shot = shots[s];
                string shotDir = Path.Combine(baseOut, shot.name);
                Directory.CreateDirectory(shotDir);

                int totalFrames = Mathf.Max(1, Mathf.RoundToInt(shot.durationSec * fps));
                cam.fieldOfView = shot.fov;
                if (_dof != null)
                {
                    _dof.active = true;
                    _dof.focusDistance.Override(shot.focusDistance);
                }

                for (int f = 0; f < totalFrames; f++)
                {
                    float u = totalFrames > 1 ? (float)f / (totalFrames - 1) : 0f;
                    float eased = Mathf.SmoothStep(0f, 1f, u);

                    Vector3 p = Vector3.Lerp(shot.startPos, shot.endPos, eased);
                    Vector3 look = Vector3.Lerp(shot.startLook, shot.endLook, eased);
                    cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation((look - p).normalized, Vector3.up));

                    yield return new WaitForEndOfFrame();

                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(shotDir, $"frame_{f:0000}.png"), tex.EncodeToPNG());
                    RenderTexture.active = prev;
                    cam.targetTexture = null;
                }
            }

            rt.Release();
            Destroy(rt);
            Destroy(tex);
            Time.captureFramerate = 0;
            IsFinished = true;
            Debug.Log("[CinematicRecorder] All 7 shots rendered!");
        }
    }
}
