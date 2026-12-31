using UnityEngine;

namespace TimeClone.Puzzle
{
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class DoorGate : MonoBehaviour
    {
        public PressureButton[] buttons;
        public bool requireAllButtons = false;
        [Tooltip("Optional Time-Immune key required to unlock this gate (if buttons is empty, opens permanently once key is collected).")]
        public TimeImmuneKey requiredKey;
        public SpriteRenderer lockSealOverlay;
        public AudioClip openSfx;
        public Vector3 openOffset = new Vector3(0f, 1.9f, 0f);
        public float slideSpeed = 8f;
        public Color closedColor = new Color(0.20f, 0.85f, 0.95f, 1f);
        public Color openColor = new Color(0.45f, 1f, 0.80f, 0.30f);
        [Tooltip("Optional glowing rune seal overlay tinted by closed/open color while preserving the stone gate colors.")]
        public SpriteRenderer runeOverlay;

        public bool IsOpen { get; private set; }

        private Vector3 _closedPos;
        private BoxCollider2D _col;
        private SpriteRenderer _sr;
        private AudioSource _audio;
        private bool _wasOpen;

        private void Awake()
        {
            _closedPos = transform.position;
            _col = GetComponent<BoxCollider2D>();
            _sr = GetComponent<SpriteRenderer>();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            if (runeOverlay != null)
            {
                _sr.color = Color.white;
                runeOverlay.color = closedColor;
            }
            else
            {
                _sr.color = closedColor;
            }
        }

        private void Update()
        {
            bool hasKey = requiredKey == null || requiredKey.IsCollected;
            if (lockSealOverlay != null)
                lockSealOverlay.enabled = (requiredKey != null && !requiredKey.IsCollected);

            IsOpen = hasKey && EvaluateButtons();
            if (IsOpen && !_wasOpen && openSfx != null && _audio != null)
                _audio.PlayOneShot(openSfx, 0.55f);
            _wasOpen = IsOpen;
            Vector3 target = _closedPos + (IsOpen ? openOffset : Vector3.zero);
            transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * slideSpeed);
            _col.enabled = !IsOpen;
            Color stateCol = IsOpen ? openColor : closedColor;
            if (runeOverlay != null)
            {
                _sr.color = Color.Lerp(_sr.color, new Color(1f, 1f, 1f, IsOpen ? 0.55f : 1f), Time.deltaTime * 10f);
                runeOverlay.color = Color.Lerp(runeOverlay.color, stateCol, Time.deltaTime * 10f);
            }
            else
            {
                _sr.color = Color.Lerp(_sr.color, stateCol, Time.deltaTime * 10f);
            }
        }

        public void ResetGate()
        {
            // Keep key-only gates open if the Time-Immune key is already collected!
            bool stayOpen = requiredKey != null && requiredKey.IsCollected && (buttons == null || buttons.Length == 0);
            IsOpen = stayOpen;
            _wasOpen = stayOpen;
            transform.position = stayOpen ? (_closedPos + openOffset) : _closedPos;
            if (_col != null) _col.enabled = !stayOpen;
            if (lockSealOverlay != null)
                lockSealOverlay.enabled = (requiredKey != null && !requiredKey.IsCollected);
            if (runeOverlay != null)
            {
                if (_sr != null) _sr.color = stayOpen ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                runeOverlay.color = stayOpen ? openColor : closedColor;
            }
            else if (_sr != null)
            {
                _sr.color = stayOpen ? openColor : closedColor;
            }
        }

        private bool EvaluateButtons()
        {
            if (buttons == null || buttons.Length == 0)
                return requiredKey != null && requiredKey.IsCollected;
            if (requireAllButtons)
            {
                foreach (var b in buttons)
                    if (b == null || !b.IsPressed) return false;
                return true;
            }
            foreach (var b in buttons)
                if (b != null && b.IsPressed) return true;
            return false;
        }
    }
}
