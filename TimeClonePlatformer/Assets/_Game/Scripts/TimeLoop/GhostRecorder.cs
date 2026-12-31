using System.Collections.Generic;
using UnityEngine;
using TimeClone.Player;

namespace TimeClone.TimeLoop
{
    public struct GhostFrame
    {
        public Vector2 position;
        public bool flipX;
        public bool isMoving;
    }

    [RequireComponent(typeof(PlayerController2D), typeof(SpriteRenderer))]
    public class GhostRecorder : MonoBehaviour
    {
        public float maxRecordDuration = 8f;
        public bool isRecording = true;

        private readonly List<GhostFrame> _frames = new List<GhostFrame>(600);
        private PlayerController2D _player;
        private SpriteRenderer _sr;
        private int _maxFrames;

        public int FrameCount => _frames.Count;
        public bool HasEnoughFrames => _frames.Count >= 5;

        private void Awake()
        {
            _player = GetComponent<PlayerController2D>();
            _sr = GetComponent<SpriteRenderer>();
            RecalculateMaxFrames();
        }

        public void SetMaxDuration(float seconds)
        {
            maxRecordDuration = Mathf.Max(2f, seconds);
            RecalculateMaxFrames();
        }

        private void RecalculateMaxFrames()
        {
            _maxFrames = Mathf.Max(60, Mathf.RoundToInt(maxRecordDuration / Time.fixedDeltaTime) + 10);
        }

        private void FixedUpdate()
        {
            if (!isRecording || _player == null || _sr == null) return;

            if (_frames.Count >= _maxFrames)
                _frames.RemoveAt(0);

            _frames.Add(new GhostFrame
            {
                position = transform.position,
                flipX = _sr.flipX,
                isMoving = _player.IsMoving
            });
        }

        public List<GhostFrame> ConsumeFrames()
        {
            var copy = new List<GhostFrame>(_frames);
            _frames.Clear();
            return copy;
        }

        public void Clear()
        {
            _frames.Clear();
        }
    }
}
