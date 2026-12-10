using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UltraRealism.CameraSystem
{
    /// <summary>
    /// Phase 8: Switches between Gameplay Cam (~35mm / 38 deg) and Cinematic Cam (~42mm / 32 deg,
    /// low 0.9m handheld sway + shallow DoF) with V, and Photo Mode with P.
    /// </summary>
    public class CinematicCameraDirector : MonoBehaviour
    {
        [SerializeField] private Volume globalVolume;
        [SerializeField] private Vector3 cinematicPos = new Vector3(1.8f, 0.95f, 5.4f);
        [SerializeField] private Vector3 cinematicTarget = new Vector3(4.1f, 1.45f, -2.0f);

        private Camera _cam;
        private MonoBehaviour _gtaCam;
        private DepthOfField _dof;
        private bool _cinematicActive;
        private bool _photoMode;
        private float _savedFov = 42f;
        private float _dollyTimer;

        private void Start()
        {
            _cam = Camera.main;
            if (_cam != null)
            {
                _savedFov = _cam.fieldOfView;
                foreach (var mb in _cam.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb != this && mb.GetType().Name.Contains("Camera"))
                    {
                        _gtaCam = mb;
                        break;
                    }
                }
            }
            if (globalVolume == null) globalVolume = FindAnyObjectByType<Volume>();
            if (globalVolume != null && globalVolume.sharedProfile != null)
            {
                if (!globalVolume.sharedProfile.TryGet(out _dof))
                    _dof = globalVolume.sharedProfile.Add<DepthOfField>(true);
                _dof.mode.Override(DepthOfFieldMode.Bokeh);
                _dof.active = false;
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.vKey.wasPressedThisFrame)
                ToggleCinematic();

            if (kb.pKey.wasPressedThisFrame)
                TogglePhotoMode();

            if (_cinematicActive && _cam != null && !_photoMode)
            {
                _dollyTimer += Time.deltaTime;
                Vector3 sway = new Vector3(
                    Mathf.Sin(_dollyTimer * 1.1f) * 0.04f,
                    Mathf.Cos(_dollyTimer * 0.8f) * 0.03f,
                    Mathf.Sin(_dollyTimer * 0.25f) * 0.35f
                );
                _cam.transform.position = cinematicPos + sway;
                _cam.transform.LookAt(cinematicTarget);
            }
        }

        public void ToggleCinematic()
        {
            _cinematicActive = !_cinematicActive;
            if (_gtaCam != null) _gtaCam.enabled = !_cinematicActive;
            if (_cam != null)
            {
                if (_cinematicActive)
                {
                    _savedFov = _cam.fieldOfView;
                    _cam.fieldOfView = 32f; // ~42mm
                }
                else
                {
                    _cam.fieldOfView = _savedFov;
                }
            }
            if (_dof != null)
            {
                _dof.active = _cinematicActive;
                _dof.focusDistance.Override(4.5f);
                _dof.aperture.Override(2.0f);
            }
        }

        public void TogglePhotoMode()
        {
            _photoMode = !_photoMode;
            Time.timeScale = _photoMode ? 0f : 1f;
            if (_photoMode)
            {
                string dir = Path.Combine(Application.dataPath, "_UltraRealism/Captures");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, $"Photo_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                ScreenCapture.CaptureScreenshot(file, 1);
            }
        }
    }
}
