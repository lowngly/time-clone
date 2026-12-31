using UnityEngine;

namespace TimeClone.Puzzle
{
    /// <summary>
    /// Deterministic stone rune cannon that fires energy orbs along a direction.
    /// Resets its fire timer at the start of every time loop so Ghost Clones stay 100% in sync!
    /// Ghost Clones can physically shield active players from cannon orbs.
    /// </summary>
    public class TimeCannon : MonoBehaviour
    {
        public Vector2 fireDirection = Vector2.left;
        public float projectileSpeed = 5.4f;
        public float initialDelay = 0.6f;
        public float fireInterval = 1.65f;
        public Sprite projectileSprite;
        public Vector2 muzzleOffset = new Vector2(0.68f, 0.38f);
        public AudioClip fireSfx;
        public AudioClip shieldBlockSfx;

        private float _timer;
        private AudioSource _audio;
        private Collider2D _ownCollider;

        private void Awake()
        {
            _ownCollider = GetComponent<Collider2D>();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            ResetCannon();
        }

        public void ResetCannon()
        {
            _timer = initialDelay;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                Fire();
                _timer = fireInterval;
            }
        }

        private void Fire()
        {
            if (projectileSprite == null) return;
            var go = new GameObject("CannonOrb");
            Vector3 spawnPos = transform.position + new Vector3(
                muzzleOffset.x * (fireDirection.x < 0f ? -1f : 1f),
                muzzleOffset.y,
                0f);
            go.transform.position = spawnPos;
            go.layer = LayerMask.NameToLayer("Default");

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = projectileSprite;
            sr.sortingLayerName = "FX";
            sr.sortingOrder = 2;
            sr.flipX = fireDirection.x < 0f;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.18f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            var proj = go.AddComponent<CannonProjectile>();
            proj.velocity = fireDirection.normalized * projectileSpeed;
            proj.shieldBlockSfx = shieldBlockSfx;
            proj.ownerCollider = _ownCollider;

            if (_ownCollider != null)
                Physics2D.IgnoreCollision(col, _ownCollider, true);

            if (fireSfx != null && _audio != null)
                _audio.PlayOneShot(fireSfx, 0.28f);
        }
    }
}
