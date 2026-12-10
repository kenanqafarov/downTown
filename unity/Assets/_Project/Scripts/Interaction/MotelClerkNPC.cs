using DistopiaGames.Stillness;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Interaction
{
    /// <summary>
    /// Motel desk clerk ("a man") rooted behind the reception counter with procedural writing/talking
    /// arm & head animation, typewriter dialogue box, and static bottom-left 3D head portraits.
    /// </summary>
    public class MotelClerkNPC : MonoBehaviour
    {
        [System.Serializable]
        public struct DialogueLine
        {
            public bool isPlayerSpeaking;
            public string speakerName;
            [TextArea(2, 4)] public string text;
        }

        [Header("Interaction")]
        [SerializeField] private float interactRange = 3.4f;
        [SerializeField] private float charsPerSecond = 38f;

        [Header("Dialogue Lines")]
        [SerializeField] private DialogueLine[] lines = new DialogueLine[]
        {
            new DialogueLine { isPlayerSpeaking = false, speakerName = "Qebulcu", text = "Xos gelmisen... Bu qarda bura qeder nece gelib cixa bildin?" },
            new DialogueLine { isPlayerSpeaking = true,  speakerName = "Sen",     text = "Yol buz baglayib. Masini kenarda saxlayib iceri girdim. Burada kimse var?" },
            new DialogueLine { isPlayerSpeaking = false, speakerName = "Qebulcu", text = "Son qonaqlar iki gun evvel getdi. Qeydiyyat defterinde hele de adlar qalib..." },
            new DialogueLine { isPlayerSpeaking = true,  speakerName = "Sen",     text = "Mesenin icinden sesler gelirdi. Kulek deyil, nese basqa bir sey var." },
            new DialogueLine { isPlayerSpeaking = false, speakerName = "Qebulcu", text = "Qapini bagli saxla. Gece dusende fenerini sondurme, yoxsa seni taparlar." }
        };

        private Transform _player;
        private Transform _playerHead;
        private Transform _npcHead;
        private Transform _armR, _forearmR, _handR;
        private Transform _armL, _forearmL, _handL;

        private Quaternion _baseHeadRot, _baseArmR, _baseForearmR, _baseHandR;
        private Quaternion _baseArmL, _baseForearmL, _baseHandL;
        private Vector3 _anchorPos;
        private Quaternion _anchorRot;

        private bool _inRange;
        private bool _inDialogue;
        private int _lineIndex;
        private float _visibleChars;
        private float _animTime;

        private Camera _portraitCam;
        private Light _portraitLight;
        private RenderTexture _portraitRT;
        private Texture2D _npcPortraitTex;
        private Texture2D _playerPortraitTex;
        private Texture2D _bgTex;
        private Texture2D _borderTex;
        private GUIStyle _nameStyle;
        private GUIStyle _textStyle;
        private GUIStyle _hintStyle;

        public event System.Action OnDialogueCompleted;

        public void SetDialogueLines(DialogueLine[] newLines)
        {
            if (newLines != null && newLines.Length > 0) lines = newLines;
        }

        private void Awake()
        {
            _anchorPos = transform.position;
            _anchorRot = transform.rotation;
            CacheBones();
            SetupPortraitCamera();
        }

        private void Start()
        {
            FindPlayer();
        }

        private void OnDestroy()
        {
            if (_portraitRT != null) _portraitRT.Release();
            if (_npcPortraitTex != null) Destroy(_npcPortraitTex);
            if (_playerPortraitTex != null) Destroy(_playerPortraitTex);
        }

        private void CacheBones()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (_npcHead == null && (n == "head.x" || n == "c_head.x")) _npcHead = t;
                else if (_armR == null && n == "arm.r") _armR = t;
                else if (_forearmR == null && n == "forearm.r") _forearmR = t;
                else if (_handR == null && n == "hand.r") _handR = t;
                else if (_armL == null && n == "arm.l") _armL = t;
                else if (_forearmL == null && n == "forearm.l") _forearmL = t;
                else if (_handL == null && n == "hand.l") _handL = t;
            }

            if (_npcHead != null) _baseHeadRot = _npcHead.localRotation;
            if (_armR != null) _baseArmR = _armR.localRotation;
            if (_forearmR != null) _baseForearmR = _forearmR.localRotation;
            if (_handR != null) _baseHandR = _handR.localRotation;
            if (_armL != null) _baseArmL = _armL.localRotation;
            if (_forearmL != null) _baseForearmL = _forearmL.localRotation;
            if (_handL != null) _baseHandL = _handL.localRotation;
        }

        private void FindPlayer()
        {
            var playerGo = GameObject.Find("Player");
            if (playerGo == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null && pc.gameObject != gameObject) playerGo = pc.gameObject;
            }
            if (playerGo == null) return;

            _player = playerGo.transform;
            foreach (Transform t in _player.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.ToLowerInvariant().Contains("head"))
                {
                    _playerHead = t;
                    if (t.name == "mixamorig:Head") break;
                }
            }
        }

        private void SetupPortraitCamera()
        {
            _portraitRT = new RenderTexture(256, 256, 16);
            _portraitRT.Create();

            var camObj = new GameObject("DialoguePortraitCamera");
            camObj.transform.SetParent(transform, false);
            _portraitCam = camObj.AddComponent<Camera>();
            _portraitCam.targetTexture = _portraitRT;
            _portraitCam.fieldOfView = 28f;
            _portraitCam.nearClipPlane = 0.05f;
            _portraitCam.farClipPlane = 6f;
            _portraitCam.clearFlags = CameraClearFlags.SolidColor;
            _portraitCam.backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);
            _portraitCam.enabled = false;

            var lObj = new GameObject("DialoguePortraitLight");
            lObj.transform.SetParent(camObj.transform, false);
            lObj.transform.localPosition = new Vector3(0.15f, 0.2f, 0f);
            _portraitLight = lObj.AddComponent<Light>();
            _portraitLight.type = LightType.Point;
            _portraitLight.color = new Color(1f, 0.90f, 0.78f);
            _portraitLight.intensity = 1.15f;
            _portraitLight.range = 3.5f;
            _portraitLight.enabled = false;
        }

        private void Update()
        {
            // Keep clerk strictly rooted behind the counter
            transform.position = _anchorPos;
            transform.rotation = _anchorRot;

            if (_player == null) FindPlayer();

            _inRange = _player != null && Vector3.Distance(_player.position, transform.position) <= interactRange;

            if (_inDialogue && !_inRange)
            {
                CloseDialogue();
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || (_inDialogue && kb.spaceKey.wasPressedThisFrame)))
            {
                if (!_inDialogue && _inRange)
                {
                    StartDialogue();
                }
                else if (_inDialogue)
                {
                    AdvanceDialogue();
                }
            }

            if (_inDialogue && lines != null && _lineIndex < lines.Length)
            {
                string full = lines[_lineIndex].text ?? string.Empty;
                if (_visibleChars < full.Length)
                    _visibleChars = Mathf.Min(full.Length, _visibleChars + charsPerSecond * Time.deltaTime);
            }
        }

        private void LateUpdate()
        {
            _animTime += Time.deltaTime;
            bool speakingNow = _inDialogue && lines != null && _lineIndex < lines.Length && !lines[_lineIndex].isPlayerSpeaking;

            if (_inDialogue)
            {
                if (_npcHead != null)
                {
                    float nod = speakingNow ? Mathf.Sin(_animTime * 4.5f) * 4f : Mathf.Sin(_animTime * 1.4f) * 1.5f;
                    _npcHead.localRotation = _baseHeadRot * Quaternion.Euler(-6f + nod, 0f, 0f);
                }
                if (_armR != null)
                    _armR.localRotation = _baseArmR * Quaternion.Euler(-22f, 0f, -12f);
                if (_forearmR != null)
                {
                    float g = speakingNow ? Mathf.Sin(_animTime * 5.5f) * 14f : 0f;
                    _forearmR.localRotation = _baseForearmR * Quaternion.Euler(-38f + g, 0f, 0f);
                }
                if (_armL != null)
                    _armL.localRotation = _baseArmL * Quaternion.Euler(-16f, 0f, 10f);
                if (_forearmL != null)
                {
                    float gL = speakingNow ? Mathf.Cos(_animTime * 4.2f) * 10f : 0f;
                    _forearmL.localRotation = _baseForearmL * Quaternion.Euler(-32f + gL, 0f, 0f);
                }
            }
            else
            {
                if (_npcHead != null)
                {
                    float scan = Mathf.Sin(_animTime * 1.1f) * 3.5f;
                    _npcHead.localRotation = _baseHeadRot * Quaternion.Euler(14f + Mathf.Sin(_animTime * 2.2f) * 2f, scan, 0f);
                }
                if (_armR != null)
                    _armR.localRotation = _baseArmR * Quaternion.Euler(-34f, 8f, -14f);
                if (_forearmR != null)
                {
                    float writeX = Mathf.Sin(_animTime * 6.5f) * 7f;
                    float writeY = Mathf.Cos(_animTime * 13.0f) * 5f;
                    _forearmR.localRotation = _baseForearmR * Quaternion.Euler(-48f + writeX, writeY, 0f);
                }
                if (_handR != null)
                    _handR.localRotation = _baseHandR * Quaternion.Euler(Mathf.Sin(_animTime * 13f) * 8f, 0f, 0f);
                if (_armL != null)
                    _armL.localRotation = _baseArmL * Quaternion.Euler(-28f, -6f, 12f);
                if (_forearmL != null)
                    _forearmL.localRotation = _baseForearmL * Quaternion.Euler(-44f, 0f, 0f);
            }
        }

        private void StartDialogue()
        {
            _inDialogue = true;
            _lineIndex = 0;
            _visibleChars = 0f;
            CaptureStaticPortraits();
        }

        private void AdvanceDialogue()
        {
            if (lines == null || _lineIndex >= lines.Length)
            {
                CloseDialogue();
                return;
            }
            string full = lines[_lineIndex].text ?? string.Empty;
            if (_visibleChars < full.Length - 0.5f)
            {
                _visibleChars = full.Length;
                return;
            }

            _lineIndex++;
            if (_lineIndex >= lines.Length)
            {
                CloseDialogue();
            }
            else
            {
                _visibleChars = 0f;
            }
        }

        private void CloseDialogue()
        {
            _inDialogue = false;
            OnDialogueCompleted?.Invoke();
        }

        private void CaptureStaticPortraits()
        {
            if (_portraitCam == null || _portraitRT == null) return;
            if (_portraitLight != null) _portraitLight.enabled = true;

            if (_npcPortraitTex == null && _npcHead != null)
            {
                Quaternion savedHead = _npcHead.localRotation;
                _npcHead.localRotation = _baseHeadRot;
                _npcPortraitTex = RenderHeadSnapshot(_npcHead, transform);
                _npcHead.localRotation = savedHead;
            }

            if (_playerPortraitTex == null && _playerHead != null && _player != null)
            {
                _playerPortraitTex = RenderHeadSnapshot(_playerHead, _player);
            }

            if (_portraitLight != null) _portraitLight.enabled = false;
        }

        private Texture2D RenderHeadSnapshot(Transform head, Transform rootFwd)
        {
            Vector3 headCenter = head.position + Vector3.up * 0.03f;
            Vector3 camPos = headCenter + rootFwd.forward * 0.85f + rootFwd.right * 0.04f + Vector3.up * 0.01f;
            _portraitCam.transform.position = camPos;
            _portraitCam.transform.LookAt(headCenter);
            _portraitCam.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _portraitRT;
            Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        private void EnsureStyles()
        {
            if (_bgTex == null)
            {
                _bgTex = new Texture2D(1, 1);
                _bgTex.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.08f, 0.88f));
                _bgTex.Apply();
            }
            if (_borderTex == null)
            {
                _borderTex = new Texture2D(1, 1);
                _borderTex.SetPixel(0, 0, new Color(0.75f, 0.58f, 0.30f, 0.9f));
                _borderTex.Apply();
            }
            if (_nameStyle == null)
            {
                _nameStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold
                };
            }
            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    wordWrap = true
                };
                _textStyle.normal.textColor = new Color(0.93f, 0.94f, 0.96f);
            }
            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    alignment = TextAnchor.LowerRight
                };
                _hintStyle.normal.textColor = new Color(0.70f, 0.75f, 0.82f);
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (!_inDialogue)
            {
                return;
            }

            if (lines == null || _lineIndex >= lines.Length) return;
            DialogueLine cur = lines[_lineIndex];

            float boxW = Mathf.Min(820f, Screen.width - 48f);
            float boxH = 148f;
            float boxX = 24f;
            float boxY = Screen.height - boxH - 22f;

            GUI.DrawTexture(new Rect(boxX, boxY, boxW, boxH), _bgTex);
            GUI.DrawTexture(new Rect(boxX, boxY, boxW, 2f), _borderTex);

            float pSize = boxH - 20f;
            float pX = boxX + 10f;
            float pY = boxY + 10f;
            GUI.DrawTexture(new Rect(pX - 2f, pY - 2f, pSize + 4f, pSize + 4f), _borderTex);

            Texture2D portrait = cur.isPlayerSpeaking ? _playerPortraitTex : _npcPortraitTex;
            if (portrait != null)
            {
                GUI.DrawTexture(new Rect(pX, pY, pSize, pSize), portrait, ScaleMode.ScaleToFit, false);
            }

            float textX = pX + pSize + 18f;
            float textW = boxW - (pSize + 42f);
            _nameStyle.normal.textColor = cur.isPlayerSpeaking
                ? new Color(0.55f, 0.82f, 1.0f)
                : new Color(1.0f, 0.78f, 0.38f);
            GUI.Label(new Rect(textX, boxY + 12f, textW, 28f), cur.speakerName, _nameStyle);

            string full = cur.text ?? string.Empty;
            int count = Mathf.Clamp(Mathf.FloorToInt(_visibleChars), 0, full.Length);
            string shown = full.Substring(0, count);
            GUI.Label(new Rect(textX, boxY + 44f, textW, boxH - 68f), shown, _textStyle);

            string hint = (_lineIndex < lines.Length - 1) ? "[E / Space] Davam et" : "[E / Space] Bagla";
            GUI.Label(new Rect(textX, boxY + boxH - 26f, textW, 20f), hint, _hintStyle);
        }
    }
}
