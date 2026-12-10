using System.Collections.Generic;
using UnityEngine;

namespace DistopiaGames.Stillness
{
    /// <summary>
    /// Drives Auto-Rig Pro deform bones procedurally in LateUpdate for Idle, Walk, and Run
    /// using character-relative axes so T-pose bones animate cleanly regardless of bone roll.
    /// </summary>
    public class ProceduralCharacterAnimator : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private float walkReferenceSpeed = 4.2f;
        [SerializeField] private float runReferenceSpeed = 7.0f;
        [SerializeField] private float blendSpeed = 10f;

        private Transform _root;
        private Transform _spine1;
        private Transform _spine2;
        private Transform _neck;
        private Transform _head;
        private Transform _armL;
        private Transform _armR;
        private Transform _forearmL;
        private Transform _forearmR;
        private Transform _thighL;
        private Transform _thighR;
        private Transform _legL;
        private Transform _legR;
        private Transform _footL;
        private Transform _footR;

        private readonly Dictionary<Transform, Quaternion> _bindRot = new Dictionary<Transform, Quaternion>();
        private Vector3 _rootBindPos;
        private float _phase;
        private float _blendMove;
        private float _blendRun;

        private void Awake()
        {
            if (player == null) player = GetComponentInParent<PlayerController>();

            _root = FindBone("root.x");
            _spine1 = FindBone("spine_01.x");
            _spine2 = FindBone("spine_02.x");
            _neck = FindBone("neck.x");
            _head = FindBone("head.x");
            _armL = FindBone("arm_stretch.l");
            _armR = FindBone("arm_stretch.r");
            _forearmL = FindBone("forearm_stretch.l");
            _forearmR = FindBone("forearm_stretch.r");
            _thighL = FindBone("thigh_stretch.l");
            _thighR = FindBone("thigh_stretch.r");
            _legL = FindBone("leg_stretch.l");
            _legR = FindBone("leg_stretch.r");
            _footL = FindBone("foot.l");
            _footR = FindBone("foot.r");

            if (_root != null) _rootBindPos = _root.localPosition;
        }

