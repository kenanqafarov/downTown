using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Story
{
    public enum StoryInteractableType
    {
        Guestbook,
        LighterPickup,
        GloveboxKey,
        Room7Door,
        VendingPanel
    }

    /// <summary>
    /// World interactable for story progression (Guestbook, Lighter, Glovebox Key, Room 7 Door, Vending).
    /// </summary>
    public class StoryInteractable : MonoBehaviour
    {
        [SerializeField] private StoryInteractableType interactType;
        [SerializeField] private string promptLabel = "Bax";
        [SerializeField] private float interactRange = 2.8f;
        [SerializeField] private Light room7Light;
        [SerializeField] private Transform room7DoorPivot;

        private Transform _player;
        private bool _inRange;
        private bool _used;
        private bool _doorOpen;
        private float _doorAngle;
        private GUIStyle _promptStyle;

        public StoryInteractableType InteractType => interactType;

        public void Configure(StoryInteractableType type, string label, float range = 2.8f, Light r7Light = null, Transform r7Pivot = null)
        {
            interactType = type;
            promptLabel = label;
            interactRange = range;
            if (r7Light != null) room7Light = r7Light;
            if (r7Pivot != null) room7DoorPivot = r7Pivot;
        }

        private void Update()
        {
            if (_doorOpen && room7DoorPivot != null)
            {
                _doorAngle = Mathf.MoveTowards(_doorAngle, 88f, Time.deltaTime * 110f);
                room7DoorPivot.localRotation = Quaternion.Euler(0f, _doorAngle, 0f);
            }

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

            var director = StoryDirector.Instance;
            if (director != null && director.IsBusy)
            {
                _inRange = false;
                return;
            }

            // Availability rules per story state
            if (!IsAvailableNow(director))
            {
                _inRange = false;
                return;
            }

            _inRange = Vector3.Distance(_player.position, transform.position) <= interactRange;
            if (_inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                TriggerInteraction(director);
            }
        }

        private bool IsAvailableNow(StoryDirector director)
        {
            if (director == null) return !_used;
            switch (interactType)
            {
                case StoryInteractableType.LighterPickup:
                    return !_used && director.CurrentChapter == StoryChapter.Act2_HorrorAwakens;
                case StoryInteractableType.GloveboxKey:
                    return !_used && director.CurrentChapter == StoryChapter.Act3_Room7Mystery;
                case StoryInteractableType.Room7Door:
                    return !_doorOpen && (director.CurrentChapter == StoryChapter.Act3_Room7Mystery || director.CurrentChapter == StoryChapter.Act4_Room7Climax);
                case StoryInteractableType.Guestbook:
                    return director.CurrentChapter >= StoryChapter.Act1_ExploreMotel;
                case StoryInteractableType.VendingPanel:
                    return !_used;
                default:
                    return !_used;
            }
        }

        private void TriggerInteraction(StoryDirector director)
        {
            switch (interactType)
            {
                case StoryInteractableType.Guestbook:
                    director?.InspectGuestbook();
                    break;

                case StoryInteractableType.LighterPickup:
                    _used = true;
                    director?.OnLighterPickedUp();
                    gameObject.SetActive(false);
                    break;

                case StoryInteractableType.GloveboxKey:
                    _used = true;
                    director?.OnGloveboxKeyPickedUp();
                    break;

                case StoryInteractableType.Room7Door:
                    if (director != null && director.HasRoom7Key)
                    {
                        _doorOpen = true;
                        _used = true;
                        if (room7Light != null) room7Light.enabled = true;
                        director.OnRoom7Opened();
                    }
                    else
                    {
                        director?.ShowTransientSubtitle("[Sen]: Qapi kilidlidir. Acar lazimdir...", 2.8f);
                    }
                    break;

                case StoryInteractableType.VendingPanel:
                    _used = true;
                    director?.ShowTransientSubtitle("[Sen]: Icinden kohne bir qehve bankasi dusdu. Tarixi 2 gun evvele aiddir...", 3.5f);
                    break;
            }
        }

        private void OnGUI()
        {
            if (!_inRange) return;
            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(1f, 0.92f, 0.65f);
            }

            string text = $"[E] {promptLabel}";
            if (interactType == StoryInteractableType.Room7Door && StoryDirector.Instance != null && !StoryDirector.Instance.HasRoom7Key)
                text = "[E] Otaq 7 (Kilidli)";

            GUI.Box(new Rect(Screen.width * 0.5f - 150f, Screen.height * 0.72f, 300f, 34f), text, _promptStyle);
        }
    }
}
