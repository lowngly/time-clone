using System.Collections.Generic;
using UnityEngine;

namespace TimeClone.TimeLoop
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class GhostClone : MonoBehaviour
    {
        public Color ghostTint = new Color(0.45f, 0.90f, 1f, 0.65f);
        public bool holdLastFrameAfterFinish = true;
        public int loopIndexCreated = 1;

        private List<GhostFrame> _frames;
        private int _index;
        private SpriteRenderer _sr;
        private Animator _anim;
        private Rigidbody2D _rb;
        private Vector2 _lastPos;
        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");

        public void Initialize(
            List<GhostFrame> frames,
            RuntimeAnimatorController animController,
            Sprite fallbackSprite,
            Color tint,
            int loopCreated)
        {
            _frames = frames;
            ghostTint = tint;
            loopIndexCreated = loopCreated;

            _sr = GetComponent<SpriteRenderer>();
            _sr.sprite = fallbackSprite;
            _sr.color = ghostTint;
            _sr.sortingLayerName = "Ghost";
            _sr.sortingOrder = 1;

            _rb = GetComponent<Rigidbody2D>();
            if (_rb != null)
            {
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            }

            _anim = GetComponent<Animator>();
            if (_anim != null && animController != null)
                _anim.runtimeAnimatorController = animController;

            RestartPlayback();
        }

        /// <summary>Rewinds this ghost clone back to frame 0 so all clones stay synchronized with the new loop.</summary>
        public void RestartPlayback()
        {
            _index = 0;
            if (_frames == null || _frames.Count == 0) return;

            Vector2 startPos = _frames[0].position;
            _lastPos = startPos;
            transform.position = new Vector3(startPos.x, startPos.y, 0f);
            if (_rb != null)
            {
                _rb.position = startPos;
                _rb.linearVelocity = Vector2.zero;
            }
            if (_sr != null)
                _sr.flipX = _frames[0].flipX;
        }

        private void FixedUpdate()
        {
            if (_frames == null || _frames.Count == 0) return;

            GhostFrame f = _frames[_index];
            Vector2 delta = f.position - _lastPos;
            _lastPos = f.position;

            if (_rb != null)
            {
                _rb.linearVelocity = delta / Time.fixedDeltaTime;
                _rb.MovePosition(f.position);
            }
            else
            {
                transform.position = new Vector3(f.position.x, f.position.y, 0f);
            }

            _sr.flipX = f.flipX;
            bool stillMoving = f.isMoving && _index < _frames.Count - 1;
            if (_anim != null && _anim.runtimeAnimatorController != null)
            {
                _anim.SetBool(AnimIsMoving, stillMoving);
                _anim.speed = stillMoving ? 1f : 0f;
            }

            if (_index < _frames.Count - 1)
            {
                _index++;
            }
            else if (!holdLastFrameAfterFinish)
            {
                _index = 0;
                _lastPos = _frames[0].position;
            }
            else if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }
    }
}
