using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Story
{
    public enum StoryNPCRole
    {
        Nermin_Bench,
        Resad_Table,
        Murad_Door
    }

    /// <summary>
    /// Porch NPC with subtle procedural idle motion, E-key dialogue box, and story progression hooks.
    /// </summary>
    public class StoryNPC : MonoBehaviour
    {
        [System.Serializable]
        public struct Line
        {
            public string speaker;
            [TextArea(2, 3)] public string text;
        }

        [SerializeField] private StoryNPCRole role;
        [SerializeField] private string displayName = "NPC";
        [SerializeField] private float interactRange = 3.0f;
        [SerializeField] private Line[] initialLines;
        [SerializeField] private Line[] followUpLines;

        private Transform _player;
        private Vector3 _basePos;
        private Quaternion _baseRot;
        private bool _inRange;
        private bool _inDialogue;
        private int _lineIdx;
        private float _visibleChars;
        private bool _hasTalkedOnce;
        private Line[] _activeLines;

        private Texture2D _bgTex;
        private Texture2D _borderTex;
        private GUIStyle _nameStyle;
        private GUIStyle _textStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _promptStyle;

        public bool IsInDialogue => _inDialogue;

        public void Configure(StoryNPCRole npcRole, string nameLabel, Line[] firstLines, Line[] secondLines)
        {
            role = npcRole;
            displayName = nameLabel;
            initialLines = firstLines;
            followUpLines = secondLines;
        }

        private void Awake()
        {
            _basePos = transform.position;
            _baseRot = transform.rotation;
        }

        private void Update()
        {
            // Subtle breathing / idle sway without drifting
            float bob = Mathf.Sin(Time.time * 1.4f + _basePos.x) * 0.012f;
            transform.position = _basePos + Vector3.up * bob;

            if (_player == null)
            {
                var pGo = GameObject.Find("Player");
                if (pGo != null) _player = pGo.transform;
            }

            if (_player == null || !_player.gameObject.activeInHierarchy)
            {
                _inRange = false;
                return;
            }

            float dist = Vector3.Distance(_player.position, _basePos);
            _inRange = dist <= interactRange;

            if (_inRange && !_inDialogue)
            {
                Vector3 dir = (_player.position - _basePos);
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 3.5f);
                }
            }
            else if (!_inRange)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, _baseRot, Time.deltaTime * 2.5f);
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (_inDialogue)
            {
                if (_activeLines == null || _activeLines.Length == 0) { EndDialogue(); return; }
                string full = _activeLines[_lineIdx].text;
                _visibleChars = Mathf.Min(full.Length, _visibleChars + 42f * Time.deltaTime);

                if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                {
                    if (_visibleChars < full.Length - 1)
                    {
                        _visibleChars = full.Length;
                    }
                    else
                    {
                        _lineIdx++;
                        _visibleChars = 0f;
                        if (_lineIdx >= _activeLines.Length)
                            EndDialogue();
                    }
                }
                else if (kb.escapeKey.wasPressedThisFrame)
                {
                    EndDialogue();
                }
            }
            else if (_inRange && kb.eKey.wasPressedThisFrame)
            {
                var dir = StoryDirector.Instance;
                if (dir != null && dir.IsBusy) return;
                StartDialogue();
            }
        }

        private void StartDialogue()
        {
            var dir = StoryDirector.Instance;
            // Murad gives lighter-completion dialogue if player already picked up lighter
            if (role == StoryNPCRole.Murad_Door && dir != null && dir.HasLighter && followUpLines != null && followUpLines.Length > 0)
                _activeLines = followUpLines;
            else if (_hasTalkedOnce && followUpLines != null && followUpLines.Length > 0)
                _activeLines = followUpLines;
            else
                _activeLines = initialLines;

            if (_activeLines == null || _activeLines.Length == 0) return;
            _inDialogue = true;
            _lineIdx = 0;
            _visibleChars = 0f;
            if (dir != null) dir.SetExternalDialogueActive(true);
        }

        private void EndDialogue()
        {
            _inDialogue = false;
            _hasTalkedOnce = true;
            var dir = StoryDirector.Instance;
            if (dir != null)
            {
                dir.SetExternalDialogueActive(false);
                dir.OnNPCDialogueFinished(role);
            }
        }

        private void EnsureStyles()
        {
            if (_bgTex == null)
            {
                _bgTex = new Texture2D(1, 1);
                _bgTex.SetPixel(0, 0, new Color(0.06f, 0.07f, 0.10f, 0.92f));
                _bgTex.Apply();
            }
            if (_borderTex == null)
            {
                _borderTex = new Texture2D(1, 1);
                _borderTex.SetPixel(0, 0, new Color(0.86f, 0.68f, 0.30f, 0.90f));
                _borderTex.Apply();
            }
            if (_nameStyle == null)
            {
                _nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                _nameStyle.normal.textColor = new Color(0.98f, 0.80f, 0.35f);
            }
            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
                _textStyle.normal.textColor = new Color(0.94f, 0.95f, 0.98f);
            }
            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleRight };
                _hintStyle.normal.textColor = new Color(0.70f, 0.76f, 0.85f);
            }
            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _promptStyle.normal.textColor = new Color(1f, 0.92f, 0.65f);
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (!_inDialogue)
            {
                if (_inRange && (StoryDirector.Instance == null || !StoryDirector.Instance.IsBusy))
                {
                    GUI.Box(new Rect(Screen.width * 0.5f - 140f, Screen.height * 0.72f, 280f, 34f), $"[E] Danis — {displayName}", _promptStyle);
                }
                return;
            }

            if (_activeLines == null || _lineIdx >= _activeLines.Length) return;
            var line = _activeLines[_lineIdx];
            int chars = Mathf.Clamp(Mathf.FloorToInt(_visibleChars), 0, line.text.Length);
            string shown = line.text.Substring(0, chars);

            float boxW = Mathf.Min(760f, Screen.width - 80f);
            float boxH = 138f;
            float boxX = (Screen.width - boxW) * 0.5f;
            float boxY = Screen.height - boxH - 28f;

            GUI.DrawTexture(new Rect(boxX - 2f, boxY - 2f, boxW + 4f, boxH + 4f), _borderTex);
            GUI.DrawTexture(new Rect(boxX, boxY, boxW, boxH), _bgTex);
            GUI.Label(new Rect(boxX + 18f, boxY + 12f, boxW - 36f, 28f), line.speaker, _nameStyle);
            GUI.Label(new Rect(boxX + 18f, boxY + 44f, boxW - 36f, 68f), shown, _textStyle);
            GUI.Label(new Rect(boxX + 18f, boxY + boxH - 26f, boxW - 36f, 20f), "[E / Space] Davam et   |   [ESC] Bagla", _hintStyle);
        }
    }
}
