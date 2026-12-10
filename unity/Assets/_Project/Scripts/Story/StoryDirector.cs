using System.Collections;
using DistopiaGames.Stillness.AI;
using DistopiaGames.Stillness.Interaction;
using DistopiaGames.Stillness.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DistopiaGames.Stillness.Story
{
    public enum StoryChapter
    {
        Prologue_TaxiDrive,
        Cutscene_ArrivalAtMotel,
        Act1_ExploreMotel,
        Act2_HorrorAwakens,
        Act3_Room7Mystery,
        Act4_Room7Climax,
        Ending_Complete
    }

    public enum StoryEndingType
    {
        None,
        TrueEnding_NightEnded,
        LoopEnding_SnowTracks,
        BadEnding_Guestbook
    }

    /// <summary>
    /// Full GTA San Andreas-style chapter, cutscene, twist, and multi-ending director
    /// implementing the complete "DownTown: Sisdeki Motel" story.
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        public static StoryDirector Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private VintageCarController taxiCar;
        [SerializeField] private Transform motelArrivalMarker;
        [SerializeField] private Transform bridgeEscapeMarker;
        [SerializeField] private Transform room7CameraSpot;
        [SerializeField] private Transform room7LookTarget;
        [SerializeField] private MotelClerkNPC motelClerk;
        [SerializeField] private StalkerAI stalkerAI;
        [SerializeField] private GameObject hitchhikerObj;
        [SerializeField] private bool startInPrologueDriverPOV = true;

        private StoryChapter _chapter = StoryChapter.Prologue_TaxiDrive;
        private StoryEndingType _ending = StoryEndingType.None;
        private bool _inCutscene;
        private bool _externalDialogue;
        private bool _showingGuestbook;
        private bool _hasLighter;
        private bool _hasRoom7Key;
        private bool _radioGlitchPlayed;
        private float _letterboxAlpha;
        private float _endingFadeAlpha;
        private string _subtitleText = "";
        private string _objectiveText = "";
        private string _endingTitle = "";
        private string _endingBody = "";

        private Camera _cam;
        private Coroutine _subRoutine;
        private Texture2D _blackTex;
        private Texture2D _whiteTex;
        private Texture2D _panelBgTex;
        private GUIStyle _subStyle;
        private GUIStyle _objStyle;
        private GUIStyle _bookTitleStyle;
        private GUIStyle _bookBodyStyle;
        private GUIStyle _endingTitleStyle;
        private GUIStyle _endingBodyStyle;

        public StoryChapter CurrentChapter => _chapter;
        public bool HasLighter => _hasLighter;
        public bool HasRoom7Key => _hasRoom7Key;
        public bool IsBusy => _inCutscene || _externalDialogue || _showingGuestbook || _chapter == StoryChapter.Ending_Complete;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _cam = Camera.main;
            if (taxiCar == null) taxiCar = FindAnyObjectByType<VintageCarController>();
            if (motelClerk == null) motelClerk = FindAnyObjectByType<MotelClerkNPC>();
            if (stalkerAI == null) stalkerAI = FindAnyObjectByType<StalkerAI>();

            if (motelClerk != null)
                motelClerk.OnDialogueCompleted += HandleClerkDialogueCompleted;

            if (stalkerAI != null)
                stalkerAI.IsActiveForStory = false;

            if (startInPrologueDriverPOV && taxiCar != null)
            {
                StartCoroutine(PrologueIntroRoutine());
            }
        }

        private IEnumerator PrologueIntroRoutine()
        {
            _chapter = StoryChapter.Prologue_TaxiDrive;
            float startX = -68f;
            float startZ = 5.5f + Mathf.Sin(startX * 0.022f) * 14.0f;
            Terrain t = Terrain.activeTerrain;
            float startY = (t != null ? t.SampleHeight(new Vector3(startX, 0f, startZ)) + t.transform.position.y : 0f) + 0.14f;
            taxiCar.transform.position = new Vector3(startX, startY, startZ);
            float nextZ = 5.5f + Mathf.Sin((startX + 2f) * 0.022f) * 14.0f;
            taxiCar.transform.rotation = Quaternion.LookRotation(new Vector3(2f, 0f, nextZ - startZ).normalized, Vector3.up);

            taxiCar.ForceEnterImmediate(true);
            _inCutscene = false;
            _objectiveText = "Taksi ile qardaki yolla Motelin qarsisina sur  (C: Kamera, F: Faralar)";

            _subtitleText = "[Dispetcer Leyla]: Emil, esidirsen? Qarda yol baglanir. Son musteri kohne Motelin qarsisinda gozleyir.";
            yield return new WaitForSeconds(5.5f);
            if (_chapter == StoryChapter.Prologue_TaxiDrive)
                _subtitleText = "[Sen]: Bu havada kim bu yola cixar ki... Neyse, tez goturub qayidaq.";
            yield return new WaitForSeconds(4.5f);
            if (_chapter == StoryChapter.Prologue_TaxiDrive)
                _subtitleText = "";
        }

        private void Update()
        {
            if (taxiCar == null) return;

            float targetBox = _inCutscene ? 1f : 0f;
            _letterboxAlpha = Mathf.MoveTowards(_letterboxAlpha, targetBox, Time.deltaTime * 2.5f);

            var kb = Keyboard.current;

            if (_showingGuestbook && kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                _showingGuestbook = false;
                return;
            }

            if (_chapter == StoryChapter.Ending_Complete)
            {
                _endingFadeAlpha = Mathf.MoveTowards(_endingFadeAlpha, 1f, Time.deltaTime * 0.7f);
                if (kb != null && kb.rKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
                return;
            }

            // Prologue: halfway radio glitch + arrival check
            if (_chapter == StoryChapter.Prologue_TaxiDrive)
            {
                if (!_radioGlitchPlayed && taxiCar.transform.position.x > -34f)
                {
                    _radioGlitchPlayed = true;
                    StartCoroutine(RadioGlitchRoutine());
                }

                if (motelArrivalMarker != null && Vector3.Distance(taxiCar.transform.position, motelArrivalMarker.position) <= 6.8f)
                {
                    StartCoroutine(ArrivalCutsceneRoutine());
                }
            }
            // Act 1: Entering inside motel or finishing clerk talk transitions to Act 2
            else if (_chapter == StoryChapter.Act1_ExploreMotel)
            {
                var p = GameObject.Find("Player");
                if (p != null && p.activeInHierarchy && p.transform.position.z < -5.8f)
                {
                    // Gentle reminder if they walked in without talking
                }
                if (kb != null && kb.f10Key.wasPressedThisFrame)
                {
                    StartCoroutine(Act2HorrorTransitionRoutine());
                }
            }
            // Act 3 or Act 4: Driving back to the bridge triggers either Loop Ending (early) or True Ending (after Room 7)
            else if ((_chapter == StoryChapter.Act3_Room7Mystery || _chapter == StoryChapter.Act4_Room7Climax) &&
                     taxiCar.IsOccupied && bridgeEscapeMarker != null)
            {
                float distToBridge = Vector3.Distance(taxiCar.transform.position, bridgeEscapeMarker.position);
                if (distToBridge <= 9.0f)
                {
                    if (_chapter == StoryChapter.Act4_Room7Climax)
                        TriggerEnding(StoryEndingType.TrueEnding_NightEnded);
                    else
                        TriggerEnding(StoryEndingType.LoopEnding_SnowTracks);
                }
            }
        }

        private IEnumerator RadioGlitchRoutine()
        {
            _subtitleText = "[Dispetcer (xisiilti)]: ...son musteri... kohne Motelin qarsisinda... iki gun evvel...";
            yield return new WaitForSeconds(4.0f);
            if (_chapter == StoryChapter.Prologue_TaxiDrive)
            {
                _subtitleText = "[Sen]: Bu radio da lap xarab oldu. Anten donub yeqin.";
                yield return new WaitForSeconds(3.2f);
                if (_chapter == StoryChapter.Prologue_TaxiDrive) _subtitleText = "";
            }
        }

        private IEnumerator ArrivalCutsceneRoutine()
        {
            _chapter = StoryChapter.Cutscene_ArrivalAtMotel;
            _inCutscene = true;
            _objectiveText = "";
            if (motelArrivalMarker != null) motelArrivalMarker.gameObject.SetActive(false);

            taxiCar.enabled = false;
            if (_cam == null) _cam = Camera.main;

            Vector3 camStart = taxiCar.transform.TransformPoint(new Vector3(-4.2f, 1.35f, 4.8f));
            Vector3 camEnd = taxiCar.transform.TransformPoint(new Vector3(-3.0f, 1.45f, 2.8f));
            Vector3 lookPos = hitchhikerObj != null
                ? hitchhikerObj.transform.position + Vector3.up * 1.2f
                : (motelArrivalMarker != null ? motelArrivalMarker.position + Vector3.up * 1.2f : taxiCar.transform.position);

            _subtitleText = "[Sen]: Burasi nese cox sakitdir... Musteri de ele bil yerinde donub qalib.";
            float t = 0f;
            while (t < 3.4f)
            {
                t += Time.deltaTime;
                if (_cam != null)
                {
                    _cam.transform.position = Vector3.Lerp(camStart, camEnd, t / 3.4f);
                    _cam.transform.LookAt(lookPos);
                }
                yield return null;
            }

            _subtitleText = "[Musteri Kenan]: Qardas... icerideki qebulcuya bax. Nese duz deyil burada.";
            yield return new WaitForSeconds(3.4f);

            _subtitleText = "[Musteri Kenan]: Men artiq getmisem. Sen oz novbeni yoxla...";
            yield return new WaitForSeconds(3.2f);

            if (hitchhikerObj != null) hitchhikerObj.SetActive(false);

            _subtitleText = "";
            _inCutscene = false;
            taxiCar.enabled = true;
            _chapter = StoryChapter.Act1_ExploreMotel;
            _objectiveText = "Masindan dus (E/G), eyvandakilarla ve iceride Qebulcu Feridle danis";
        }

        private void HandleClerkDialogueCompleted()
        {
            if (_chapter == StoryChapter.Act1_ExploreMotel)
            {
                StartCoroutine(Act2HorrorTransitionRoutine());
            }
        }

        private IEnumerator Act2HorrorTransitionRoutine()
        {
            if (_chapter >= StoryChapter.Act2_HorrorAwakens) yield break;
            _chapter = StoryChapter.Act2_HorrorAwakens;
            _inCutscene = true;

            if (stalkerAI != null) stalkerAI.IsActiveForStory = true;

            _subtitleText = "[Qebulcu Ferid]: Qapini bagla! Gece dusdu... artiq buradan cixmaq asan olmayacaq.";
            yield return new WaitForSeconds(4.2f);
            _subtitleText = "[Sen]: Murad deyirdi ki, alisqani arxadaki zibil qutusunun yaninda dusub. Feneri yandirib baxim.";
            yield return new WaitForSeconds(3.6f);
            _subtitleText = "";
            _inCutscene = false;
            _objectiveText = "Feneri yandir, Motelin arxasindaki zibil qutusunun yanindan Muradin alisqanini tap";
        }

        public void OnLighterPickedUp()
        {
            if (_hasLighter) return;
            _hasLighter = true;
            ShowTransientSubtitle("[Sen]: Bu da Muradin alisqani... Qarda qan izleri var! Tez eyvana qayidim!", 4.2f);
            _objectiveText = "Eyvana qayit ve alisqani Otaq 7 qapisindaki Murada ver (E)";
        }

        public void OnNPCDialogueFinished(StoryNPCRole role)
        {
            if (role == StoryNPCRole.Murad_Door && _chapter == StoryChapter.Act2_HorrorAwakens && _hasLighter)
            {
                AdvanceToAct3();
            }
        }

        private void AdvanceToAct3()
        {
            _chapter = StoryChapter.Act3_Room7Mystery;
            _objectiveText = "Gullwing taksinin elcek qutusunu yoxla (E) ve Qeydiyyat Defterine bax";

            if (motelClerk != null)
            {
                motelClerk.SetDialogueLines(new[]
                {
                    new MotelClerkNPC.DialogueLine { isPlayerSpeaking = true,  speakerName = "Sen",           text = "Bu ne demekdir?! Otaq 7-de menim adim yazilib: 'Emil — 02:14'!" },
                    new MotelClerkNPC.DialogueLine { isPlayerSpeaking = false, speakerName = "Qebulcu Ferid", text = "Men sene dedim — iki gun evvel gelen hec kim buradan cixmayib. Sen de cixmadin." },
                    new MotelClerkNPC.DialogueLine { isPlayerSpeaking = true,  speakerName = "Sen",           text = "Men ele indi masinla geldim!" },
                    new MotelClerkNPC.DialogueLine { isPlayerSpeaking = false, speakerName = "Qebulcu Ferid", text = "Onda niye masininin elcek qutusunda menim otagimin acari var?" }
                });
            }
        }

        public void OnGloveboxKeyPickedUp()
        {
            if (_hasRoom7Key) return;
            _hasRoom7Key = true;
            StartCoroutine(GloveboxTwistRoutine());
        }

        private IEnumerator GloveboxTwistRoutine()
        {
            _subtitleText = "[Sen]: Otaq 7-nin acari... ve 2 gun evvelki tarixli qebz?! Bu nece ola biler?";
            yield return new WaitForSeconds(3.8f);
            _subtitleText = "[Radio (kesik)]: *Diqqet... korpude qeza var... 300SL markali taksi dereye... saat 02:14...*";
            yield return new WaitForSeconds(4.2f);
            _subtitleText = "";
            _objectiveText = "Eyvandaki Otaq 7-nin qapisini ac (E) — ve ya qacmaq ucun korpuye sur";
        }

        public void OnRoom7Opened()
        {
            if (_chapter >= StoryChapter.Act4_Room7Climax) return;
            StartCoroutine(Room7ClimaxCutscene());
        }

        private IEnumerator Room7ClimaxCutscene()
        {
            _chapter = StoryChapter.Act4_Room7Climax;
            _inCutscene = true;
            _objectiveText = "";

            if (_cam == null) _cam = Camera.main;
            Vector3 savedPos = _cam != null ? _cam.transform.position : Vector3.zero;
            Quaternion savedRot = _cam != null ? _cam.transform.rotation : Quaternion.identity;

            if (_cam != null && room7CameraSpot != null && room7LookTarget != null)
            {
                _cam.transform.position = room7CameraSpot.position;
                _cam.transform.LookAt(room7LookTarget.position);
            }

            _subtitleText = "[Diktofon (Kenan)]: *Sur! Korpunun ustu buz baglayib, catmayacagiq—* (suse qirilma sesi)";
            yield return new WaitForSeconds(4.2f);
            _subtitleText = "[Kenan]: Sen meni goturmeye gelmisdin, Emil. Ikımız de o geceden cixa bilmedik.";
            yield return new WaitForSeconds(4.0f);
            _subtitleText = "[Qebulcu Ferid]: Indi sec. Ya burada qalacaqsan, ya da sukanin arxasina qayidib korpunu kececeksen.";
            yield return new WaitForSeconds(4.0f);

            if (_cam != null && savedPos != Vector3.zero)
            {
                _cam.transform.position = savedPos;
                _cam.transform.rotation = savedRot;
            }

            _subtitleText = "";
            _inCutscene = false;
            _objectiveText = "SON SECIM: Gullwing taksiye min (F) ve qarlı yolla korpuden kec!";
        }

        public void InspectGuestbook()
        {
            _showingGuestbook = true;
        }

        public void SetExternalDialogueActive(bool active)
        {
            _externalDialogue = active;
        }

        public void ShowTransientSubtitle(string msg, float duration)
        {
            if (_subRoutine != null) StopCoroutine(_subRoutine);
            _subRoutine = StartCoroutine(TransientSubRoutine(msg, duration));
        }

        private IEnumerator TransientSubRoutine(string msg, float duration)
        {
            _subtitleText = msg;
            yield return new WaitForSeconds(duration);
            if (_subtitleText == msg) _subtitleText = "";
        }

        public void TriggerBadEnding()
        {
            if (_chapter == StoryChapter.Ending_Complete) return;
            TriggerEnding(StoryEndingType.BadEnding_Guestbook);
        }

        public void TriggerEnding(StoryEndingType endingType)
        {
            if (_chapter == StoryChapter.Ending_Complete) return;
            _chapter = StoryChapter.Ending_Complete;
            _ending = endingType;
            _inCutscene = true;
            _subtitleText = "";
            _objectiveText = "";

            if (taxiCar != null) taxiCar.enabled = false;
            if (stalkerAI != null) stalkerAI.IsActiveForStory = false;

            switch (endingType)
            {
                case StoryEndingType.TrueEnding_NightEnded:
                    _endingTitle = "SONLUQ 1 — GECE BITMEDI (ESL SONLUQ)";
                    _endingBody = "Faralar six sisi yarir. Korpunu kecende qirmizi neon arxada sonur, qar dayanir.\nUzaqdan tecili yardim sireni ve urek monitoru sesi esidilir — Emil komadan ayilir.\n\nSaat 02:15. Novbe bitdi.";
                    break;
                case StoryEndingType.LoopEnding_SnowTracks:
                    _endingTitle = "SONLUQ 2 — QARDA IZ (DONGU SONLUGU)";
                    _endingBody = "Heqiqeti acmadan qacmaga calisdin. Sis daha da qalinlasdi, yol bitmedi...\nIrelide yene qirmizi 'MOTEL' neonu gorunur. Radio yeniden xisildayir:\n'Son musteri kohne Motelin qarsisinda gozleyir...'";
                    break;
                case StoryEndingType.BadEnding_Guestbook:
                    _endingTitle = "SONLUQ 3 — QEYDIYYAT DEFTERI (PIS SONLUQ)";
                    _endingBody = "Fener qarin ustunde sondu. Qebulcu Ferid defterin son setrinin altindan xett cekir:\n'Otaq 7 — Emil (02:14 — Cixis yoxdur)'\n\nEyvandaki skamyada indi daha bir kolge oturub.";
                    break;
            }
        }

        private void EnsureStyles()
        {
            if (_blackTex == null)
            {
                _blackTex = new Texture2D(1, 1);
                _blackTex.SetPixel(0, 0, Color.black);
                _blackTex.Apply();
            }
            if (_whiteTex == null)
            {
                _whiteTex = new Texture2D(1, 1);
                _whiteTex.SetPixel(0, 0, Color.white);
                _whiteTex.Apply();
            }
            if (_panelBgTex == null)
            {
                _panelBgTex = new Texture2D(1, 1);
                _panelBgTex.SetPixel(0, 0, new Color(0.08f, 0.07f, 0.06f, 0.95f));
                _panelBgTex.Apply();
            }
            if (_subStyle == null)
            {
                _subStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                _subStyle.normal.textColor = new Color(0.96f, 0.88f, 0.55f);
            }
            if (_objStyle == null)
            {
                _objStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
                _objStyle.normal.textColor = new Color(0.88f, 0.94f, 1.0f);
            }
            if (_bookTitleStyle == null)
            {
                _bookTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _bookTitleStyle.normal.textColor = new Color(0.96f, 0.80f, 0.42f);
            }
            if (_bookBodyStyle == null)
            {
                _bookBodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
                _bookBodyStyle.normal.textColor = new Color(0.92f, 0.90f, 0.85f);
            }
            if (_endingTitleStyle == null)
            {
                _endingTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _endingTitleStyle.normal.textColor = new Color(0.98f, 0.82f, 0.40f);
            }
            if (_endingBodyStyle == null)
            {
                _endingBodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                _endingBodyStyle.normal.textColor = new Color(0.94f, 0.95f, 0.98f);
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (_letterboxAlpha > 0.01f)
            {
                float barH = Screen.height * 0.11f * _letterboxAlpha;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, barH), _blackTex);
                GUI.DrawTexture(new Rect(0f, Screen.height - barH, Screen.width, barH), _blackTex);
            }

            if (!string.IsNullOrEmpty(_subtitleText))
            {
                GUI.Label(new Rect(Screen.width * 0.10f, Screen.height - 96f, Screen.width * 0.80f, 68f), _subtitleText, _subStyle);
            }

            if (!string.IsNullOrEmpty(_objectiveText))
            {
                GUI.Label(new Rect(20f, 18f, Screen.width - 40f, 28f), _objectiveText, _objStyle);
            }

            if (_showingGuestbook)
            {
                float w = 540f, h = 290f;
                float x = (Screen.width - w) * 0.5f, y = (Screen.height - h) * 0.5f;
                GUI.DrawTexture(new Rect(x, y, w, h), _panelBgTex);
                GUI.Label(new Rect(x + 20f, y + 18f, w - 40f, 34f), "MOTEL QEYDIYYAT DEFTERI", _bookTitleStyle);
                string entries =
                    "Otaq 4 — Nermin Q.  (Giris: 2 gun evvel)\n" +
                    "Otaq 5 — Resad M.   (Giris: 2 gun evvel)\n" +
                    "Otaq 6 — Murad E.   (Giris: 2 gun evvel)\n\n" +
                    (_chapter >= StoryChapter.Act3_Room7Mystery
                        ? "Otaq 7 — EMIL (Saat: 02:14 — CIXIS YOXDUR)"
                        : "Otaq 7 — [Qapali — Saat: 02:14]") +
                    "\n\n[E / ESC] Defteri bagla";
                GUI.Label(new Rect(x + 30f, y + 70f, w - 60f, 190f), entries, _bookBodyStyle);
            }

            if (_chapter == StoryChapter.Ending_Complete && _endingFadeAlpha > 0.05f)
            {
                Color prev = GUI.color;
                Texture2D fadeTex = _ending == StoryEndingType.TrueEnding_NightEnded ? _whiteTex : _blackTex;
                GUI.color = new Color(1f, 1f, 1f, _endingFadeAlpha * (_ending == StoryEndingType.TrueEnding_NightEnded ? 0.88f : 0.94f));
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), fadeTex);
                GUI.color = prev;

                if (_ending == StoryEndingType.TrueEnding_NightEnded)
                {
                    _endingTitleStyle.normal.textColor = new Color(0.12f, 0.14f, 0.18f);
                    _endingBodyStyle.normal.textColor = new Color(0.15f, 0.18f, 0.22f);
                }
                else
                {
                    _endingTitleStyle.normal.textColor = new Color(0.98f, 0.82f, 0.40f);
                    _endingBodyStyle.normal.textColor = new Color(0.94f, 0.95f, 0.98f);
                }

                GUI.Label(new Rect(60f, Screen.height * 0.28f, Screen.width - 120f, 50f), _endingTitle, _endingTitleStyle);
                GUI.Label(new Rect(100f, Screen.height * 0.38f, Screen.width - 200f, 220f), _endingBody, _endingBodyStyle);
                GUI.Label(new Rect(100f, Screen.height * 0.72f, Screen.width - 200f, 40f), "[R] Hekayeni yeniden basla", _endingBodyStyle);
            }
        }
    }
}
