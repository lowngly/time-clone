using UnityEngine;
using UnityEngine.InputSystem;

namespace TimeClone.Player
{
    public enum PlayerId
    {
        P1 = 0, // WASD
        P2 = 1  // Arrow Keys
    }

    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Identity")]
        public PlayerId playerId = PlayerId.P1;
        public bool defaultFacingRight = true;

        [Header("Movement")]
        public float moveSpeed = 6.5f;
        public float groundAccel = 65f;
        public float groundDecel = 70f;
        public float airAccel = 45f;
        public float airDecel = 25f;

        [Header("Jump (tuned for 3-tile clear!)")]
        public float jumpVelocity = 14.5f;
        public float gravityScale = 3.3f;
        public float fallGravityMultiplier = 1.25f;
        public float jumpCutMultiplier = 0.5f;
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.12f;
        public float maxFallSpeed = 18f;

        [Header("Head-Boost / Stacking")]
        public float boostMultiplier = 1.12f;
        public Collider2D ownHeadCollider;

        [Header("Ground Check")]
        public LayerMask groundMask;
        public Vector2 groundCheckSize = new Vector2(0.46f, 0.10f);
        public Vector2 groundCheckOffset = new Vector2(0f, -0.02f);

        [Header("Audio (Optional)")]
        public AudioClip jumpSfx;
        public AudioClip headBoostSfx;
        public AudioClip landSfx;
        public AudioClip[] footstepSfx;
        public float footstepInterval = 0.24f;

        public bool IsMoving { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool FacingRight { get; private set; }
        public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;

        private Rigidbody2D _rb;
        private BoxCollider2D _bodyCol;
        private SpriteRenderer _sr;
        private Animator _anim;
        private AudioSource _audio;
        private AudioSource _stepAudio;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _footstepTimer;
        private bool _wasGrounded = true;
        private bool _inputEnabled = true;
        private int _lastFootstepIndex = -1;
        private Rigidbody2D _standingOnRb;
        private TimeClone.Puzzle.MovingPlatform _standingOnPlatform;
        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _bodyCol = GetComponent<BoxCollider2D>();
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            // Dedicated AudioSource for footsteps so random pitch NEVER warbles jump/land/boost!
            _stepAudio = gameObject.AddComponent<AudioSource>();
            _stepAudio.playOnAwake = false;
            _stepAudio.spatialBlend = 0f;

            _rb.gravityScale = gravityScale;
            _rb.freezeRotation = true;
            FacingRight = !_sr.flipX ? defaultFacingRight : !defaultFacingRight;

            if (ownHeadCollider != null)
                Physics2D.IgnoreCollision(_bodyCol, ownHeadCollider, true);
        }

