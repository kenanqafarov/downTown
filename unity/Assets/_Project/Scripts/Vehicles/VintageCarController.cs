using DistopiaGames.Stillness;
using DistopiaGames.Stillness.Surface;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Vehicles
{
    /// <summary>
    /// Heavy 1500 kg vintage car controller with surface-aware WheelFrictionCurve,
    /// lazy throttle, snow understeer, wheel-rut guidance, headlights, and enter/exit support.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VintageCarController : MonoBehaviour
    {
        [Header("Wheels")]
        [SerializeField] private WheelCollider frontLeft;
        [SerializeField] private WheelCollider frontRight;
        [SerializeField] private WheelCollider rearLeft;
        [SerializeField] private WheelCollider rearRight;
        [SerializeField] private Transform[] wheelMeshes = new Transform[4];

        [Header("Vintage Tuning (1500 kg)")]
        [SerializeField] private float massKg = 1500f;
        [SerializeField] private float maxMotorTorque = 1650f;
        [SerializeField] private float maxBrakeTorque = 2800f;
        [SerializeField] private float maxSteerAngle = 32f;
        [SerializeField] private float throttleRampRate = 1.6f; // lazy vintage throttle
        [SerializeField] private float rutGuidanceStrength = 280f;

        [Header("References")]
        [SerializeField] private SurfaceDetector surfaceDetector;
        [SerializeField] private Light[] headlights = new Light[2];
        [SerializeField] private Light[] taillights = new Light[2];
        [SerializeField] private Transform driverExitPoint;
        [SerializeField] private Transform steeringWheel;
        [SerializeField] private float steeringWheelMaxDeg = 160f;
        [SerializeField] private Transform gasPedal;
        [SerializeField] private Transform brakePedal;
        [SerializeField] private Transform speedoNeedle;
        [SerializeField] private Transform tachNeedle;

        private Quaternion _steeringBaseRot = Quaternion.identity;
        private Quaternion _gasBaseRot = Quaternion.identity;
        private Quaternion _brakeBaseRot = Quaternion.identity;
        private Quaternion _speedoBaseRot = Quaternion.identity;
        private Quaternion _tachBaseRot = Quaternion.identity;
        private float _smoothRpm01;

        [Header("Gullwing Doors")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private float gullwingOpenAngle = 68f;
        [SerializeField] private Vector3 leftHingeLocal = new Vector3(-0.14f, 1.24f, -0.15f);
        [SerializeField] private Vector3 rightHingeLocal = new Vector3(0.14f, 1.24f, -0.15f);

        private Rigidbody _rb;
        private AudioSource _engineAudio;
        private AudioSource _tireAudio;
        private float _currentThrottle;
        private float _currentSteer;
        private float _currentBrake;
        private float _wheelVisualAngle;
        private bool _isOccupied;
        private bool _headlightsOn = false;
        private bool _autopilotActive;
        private float _autoSteer;
        private float _autoThrottle;
        private float _autoBrake;

        private GameObject _playerObj;
        private Camera _mainCam;
        private MonoBehaviour _camFollowScript;
        private bool _nearPlayer;
        private Transform _prevCamParent;
        private Vector3 _prevCamLocalPos;
        private Quaternion _prevCamLocalRot;
        private float _doorAngle;
        private float _targetDoorAngle;
        private bool _pendingEnter;
        private bool _isTransitioning;
        private float _doorCloseDelay;
        private float _camYaw;
        private float _camPitch = 16f;
        private float _camDist = 5.6f;

        public bool IsOccupied => _isOccupied;
        public bool IsDriverPOV { get; set; }
        public float SpeedKmh => _rb != null ? _rb.linearVelocity.magnitude * 3.6f : 0f;
        public SurfaceType CurrentSurface { get; private set; } = SurfaceType.SnowPacked;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = massKg;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0.1f);
            _rb.linearDamping = 0.08f;
            _rb.angularDamping = 0.65f;

            if (surfaceDetector == null)
                surfaceDetector = GetComponent<SurfaceDetector>();

            SetupAudio();
            SetHeadlights(false);
            SetTaillights(false);

            if (steeringWheel != null) _steeringBaseRot = steeringWheel.localRotation;
            if (gasPedal != null) _gasBaseRot = gasPedal.localRotation;
            if (brakePedal != null) _brakeBaseRot = brakePedal.localRotation;
            if (speedoNeedle != null) _speedoBaseRot = speedoNeedle.localRotation;
            if (tachNeedle != null) _tachBaseRot = tachNeedle.localRotation;
        }

        private void SetupAudio()
        {
            _engineAudio = gameObject.AddComponent<AudioSource>();
            _engineAudio.loop = true;
            _engineAudio.spatialBlend = 0.8f;
            _engineAudio.volume = 0.22f;
            _engineAudio.clip = CreateHumClip("VintageEngineHum", 68f);
            _engineAudio.Play();

            _tireAudio = gameObject.AddComponent<AudioSource>();
            _tireAudio.loop = true;
            _tireAudio.spatialBlend = 0.8f;
            _tireAudio.volume = 0f;
            _tireAudio.clip = CreateTireNoiseClip("TireSnowNoise");
            _tireAudio.Play();
        }

        private void Update()
        {
            if (!_isOccupied)
            {
                if (_playerObj == null) _playerObj = GameObject.Find("Player");
                _nearPlayer = _playerObj != null && Vector3.Distance(_playerObj.transform.position, transform.position) <= 4.8f;
            }
            else
            {
                _nearPlayer = false;
            }

            var kb = Keyboard.current;
            if (!_autopilotActive && !_isTransitioning && kb != null)
            {
                if (!_isOccupied && _nearPlayer && !_pendingEnter && kb.fKey.wasPressedThisFrame)
                {
                    StartCoroutine(EnterCarRoutine());
                }
                else if (_isOccupied && (kb.eKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame))
                {
                    StartCoroutine(ExitCarRoutine());
                }
            }

            UpdateGullwingDoors();

            if (_isOccupied && kb != null && (kb.fKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame))
            {
                _headlightsOn = !_headlightsOn;
                SetHeadlights(_headlightsOn);
            }
        }

        private System.Collections.IEnumerator EnterCarRoutine()
        {
            if (_playerObj == null) _playerObj = GameObject.Find("Player");
            if (_playerObj == null) yield break;

            _isTransitioning = true;
            _targetDoorAngle = gullwingOpenAngle;

            var pc = _playerObj.GetComponent<PlayerController>();
            var cc = _playerObj.GetComponent<CharacterController>();
            var anim = _playerObj.GetComponentInChildren<Animator>();
            if (pc != null) pc.enabled = false;
            if (cc != null) cc.enabled = false;

            // Phase 1: Walk to driver door threshold while gullwing lifts
            Vector3 startPos = _playerObj.transform.position;
            Quaternion startRot = _playerObj.transform.rotation;
            Vector3 doorThreshold = transform.TransformPoint(new Vector3(-1.35f, 0.04f, -0.12f));
            Quaternion faceDoor = Quaternion.LookRotation((transform.position - doorThreshold).normalized, Vector3.up);

            float t = 0f;
            while (t < 0.40f)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / 0.40f);
                _playerObj.transform.position = Vector3.Lerp(startPos, doorThreshold, u);
                _playerObj.transform.rotation = Quaternion.Slerp(startRot, faceDoor, u);
                if (anim != null) anim.SetFloat("Speed", 2.4f);
                yield return null;
            }

            // Phase 2: Step & sit into driver seat
            Vector3 seatPos = transform.TransformPoint(new Vector3(-0.34f, 0.18f, -0.12f));
            Quaternion seatRot = transform.rotation;
            Vector3 origScale = _playerObj.transform.localScale;
            Vector3 sitScale = new Vector3(origScale.x, origScale.y * 0.78f, origScale.z);

            t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / 0.45f);
                _playerObj.transform.position = Vector3.Lerp(doorThreshold, seatPos, u);
                _playerObj.transform.rotation = Quaternion.Slerp(faceDoor, seatRot, u);
                _playerObj.transform.localScale = Vector3.Lerp(origScale, sitScale, u);
                if (anim != null) anim.SetFloat("Speed", 0.5f);
                yield return null;
            }

            _playerObj.transform.localScale = origScale;
            if (anim != null) anim.SetFloat("Speed", 0f);

            TryEnterCar();
            _targetDoorAngle = 0f;
            _isTransitioning = false;
        }

        private System.Collections.IEnumerator ExitCarRoutine()
        {
            _isTransitioning = true;
            _isOccupied = false;
            SetHeadlights(false);
            SetTaillights(false);
            _targetDoorAngle = gullwingOpenAngle;

            // Wait briefly for gullwing to lift
            yield return new WaitForSeconds(0.28f);

            if (_playerObj != null)
            {
                var pc = _playerObj.GetComponent<PlayerController>();
                var cc = _playerObj.GetComponent<CharacterController>();
                var anim = _playerObj.GetComponentInChildren<Animator>();
                if (pc != null) pc.enabled = false;
                if (cc != null) cc.enabled = false;

                Vector3 seatPos = transform.TransformPoint(new Vector3(-0.34f, 0.18f, -0.12f));
                Vector3 exitPos = driverExitPoint != null
                    ? driverExitPoint.position
                    : transform.TransformPoint(new Vector3(-1.45f, 0.08f, -0.12f));

                _playerObj.transform.position = seatPos;
                _playerObj.transform.rotation = transform.rotation;
                _playerObj.SetActive(true);

                float t = 0f;
                while (t < 0.40f)
                {
                    t += Time.deltaTime;
                    float u = Mathf.SmoothStep(0f, 1f, t / 0.40f);
                    _playerObj.transform.position = Vector3.Lerp(seatPos, exitPos, u);
                    if (anim != null) anim.SetFloat("Speed", 1.8f);
                    yield return null;
                }

                if (anim != null) anim.SetFloat("Speed", 0f);
                if (cc != null) cc.enabled = true;
                if (pc != null) pc.enabled = true;
            }

            if (_camFollowScript != null)
            {
                _camFollowScript.enabled = true;
                _camFollowScript = null;
            }
            if (_mainCam != null && _prevCamParent != null)
            {
                _mainCam.transform.SetParent(_prevCamParent, false);
                _mainCam.transform.localPosition = _prevCamLocalPos;
                _mainCam.transform.localRotation = _prevCamLocalRot;
            }

            _doorCloseDelay = 0.45f;
            _isTransitioning = false;
        }

        private void UpdateGullwingDoors()
        {
            if (_doorCloseDelay > 0f)
            {
                _doorCloseDelay -= Time.deltaTime;
                if (_doorCloseDelay <= 0f)
                    _targetDoorAngle = 0f;
            }

            if (!Mathf.Approximately(_doorAngle, _targetDoorAngle))
            {
                float next = Mathf.MoveTowards(_doorAngle, _targetDoorAngle, 165f * Time.deltaTime);
                float delta = next - _doorAngle;
                _doorAngle = next;

                if (leftDoor != null)
                    leftDoor.RotateAround(transform.TransformPoint(leftHingeLocal), transform.forward, -delta);
                if (rightDoor != null)
                    rightDoor.RotateAround(transform.TransformPoint(rightHingeLocal), transform.forward, delta);
            }

            if (_pendingEnter && Mathf.Abs(_doorAngle - gullwingOpenAngle) < 2f)
            {
                _pendingEnter = false;
                TryEnterCar();
                _targetDoorAngle = 0f; // close gullwing once seated
            }
        }

        private void LateUpdate()
        {
            if (steeringWheel != null)
            {
                float targetAngle = -_currentSteer * steeringWheelMaxDeg;
                _wheelVisualAngle = Mathf.Lerp(_wheelVisualAngle, targetAngle, Time.deltaTime * 12f);
                steeringWheel.localRotation = _steeringBaseRot * Quaternion.Euler(0f, 0f, _wheelVisualAngle);
            }

            if (gasPedal != null)
            {
                float gasPress = _isOccupied ? Mathf.Clamp01(_currentThrottle) : 0f;
                gasPedal.localRotation = _gasBaseRot * Quaternion.Euler(gasPress * 22f, 0f, 0f);
            }

            if (brakePedal != null)
            {
                float brakePress = _isOccupied ? Mathf.Clamp01(_currentBrake + (_currentThrottle < -0.05f ? -_currentThrottle : 0f)) : 0f;
                brakePedal.localRotation = _brakeBaseRot * Quaternion.Euler(brakePress * 18f, 0f, 0f);
            }

            if (speedoNeedle != null)
            {
                float speed01 = Mathf.Clamp01(SpeedKmh / 240f);
                // 0 km/h at +130 deg, 240 km/h at -130 deg around dial local Z
                float needleZ = Mathf.Lerp(130f, -130f, speed01);
                speedoNeedle.localRotation = _speedoBaseRot * Quaternion.Euler(0f, 0f, needleZ);
            }

            if (tachNeedle != null)
            {
                float idleRpm = _isOccupied ? 0.14f : 0f;
                float speedRpm = Mathf.Clamp01((SpeedKmh % 55f) / 55f) * 0.55f + Mathf.Clamp01(SpeedKmh / 200f) * 0.35f;
                float throttleRev = _isOccupied ? Mathf.Abs(_currentThrottle) * 0.45f : 0f;
                float targetRpm = Mathf.Clamp01(Mathf.Max(idleRpm, Mathf.Min(0.95f, idleRpm + speedRpm + throttleRev)));
                _smoothRpm01 = Mathf.Lerp(_smoothRpm01, targetRpm, Time.deltaTime * 8f);
                float tachZ = Mathf.Lerp(130f, -130f, _smoothRpm01);
                tachNeedle.localRotation = _tachBaseRot * Quaternion.Euler(0f, 0f, tachZ);
            }

            if (_isOccupied && _mainCam != null)
            {
                if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
                {
                    IsDriverPOV = !IsDriverPOV;
                    _camYaw = IsDriverPOV ? 0f : transform.eulerAngles.y;
                    _camPitch = IsDriverPOV ? 2f : 16f;
                }

                var mouse = Mouse.current;
                if (IsDriverPOV)
                {
                    if (mouse != null)
                    {
                        Vector2 delta = mouse.delta.ReadValue();
                        _camYaw = Mathf.Clamp(_camYaw + delta.x * 0.14f, -65f, 65f);
                        _camPitch = Mathf.Clamp(_camPitch - delta.y * 0.12f, -22f, 25f);
                    }
                    if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    {
                        _camYaw = 0f;
                        _camPitch = 2f;
                    }
                    Vector3 seatEye = transform.TransformPoint(new Vector3(-0.28f, 0.97f, -0.18f));
                    _mainCam.nearClipPlane = 0.05f;
                    _mainCam.fieldOfView = 60f;
                    _mainCam.transform.position = seatEye;
                    _mainCam.transform.rotation = transform.rotation * Quaternion.Euler(_camPitch, _camYaw, 0f);
                }
                else
                {
                    if (mouse != null)
                    {
                        Vector2 delta = mouse.delta.ReadValue();
                        _camYaw += delta.x * 0.18f;
                        _camPitch = Mathf.Clamp(_camPitch - delta.y * 0.14f, -6f, 55f);
                        float scroll = mouse.scroll.ReadValue().y;
                        if (Mathf.Abs(scroll) > 0.01f)
                            _camDist = Mathf.Clamp(_camDist - scroll * 0.004f, 2.8f, 10.5f);
                    }

                    if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    {
                        _camYaw = transform.eulerAngles.y;
                        _camPitch = 16f;
                        _camDist = 5.6f;
                    }

                    Quaternion orbitRot = Quaternion.Euler(_camPitch, _camYaw, 0f);
                    Vector3 pivot = transform.position + Vector3.up * 0.95f;
                    Vector3 targetCamPos = pivot - (orbitRot * Vector3.forward) * _camDist;
                    _mainCam.transform.position = Vector3.Lerp(_mainCam.transform.position, targetCamPos, Time.deltaTime * 10f);
                    _mainCam.transform.LookAt(pivot);
                }
            }
        }

        private void FixedUpdate()
        {
            StepPhysics(Time.fixedDeltaTime);
        }

        public void StepPhysics(float dt)
        {
            float targetThrottle = 0f;
            float targetSteer = 0f;
            float targetBrake = 0f;

            if (_autopilotActive)
            {
                targetThrottle = _autoThrottle;
                targetSteer = _autoSteer;
                targetBrake = _autoBrake;
            }
            else if (_isOccupied && Keyboard.current != null)
            {
                var kb = Keyboard.current;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) targetThrottle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) targetThrottle -= 0.7f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) targetSteer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) targetSteer += 1f;
                if (kb.spaceKey.isPressed) targetBrake = 1f;
            }
            else
            {
                targetBrake = 0.6f; // parked handbrake
            }

            // Lazy vintage throttle response
            _currentThrottle = Mathf.MoveTowards(_currentThrottle, targetThrottle, throttleRampRate * dt);
            _currentSteer = Mathf.MoveTowards(_currentSteer, targetSteer, 2.8f * dt);
            _currentBrake = targetBrake;

            UpdateSurfaceFriction();
            ApplyWheelPhysics();
            ApplyRutGuidance();
            UpdateAudio();
            UpdateWheelVisuals();
        }

        public void ForceEnterImmediate(bool driverPov)
        {
            if (_playerObj == null) _playerObj = GameObject.Find("Player");
            if (_playerObj != null) _playerObj.SetActive(false);
            _mainCam = Camera.main;
            if (_mainCam != null)
            {
                _prevCamParent = _mainCam.transform.parent;
                _prevCamLocalPos = _mainCam.transform.localPosition;
                _prevCamLocalRot = _mainCam.transform.localRotation;
                _mainCam.transform.SetParent(null, true);
                foreach (var mb in _mainCam.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.enabled && mb.GetType().Name.Contains("Camera"))
                    {
                        _camFollowScript = mb;
                        _camFollowScript.enabled = false;
                        break;
                    }
                }
            }
            IsDriverPOV = driverPov;
            _camYaw = driverPov ? 0f : transform.eulerAngles.y;
            _camPitch = driverPov ? 2f : 16f;
            _isOccupied = true;
            SetHeadlights(true);
            SetTaillights(true);
        }

        public void SetAutopilotInputs(bool active, float steer, float throttle, float brake)
        {
            _autopilotActive = active;
            _autoSteer = Mathf.Clamp(steer, -1f, 1f);
            _autoThrottle = Mathf.Clamp(throttle, -1f, 1f);
            _autoBrake = Mathf.Clamp01(brake);
        }

        private void UpdateSurfaceFriction()
        {
            if (surfaceDetector == null) return;
            CurrentSurface = surfaceDetector.DetectSurfaceAt(transform.position, out _);
            SurfaceEntry entry = surfaceDetector.Profile != null
                ? surfaceDetector.Profile.GetEntry(CurrentSurface)
                : default;

            float fStiff = surfaceDetector.Profile != null ? entry.tireForwardStiffness : 0.75f;
            float sStiff = surfaceDetector.Profile != null ? entry.tireSidewaysStiffness : 0.68f;

            // Understeer in snow: front tires lose slightly more lateral grip than rear
            ApplyCurve(frontLeft, fStiff, sStiff * 0.88f);
            ApplyCurve(frontRight, fStiff, sStiff * 0.88f);
            ApplyCurve(rearLeft, fStiff, sStiff);
            ApplyCurve(rearRight, fStiff, sStiff);
        }

        private static void ApplyCurve(WheelCollider wc, float fwdStiffness, float sideStiffness)
        {
            if (wc == null) return;
            WheelFrictionCurve fwd = wc.forwardFriction;
            fwd.extremumSlip = 0.45f;
            fwd.extremumValue = 1.0f;
            fwd.asymptoteSlip = 0.9f;
            fwd.asymptoteValue = 0.65f;
            fwd.stiffness = fwdStiffness;
            wc.forwardFriction = fwd;

            WheelFrictionCurve side = wc.sidewaysFriction;
            side.extremumSlip = 0.35f;
            side.extremumValue = 1.0f;
            side.asymptoteSlip = 0.75f;
            side.asymptoteValue = 0.60f;
            side.stiffness = sideStiffness;
            wc.sidewaysFriction = side;
        }

        private void ApplyWheelPhysics()
        {
            float steerDeg = _currentSteer * maxSteerAngle;
            if (frontLeft != null) frontLeft.steerAngle = steerDeg;
            if (frontRight != null) frontRight.steerAngle = steerDeg;

            float torque = _currentThrottle * maxMotorTorque;
            if (rearLeft != null) rearLeft.motorTorque = torque * 0.5f;
            if (rearRight != null) rearRight.motorTorque = torque * 0.5f;

            float brake = _currentBrake * maxBrakeTorque;
            if (frontLeft != null) frontLeft.brakeTorque = brake;
            if (frontRight != null) frontRight.brakeTorque = brake;
            if (rearLeft != null) rearLeft.brakeTorque = brake;
            if (rearRight != null) rearRight.brakeTorque = brake;
        }

        private void ApplyRutGuidance()
        {
            // Gently nudge car toward the nearest main-road rut without locking steering
            float speed = _rb.linearVelocity.magnitude;
            if (speed < 1.2f || Mathf.Abs(_currentSteer) > 0.35f) return;

            float mainZ = 5.5f + Mathf.Sin(transform.position.x * 0.022f) * 14.0f;
            float offset = transform.position.z - mainZ;
            if (Mathf.Abs(offset) > 3.25f) return;

            float targetOffset = offset >= 0f ? 1.1f : -1.1f;
            float err = targetOffset - offset;
            if (Mathf.Abs(err) < 0.75f)
            {
                _rb.AddForce(new Vector3(0f, 0f, err * rutGuidanceStrength), ForceMode.Force);
            }
        }

        private void UpdateAudio()
        {
            float speed = _rb.linearVelocity.magnitude;
            if (_engineAudio != null)
            {
                _engineAudio.pitch = Mathf.Lerp(0.75f, 1.65f, Mathf.Clamp01(speed / 18f) + Mathf.Abs(_currentThrottle) * 0.25f);
            }
            if (_tireAudio != null)
            {
                float surfaceLoudness = CurrentSurface == SurfaceType.Gravel ? 0.35f :
                    (CurrentSurface == SurfaceType.Ice ? 0.22f : 0.28f);
                _tireAudio.volume = Mathf.Clamp01(speed / 12f) * surfaceLoudness;
                _tireAudio.pitch = CurrentSurface == SurfaceType.Ice ? 1.35f : 0.95f;
            }
        }

        private void UpdateWheelVisuals()
        {
            WheelCollider[] cols = { frontLeft, frontRight, rearLeft, rearRight };
            for (int i = 0; i < 4; i++)
            {
                if (cols[i] == null || i >= wheelMeshes.Length || wheelMeshes[i] == null) continue;
                cols[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                wheelMeshes[i].position = pos;
                wheelMeshes[i].rotation = rot;
            }
        }

        private void TryEnterCar()
        {
            if (_playerObj == null) _playerObj = GameObject.Find("Player");
            if (_playerObj == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) _playerObj = pc.gameObject;
            }
            if (_playerObj == null) return;
            if (Vector3.Distance(_playerObj.transform.position, transform.position) > 4.8f) return;

            _playerObj.SetActive(false);
            _mainCam = Camera.main;
            if (_mainCam != null)
            {
                _prevCamParent = _mainCam.transform.parent;
                _prevCamLocalPos = _mainCam.transform.localPosition;
                _prevCamLocalRot = _mainCam.transform.localRotation;
                _mainCam.transform.SetParent(null, true);

                foreach (var mb in _mainCam.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.enabled && mb.GetType().Name.Contains("Camera"))
                    {
                        _camFollowScript = mb;
                        _camFollowScript.enabled = false;
                        break;
                    }
                }
            }
            _camYaw = transform.eulerAngles.y;
            _camPitch = 16f;
            _isOccupied = true;
            SetHeadlights(true);
            SetTaillights(true);
        }

        private void ExitCar()
        {
            _isOccupied = false;
            if (leftDoor != null || rightDoor != null)
            {
                _targetDoorAngle = gullwingOpenAngle;
                _doorCloseDelay = 0.8f;
            }
            if (_playerObj != null)
            {
                Vector3 exitPos = driverExitPoint != null
                    ? driverExitPoint.position
                    : transform.position - transform.right * 2.1f + Vector3.up * 0.4f;
                _playerObj.transform.position = exitPos;
                _playerObj.SetActive(true);
            }
            if (_camFollowScript != null)
            {
                _camFollowScript.enabled = true;
                _camFollowScript = null;
            }
            if (_mainCam != null && _prevCamParent != null)
            {
                _mainCam.transform.SetParent(_prevCamParent, false);
                _mainCam.transform.localPosition = _prevCamLocalPos;
                _mainCam.transform.localRotation = _prevCamLocalRot;
            }
        }

        private void OnGUI()
        {
            // HUD prompts hidden for clean video capture
        }

        public void SetHeadlights(bool on)
        {
            _headlightsOn = on;
            ToggleLightGroup(headlights, on);
        }

        public void SetTaillights(bool on)
        {
            ToggleLightGroup(taillights, on);
        }

        private static void ToggleLightGroup(Light[] group, bool on)
        {
            if (group == null) return;
            for (int i = 0; i < group.Length; i++)
            {
                if (group[i] == null) continue;
                group[i].enabled = on;
                foreach (var r in group[i].GetComponentsInChildren<Renderer>(true))
                    r.enabled = on;
            }
        }

        private static AudioClip CreateHumClip(string name, float freq)
        {
            int sr = 22050;
            int samples = sr;
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f +
                           Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f) * 0.4f;
            }
            AudioClip c = AudioClip.Create(name, samples, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip CreateTireNoiseClip(string name)
        {
            int sr = 22050;
            int samples = sr;
            float[] data = new float[samples];
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float n = Random.value * 2f - 1f;
                prev = Mathf.Lerp(prev, n, 0.35f);
                data[i] = prev * 0.45f;
            }
            AudioClip c = AudioClip.Create(name, samples, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