        private Transform FindBone(string boneName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == boneName)
                {
                    _bindRot[t] = t.localRotation;
                    return t;
                }
            }
            return null;
        }

        private void LateUpdate()
        {
            float speed = player != null ? player.CurrentSpeed : 0f;
            float targetMove = Mathf.Clamp01(speed / Mathf.Max(0.1f, walkReferenceSpeed));
            float targetRun = player != null && player.IsSprinting
                ? Mathf.Clamp01((speed - walkReferenceSpeed * 0.6f) / Mathf.Max(0.1f, runReferenceSpeed - walkReferenceSpeed * 0.6f))
                : 0f;

            _blendMove = Mathf.Lerp(_blendMove, targetMove, 1f - Mathf.Exp(-blendSpeed * Time.deltaTime));
            _blendRun = Mathf.Lerp(_blendRun, targetRun, 1f - Mathf.Exp(-blendSpeed * Time.deltaTime));

            float strideFreq = Mathf.Lerp(7.2f, 11.5f, _blendRun);
            _phase += Time.deltaTime * strideFreq * Mathf.Max(0.25f, _blendMove);

            float sinP = Mathf.Sin(_phase);
            float cosP = Mathf.Cos(_phase);
            float breathe = Mathf.Sin(Time.time * 1.7f);

            Transform refTf = player != null ? player.transform : transform;
            Vector3 wRight = refTf.right;
            Vector3 wForward = refTf.forward;
            Vector3 wUp = refTf.up;

            // 1. Hip bounce & forward lean
            if (_root != null)
            {
                float bobAmp = Mathf.Lerp(0.025f, 0.055f, _blendRun) * _blendMove;
                float bob = (Mathf.Abs(sinP) - 0.5f) * bobAmp;
                _root.localPosition = _rootBindPos + new Vector3(0f, bob, 0f);
            }

            float leanDeg = Mathf.Lerp(4f, 14f, _blendRun) * _blendMove;
            float spineYaw = -sinP * Mathf.Lerp(4f, 8f, _blendRun) * _blendMove;
            ApplyAxisRot(_spine1, wRight, leanDeg * 0.5f + breathe * 1.0f, wUp, spineYaw * 0.5f);
            ApplyAxisRot(_spine2, wRight, leanDeg * 0.5f + breathe * 1.2f, wUp, spineYaw * 0.5f);
            ApplyAxisRot(_neck, wRight, -leanDeg * 0.35f, wUp, -spineYaw * 0.4f);
            ApplyAxisRot(_head, wRight, -leanDeg * 0.25f + breathe * 0.8f, wUp, -spineYaw * 0.3f);

            // 2. Relax arms from T-pose down to sides + swing opposite to legs
            float armSwingAmp = Mathf.Lerp(20f, 48f, _blendRun) * _blendMove;
            float armDownDeg = Mathf.Lerp(68f, 60f, _blendRun);
            float armFwdBase = Mathf.Lerp(5f, 12f, _blendMove);

            ApplyArmRot(_armL, wForward, -armDownDeg, wRight, armFwdBase + sinP * armSwingAmp);
            ApplyArmRot(_armR, wForward, armDownDeg, wRight, armFwdBase - sinP * armSwingAmp);

            float elbowBase = Mathf.Lerp(14f, Mathf.Lerp(26f, 72f, _blendRun), _blendMove);
            float elbowSwingL = Mathf.Max(0f, sinP) * Mathf.Lerp(10f, 22f, _blendRun) * _blendMove;
            float elbowSwingR = Mathf.Max(0f, -sinP) * Mathf.Lerp(10f, 22f, _blendRun) * _blendMove;
            ApplySingleAxis(_forearmL, wRight, -(elbowBase + elbowSwingL));
            ApplySingleAxis(_forearmR, wRight, -(elbowBase + elbowSwingR));

            // 3. Legs: thigh swing + knee bend on lift
            float legAmp = Mathf.Lerp(28f, 52f, _blendRun) * _blendMove;
            float thighL = -sinP * legAmp;
            float thighR = sinP * legAmp;
            ApplySingleAxis(_thighL, wRight, thighL);
            ApplySingleAxis(_thighR, wRight, thighR);

            float kneeMax = Mathf.Lerp(48f, 82f, _blendRun) * _blendMove;
            float kneeL = Mathf.Clamp01(-cosP * 0.7f + 0.35f) * kneeMax;
            float kneeR = Mathf.Clamp01(cosP * 0.7f + 0.35f) * kneeMax;
            ApplySingleAxis(_legL, wRight, kneeL);
            ApplySingleAxis(_legR, wRight, kneeR);

            ApplySingleAxis(_footL, wRight, -thighL * 0.25f - kneeL * 0.3f);
            ApplySingleAxis(_footR, wRight, -thighR * 0.25f - kneeR * 0.3f);
        }

        private void ApplySingleAxis(Transform bone, Vector3 worldAxis, float angleDeg)
        {
            if (bone == null || !_bindRot.TryGetValue(bone, out Quaternion bind)) return;
            bone.localRotation = bind;
            Vector3 localAxis = bone.InverseTransformDirection(worldAxis).normalized;
            bone.localRotation = bind * Quaternion.AngleAxis(angleDeg, localAxis);
        }

        private void ApplyAxisRot(Transform bone, Vector3 axis1, float deg1, Vector3 axis2, float deg2)
        {
            if (bone == null || !_bindRot.TryGetValue(bone, out Quaternion bind)) return;
            bone.localRotation = bind;
            Vector3 la1 = bone.InverseTransformDirection(axis1).normalized;
            Vector3 la2 = bone.InverseTransformDirection(axis2).normalized;
            bone.localRotation = bind * Quaternion.AngleAxis(deg1, la1) * Quaternion.AngleAxis(deg2, la2);
        }

        private void ApplyArmRot(Transform bone, Vector3 rollAxis, float rollDeg, Vector3 pitchAxis, float pitchDeg)
        {
            if (bone == null || !_bindRot.TryGetValue(bone, out Quaternion bind)) return;
            bone.localRotation = bind;
            Vector3 lr = bone.InverseTransformDirection(rollAxis).normalized;
            Vector3 lp = bone.InverseTransformDirection(pitchAxis).normalized;
            bone.localRotation = bind * Quaternion.AngleAxis(pitchDeg, lp) * Quaternion.AngleAxis(rollDeg, lr);
        }
    }
}
