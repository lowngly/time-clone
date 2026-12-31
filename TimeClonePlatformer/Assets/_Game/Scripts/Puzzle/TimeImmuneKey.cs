using UnityEngine;

namespace TimeClone.Puzzle
{
    /// <summary>
    /// Time-Immune collectible key: once collected by ANY active player or Ghost Clone,
    /// it stays collected even when the time loop resets!
    /// Only a full level reset ([R]) restores it.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
    public class TimeImmuneKey : MonoBehaviour
    {
        public string keyId = "green";
        public float bobAmplitude = 0.09f;
        public float bobSpeed = 3.2f;
        public AudioClip pickupSfx;

        public bool IsCollected { get; private set; }

        private Vector3 _basePos;
        private SpriteRenderer _sr;
        private Collider2D _col;
        private AudioSource _audio;
        private SpriteRenderer _glowRing;

        private void Awake()
        {
            _basePos = transform.position;
            _sr = GetComponent<SpriteRenderer>();
            _col = GetComponent<Collider2D>();
            _col.isTrigger = true;
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            Transform gt = transform.Find("GlowHalo");
            if (gt != null) _glowRing = gt.GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (IsCollected) return;
            float dy = Mathf.Round(Mathf.Sin(Time.time * bobSpeed) * (bobAmplitude * 32f)) / 32f;
            transform.position = new Vector3(_basePos.x, _basePos.y + dy, _basePos.z);

            if (_glowRing != null)
            {
                float a = 0.25f + (Mathf.Sin(Time.time * 4.5f) * 0.5f + 0.5f) * 0.30f;
                Color c = _glowRing.color;
                c.a = a;
                _glowRing.color = c;
            }
        }

        public void Collect()
        {
            if (IsCollected) return;
            IsCollected = true;
            if (_sr != null) _sr.enabled = false;
            if (_col != null) _col.enabled = false;
            if (_glowRing != null) _glowRing.enabled = false;
            if (pickupSfx != null && _audio != null)
                _audio.PlayOneShot(pickupSfx, 0.55f);
        }

        /// <summary>Only called on full level reset ([R]), NEVER on normal time-loop reset!</summary>
        public void ResetKeyFull()
        {
            IsCollected = false;
            transform.position = _basePos;
            if (_sr != null) _sr.enabled = true;
            if (_col != null) _col.enabled = true;
            if (_glowRing != null) _glowRing.enabled = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsCollected || other == null) return;
            if (other.CompareTag("HeadPlatform")) return;
            int layer = other.gameObject.layer;
            if (layer == LayerMask.NameToLayer("Player") || layer == LayerMask.NameToLayer("Ghost"))
            {
                Collect();
            }
        }
    }
}
