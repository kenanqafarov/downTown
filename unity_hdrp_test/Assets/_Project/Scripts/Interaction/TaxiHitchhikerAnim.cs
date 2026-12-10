using UnityEngine;

namespace DistopiaGames.Stillness.Interaction
{
    /// <summary>
    /// Procedurally animates the static Hitchhiker Guy mesh so he waves his outstretched arm
    /// to hail a taxi, shifts his weight, and looks down the road.
    /// </summary>
    public class TaxiHitchhikerAnim : MonoBehaviour
    {
        [SerializeField] private float waveSpeed = 3.6f;
        [SerializeField] private float waveAngleDeg = 16f;
        [SerializeField] private float headLookDeg = 18f;
        [SerializeField] private float maxAnimDistance = 45f;

        private Mesh _mesh;
        private Vector3[] _baseVerts;
        private Vector3[] _workVerts;
        private float[] _armWeights;
        private float[] _headWeights;
        private float[] _bodyWeights;
        private Camera _cam;
        private float _time;

        private static readonly Vector3 ShoulderPivot = new Vector3(0.0026f, 0.0005f, 0.0126f);
        private static readonly Vector3 NeckPivot     = new Vector3(0.0008f, 0.0005f, 0.0142f);
        private static readonly Vector3 HipPivot      = new Vector3(0.0008f, 0.0005f, 0.0085f);

        private void Awake()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;

            _mesh = Instantiate(mf.sharedMesh);
            _mesh.name = mf.sharedMesh.name + "_Animated";
            mf.sharedMesh = _mesh;

            _baseVerts = _mesh.vertices;
            _workVerts = new Vector3[_baseVerts.Length];
            _armWeights = new float[_baseVerts.Length];
            _headWeights = new float[_baseVerts.Length];
            _bodyWeights = new float[_baseVerts.Length];

            for (int i = 0; i < _baseVerts.Length; i++)
            {
                Vector3 v = _baseVerts[i];
                if (v.z > 0.0082f)
                    _armWeights[i] = Mathf.InverseLerp(0.0024f, 0.0044f, v.x);

                if (v.x < 0.0036f)
                    _headWeights[i] = Mathf.InverseLerp(0.0137f, 0.0147f, v.z);

                _bodyWeights[i] = Mathf.InverseLerp(0.0078f, 0.0125f, v.z);
            }
        }

        private void Update()
        {
            if (_mesh == null || _baseVerts == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && Vector3.SqrMagnitude(_cam.transform.position - transform.position) > maxAnimDistance * maxAnimDistance)
                return;

            _time += Time.deltaTime;

            // Natural taxi-hailing wave envelope: active wave bursts with brief waiting pauses
            float burst = Mathf.Clamp01(Mathf.Sin(_time * 0.65f) * 0.85f + 0.55f);
            float armUpDown = Mathf.Sin(_time * waveSpeed) * waveAngleDeg * burst;
            float armFwdBack = Mathf.Cos(_time * waveSpeed * 0.5f) * 5.5f * burst;
            Quaternion armRot = Quaternion.Euler(0f, -armUpDown, armFwdBack);

            float headYaw = Mathf.Sin(_time * 0.85f) * headLookDeg;
            float headPitch = Mathf.Sin(_time * 1.7f) * 4f;
            Quaternion headRot = Quaternion.Euler(headPitch, 0f, headYaw);

            float bodySway = Mathf.Sin(_time * 1.2f) * 1.8f;
            Quaternion bodyRot = Quaternion.Euler(bodySway, 0f, 0f);

            for (int i = 0; i < _baseVerts.Length; i++)
            {
                Vector3 v = _baseVerts[i];

                float bw = _bodyWeights[i];
                if (bw > 0.001f)
                {
                    Vector3 rotated = HipPivot + bodyRot * (v - HipPivot);
                    v = Vector3.Lerp(v, rotated, bw);
                }

                float aw = _armWeights[i];
                if (aw > 0.001f)
                {
                    Vector3 rotated = ShoulderPivot + armRot * (v - ShoulderPivot);
                    v = Vector3.Lerp(v, rotated, aw);
                }

                float hw = _headWeights[i];
                if (hw > 0.001f)
                {
                    Vector3 rotated = NeckPivot + headRot * (v - NeckPivot);
                    v = Vector3.Lerp(v, rotated, hw);
                }

                _workVerts[i] = v;
            }

            _mesh.vertices = _workVerts;
        }
    }
}
