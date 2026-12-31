using UnityEngine;
using TimeClone.Core;

namespace TimeClone.Puzzle
{
    /// <summary>
    /// Energy orb fired by TimeCannon.
    /// Blocked harmlessly by walls AND Ghost Clones (enabling Time-Shield puzzles!).
    /// Hitting an active player teleports only that player back to spawn without erasing keys or clones.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class CannonProjectile : MonoBehaviour
    {
        public Vector2 velocity = new Vector2(5.5f, 0f);
        public float maxLifetime = 6f;
        public AudioClip shieldBlockSfx;
        public Collider2D ownerCollider;

        private float _age;
        private int _groundLayer;
        private int _ghostLayer;
        private int _playerLayer;

        private void Awake()
        {
            _groundLayer = LayerMask.NameToLayer("Ground");
            _ghostLayer = LayerMask.NameToLayer("Ghost");
            _playerLayer = LayerMask.NameToLayer("Player");
        }

        private void Update()
        {
            transform.position += (Vector3)(velocity * Time.deltaTime);
            _age += Time.deltaTime;
            if (_age >= maxLifetime)
                Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || other == ownerCollider) return;
            if (other.CompareTag("HeadPlatform")) return;

            int layer = other.gameObject.layer;

            // Ghost Clone acts as a Time-Shield!
            if (layer == _ghostLayer)
            {
                if (shieldBlockSfx != null)
                    AudioSource.PlayClipAtPoint(shieldBlockSfx, transform.position, 0.45f);
                Destroy(gameObject);
                return;
            }

            // Solid wall / gate / ground stops projectile
            if (layer == _groundLayer && !other.isTrigger)
            {
                Destroy(gameObject);
                return;
            }

            // Active player gets rewound back to spawn (fair, non-destructive!)
            if (layer == _playerLayer && !other.isTrigger)
            {
                var pc = other.GetComponent<TimeClone.Player.PlayerController2D>();
                var gm = FindFirstObjectByType<GameManager>();
                if (pc != null && gm != null)
                {
                    gm.RespawnPlayerFromHazard(pc);
                }
                Destroy(gameObject);
            }
        }
    }
}
