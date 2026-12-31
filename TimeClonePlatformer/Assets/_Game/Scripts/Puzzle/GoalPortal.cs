using System.Collections.Generic;
using UnityEngine;
using TimeClone.Player;

namespace TimeClone.Puzzle
{
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class GoalPortal : MonoBehaviour
    {
        public Color idleColor = new Color(0.98f, 0.80f, 0.25f, 0.90f);
        public Color readyColor = new Color(0.55f, 1f, 0.55f, 1f);
        public Color lockedColor = new Color(0.45f, 0.45f, 0.55f, 0.55f);
        [Tooltip("Optional glowing portal energy overlay tinted by idle/ready color while preserving the stone archway colors.")]
        public SpriteRenderer glowOverlay;
        [Tooltip("Optional padlock icon shown over the portal while requiredKeys are not all collected.")]
        public SpriteRenderer lockSealOverlay;
        public TimeImmuneKey[] requiredKeys;
        public AudioClip winSfx;

        private readonly HashSet<PlayerController2D> _playersInside = new HashSet<PlayerController2D>();
        private SpriteRenderer _sr;
        private AudioSource _audio;
        private Vector3 _baseScale;

        public int PlayersInsideCount => _playersInside.Count;
        public bool IsUnlocked
        {
            get
            {
                if (requiredKeys == null || requiredKeys.Length == 0) return true;
                foreach (var k in requiredKeys)
                    if (k != null && !k.IsCollected) return false;
                return true;
            }
        }
        public bool HasPlayer(PlayerController2D p) => IsUnlocked && p != null && _playersInside.Contains(p);

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            _playersInside.RemoveWhere(p => p == null || !p.gameObject.activeInHierarchy);
            bool unlocked = IsUnlocked;
            if (lockSealOverlay != null)
                lockSealOverlay.enabled = !unlocked;

            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.04f;
            if (glowOverlay != null)
            {
                _sr.color = unlocked ? Color.white : new Color(0.75f, 0.75f, 0.85f, 1f);
                float gPulse = 0.85f + Mathf.Sin(Time.time * 4f) * 0.15f;
                Color target = !unlocked ? lockedColor : (_playersInside.Count > 0 ? readyColor : idleColor);
                target.a = Mathf.Clamp01(target.a * gPulse);
                glowOverlay.color = target;
                glowOverlay.transform.localScale = Vector3.one * (unlocked ? (0.98f + Mathf.Sin(Time.time * 4f) * 0.03f) : 0.92f);
            }
            else
            {
                transform.localScale = _baseScale * pulse;
                _sr.color = !unlocked ? lockedColor : (_playersInside.Count > 0 ? readyColor : idleColor);
            }
        }

        public void PlayWinSfx()
        {
            if (winSfx != null && _audio != null)
                _audio.PlayOneShot(winSfx, 0.6f);
        }

        public void ResetPortal()
        {
            _playersInside.Clear();
            transform.localScale = _baseScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("HeadPlatform")) return;
            var p = other.GetComponent<PlayerController2D>();
            if (p != null) _playersInside.Add(p);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var p = other.GetComponent<PlayerController2D>();
            if (p != null) _playersInside.Remove(p);
        }
    }
}