        public void SetInputEnabled(bool enabledState)
        {
            _inputEnabled = enabledState;
            if (!enabledState && _rb != null)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                IsMoving = false;
                UpdateAnimator();
            }
        }

        public void TeleportTo(Vector2 pos)
        {
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _wasGrounded = true;
            _footstepTimer = 0.08f;
        }

        public void SetFacing(bool flipX)
        {
            _sr.flipX = flipX;
            FacingRight = defaultFacingRight ? !flipX : flipX;
        }

        private void Update()
        {
            if (!_inputEnabled) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            bool jumpPressed = playerId == PlayerId.P1
                ? kb.wKey.wasPressedThisFrame
                : kb.upArrowKey.wasPressedThisFrame;
            bool jumpReleased = playerId == PlayerId.P1
                ? kb.wKey.wasReleasedThisFrame
                : kb.upArrowKey.wasReleasedThisFrame;

            if (jumpPressed)
                _jumpBufferTimer = jumpBufferTime;
            else
                _jumpBufferTimer -= Time.deltaTime;

            if (jumpReleased && _rb.linearVelocity.y > 0f)
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * jumpCutMultiplier);
        }

        private void FixedUpdate()
        {
            CheckGrounded();

            if (IsGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (!_wasGrounded && _rb.linearVelocity.y <= 0.1f)
                    PlaySfx(landSfx, 0.35f);
            }
            else
            {
                _coyoteTimer -= Time.fixedDeltaTime;
            }
            _wasGrounded = IsGrounded;

            float moveInput = 0f;
            if (_inputEnabled && Keyboard.current != null)
            {
                var kb = Keyboard.current;
                bool left = playerId == PlayerId.P1 ? kb.aKey.isPressed : kb.leftArrowKey.isPressed;
                bool right = playerId == PlayerId.P1 ? kb.dKey.isPressed : kb.rightArrowKey.isPressed;
                if (left) moveInput -= 1f;
                if (right) moveInput += 1f;
            }

            // Horizontal acceleration
            float targetVx = moveInput * moveSpeed;
            float rate = IsGrounded
                ? (Mathf.Abs(targetVx) > 0.01f ? groundAccel : groundDecel)
                : (Mathf.Abs(targetVx) > 0.01f ? airAccel : airDecel);
            float vx = Mathf.MoveTowards(_rb.linearVelocity.x, targetVx, rate * Time.fixedDeltaTime);
            float vy = _rb.linearVelocity.y;

            // Carry seamlessly when standing on a moving stone platform!
            if (_standingOnPlatform != null && IsGrounded)
                transform.position += (Vector3)_standingOnPlatform.FrameDelta;

            // Carry horizontally slightly if standing on another moving player/ghost head
            if (_standingOnRb != null && Mathf.Abs(moveInput) < 0.01f && IsGrounded)
                vx = Mathf.MoveTowards(vx, _standingOnRb.linearVelocity.x, groundAccel * Time.fixedDeltaTime);

            // Jump execution (coyote + buffer + head-boost!)
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                bool onCharacter = _standingOnRb != null;
                float extraUp = onCharacter ? Mathf.Max(0f, _standingOnRb.linearVelocity.y) * 0.55f : 0f;
                vy = (jumpVelocity * (onCharacter ? boostMultiplier : 1f)) + extraUp;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                if (onCharacter && headBoostSfx != null)
                    PlaySfx(headBoostSfx, 0.55f);
                else
                    PlaySfx(jumpSfx, 0.48f);
            }

            // Dynamic fall gravity for snappy platformer arc
            _rb.gravityScale = vy < -0.1f ? gravityScale * fallGravityMultiplier : gravityScale;
            if (vy < -maxFallSpeed) vy = -maxFallSpeed;

            _rb.linearVelocity = new Vector2(vx, vy);

            // Facing & animation
            IsMoving = Mathf.Abs(moveInput) > 0.01f;
            if (moveInput > 0.01f) SetFacing(!defaultFacingRight);
            else if (moveInput < -0.01f) SetFacing(defaultFacingRight);

            // Footstep SFX on dedicated AudioSource (anti-repetition + subtle pitch variation, zero warble!)
            if (IsGrounded && IsMoving && footstepSfx != null && footstepSfx.Length > 0)
            {
                _footstepTimer -= Time.fixedDeltaTime;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = footstepInterval;
                    int idx = PickNextFootstepIndex();
                    if (_stepAudio != null && footstepSfx[idx] != null)
                    {
                        _stepAudio.pitch = Random.Range(0.94f, 1.06f);
                        _stepAudio.PlayOneShot(footstepSfx[idx], 0.45f);
                    }
                }
            }
            else
            {
                _footstepTimer = 0.06f;
            }

            UpdateAnimator();
        }

        private int PickNextFootstepIndex()
        {
            int len = footstepSfx.Length;
            if (len <= 1) return 0;
            int idx = Random.Range(0, len - 1);
            if (idx >= _lastFootstepIndex) idx++;
            _lastFootstepIndex = idx;
            return idx;
        }

        private void CheckGrounded()
        {
            Vector2 center = (Vector2)transform.position + groundCheckOffset;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, groundCheckSize, 0f, groundMask);
            IsGrounded = false;
            _standingOnRb = null;
            _standingOnPlatform = null;

            foreach (var h in hits)
            {
                if (h == null || h.isTrigger) continue;
                if (h == _bodyCol || h == ownHeadCollider) continue;
                if (h.transform.IsChildOf(transform)) continue;

                IsGrounded = true;
                var mp = h.GetComponent<TimeClone.Puzzle.MovingPlatform>();
                if (mp != null)
                {
                    _standingOnPlatform = mp;
                }
                // Detect if standing on another Player or Ghost head platform
                if (h.CompareTag("HeadPlatform") && h.attachedRigidbody != null)
                {
                    _standingOnRb = h.attachedRigidbody;
                    break;
                }
            }
        }

        private void UpdateAnimator()
        {
            if (_anim == null || _anim.runtimeAnimatorController == null) return;
            _anim.SetBool(AnimIsMoving, IsMoving);
            _anim.speed = IsMoving ? 1f : 0f;
        }

        private void PlaySfx(AudioClip clip, float vol)
        {
            if (clip != null && _audio != null)
            {
                _audio.pitch = 1f;
                _audio.PlayOneShot(clip, vol);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube((Vector2)transform.position + groundCheckOffset, groundCheckSize);
        }
    }
}
