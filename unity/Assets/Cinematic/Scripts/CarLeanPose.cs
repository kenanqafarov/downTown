using UnityEngine;

namespace CinematicVideo
{
    public class CarLeanPose : MonoBehaviour
    {
        private Transform _spine, _spine2, _head, _armL, _foreL, _armR, _foreR, _upLegL, _legL;
        private Quaternion _bSpine, _bSpine2, _bHead, _bArmL, _bForeL, _bArmR, _bForeR, _bUpLegL, _bLegL;
        private bool _cached;
        private float _t;

        public void CacheBones()
        {
            if (_cached) return;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "mixamorig:Spine": _spine = t; _bSpine = t.localRotation; break;
                    case "mixamorig:Spine2": _spine2 = t; _bSpine2 = t.localRotation; break;
                    case "mixamorig:Head": _head = t; _bHead = t.localRotation; break;
                    case "mixamorig:LeftArm": _armL = t; _bArmL = t.localRotation; break;
                    case "mixamorig:LeftForeArm": _foreL = t; _bForeL = t.localRotation; break;
                    case "mixamorig:RightArm": _armR = t; _bArmR = t.localRotation; break;
                    case "mixamorig:RightForeArm": _foreR = t; _bForeR = t.localRotation; break;
                    case "mixamorig:LeftUpLeg": _upLegL = t; _bUpLegL = t.localRotation; break;
                    case "mixamorig:LeftLeg": _legL = t; _bLegL = t.localRotation; break;
                }
            }
            _cached = true;
        }

        private void Awake() => CacheBones();

        private void LateUpdate()
        {
            _t += Time.deltaTime;
            ApplyPose(_t);
        }

        public void ApplyPose(float t)
        {
            CacheBones();
            float breath = Mathf.Sin(t * 1.4f) * 1.4f;
            float headTurn = Mathf.Sin(t * 0.55f) * 7.5f;

            if (_spine != null) _spine.localRotation = _bSpine * Quaternion.Euler(-9f + breath * 0.4f, 0f, 3f);
            if (_spine2 != null) _spine2.localRotation = _bSpine2 * Quaternion.Euler(-5f + breath * 0.6f, 0f, 2f);
            if (_head != null) _head.localRotation = _bHead * Quaternion.Euler(4f, headTurn, -3f);

            if (_armL != null) _armL.localRotation = _bArmL * Quaternion.Euler(14f, 0f, -18f);
            if (_foreL != null) _foreL.localRotation = _bForeL * Quaternion.Euler(0f, 32f, 0f);
            if (_armR != null) _armR.localRotation = _bArmR * Quaternion.Euler(14f, 0f, 18f);
            if (_foreR != null) _foreR.localRotation = _bForeR * Quaternion.Euler(0f, -32f, 0f);

            if (_upLegL != null) _upLegL.localRotation = _bUpLegL * Quaternion.Euler(-16f, 6f, -4f);
            if (_legL != null) _legL.localRotation = _bLegL * Quaternion.Euler(28f, 0f, 0f);
        }
    }
}
