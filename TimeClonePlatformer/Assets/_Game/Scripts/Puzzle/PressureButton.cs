using System.Collections.Generic;
using UnityEngine;

namespace TimeClone.Puzzle
{
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class PressureButton : MonoBehaviour
    {
        public Color idleColor = new Color(0.20f, 0.85f, 0.95f, 1f);
        public Color activeColor = new Color(0.65f, 1f, 0.80f, 1f);
        [Tooltip("Optional glowing rune overlay tinted by idle/active color while preserving the stone sprite colors.")]
        public SpriteRenderer runeOverlay;
        [Tooltip("Seconds the button stays active after everyone steps off (0 = instant release).")]
        public float holdAfterReleaseSeconds = 4.5f;
        public AudioClip pressSfx;

        public bool IsPressed => _occupants.Count > 0 || _releaseTimer > 0f;
        public bool IsPhysicallyHeld => _occupants.Count > 0;
        public float ReleaseTimerRemaining => Mathf.Max(0f, _releaseTimer);
        public float ReleaseTimerRatio => holdAfterReleaseSeconds > 0f
            ? Mathf.Clamp01(_releaseTimer / holdAfterReleaseSeconds)
            : 0f;

        private readonly HashSet<Collider2D> _occupants = new HashSet<Collider2D>();
        private BoxCollider2D _triggerCol;
        private SpriteRenderer _sr;
        private AudioSource _audio;
        private Vector3 _baseLocalPos;
        private float _releaseTimer;
        private bool _wasActive;
        private int _presserMask;

        private void Awake()
        {
            _triggerCol = GetComponent<BoxCollider2D>();
            _sr = GetComponent<SpriteRenderer>();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            _baseLocalPos = transform.localPosition;
            ApplyColor(idleColor);
            _presserMask = LayerMask.GetMask("Player", "Ghost");
        }

        private void FixedUpdate()
        {
            RefreshOccupants();
        }

        public void RefreshOccupants()
        {
            _occupants.Clear();
            if (_triggerCol == null) return;
            Vector2 center = (Vector2)transform.position + _triggerCol.offset;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, _triggerCol.size, 0f, _presserMask);
            for (int i = 0; i < hits.Length; i++)
            {
                if (IsValidPresser(hits[i]))
                    _occupants.Add(hits[i]);
            }
        }

        private void Update()
        {
            RefreshOccupants();

            if (_occupants.Count > 0)
            {
                _releaseTimer = holdAfterReleaseSeconds;
            }
            else if (_releaseTimer > 0f)
            {
                _releaseTimer -= Time.deltaTime;
                if (_releaseTimer < 0f) _releaseTimer = 0f;
            }

            bool nowActive = IsPressed;
            if (nowActive && !_wasActive && pressSfx != null && _audio != null)
                _audio.PlayOneShot(pressSfx, 0.45f);
            _wasActive = nowActive;

            // Smooth press animation
            Vector3 targetPos = _baseLocalPos + (IsPhysicallyHeld ? new Vector3(0f, -0.09f, 0f) : Vector3.zero);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 16f);
            ApplyColor(nowActive ? activeColor : idleColor);
        }

        private void ApplyColor(Color stateColor)
        {
            if (runeOverlay != null)
            {
                if (_sr != null) _sr.color = Color.white;
                runeOverlay.color = stateColor;
            }
            else if (_sr != null)
            {
                _sr.color = stateColor;
            }
        }

        public void ResetButton()
        {
            _occupants.Clear();
            _releaseTimer = 0f;
            _wasActive = false;
            transform.localPosition = _baseLocalPos;
            ApplyColor(idleColor);
        }

        private bool IsValidPresser(Collider2D other)
        {
            if (other == null) return false;
            if (other.CompareTag("HeadPlatform")) return false;
            int layer = other.gameObject.layer;
            return layer == LayerMask.NameToLayer("Player") || layer == LayerMask.NameToLayer("Ghost");
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsValidPresser(other))
                _occupants.Add(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (IsValidPresser(other))
                _occupants.Add(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other != null)
                _occupants.Remove(other);
        }
    }
}
