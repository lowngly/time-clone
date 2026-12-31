using UnityEngine;

namespace TimeClone.Puzzle
{
    /// <summary>
    /// Deterministic stone moving platform.
    /// If activationButtons is empty, patrols between startPos and endPos.
    /// Otherwise moves toward endPos only while buttons are pressed (ideal for Solo Clone & Co-op puzzles).
    /// Resets cleanly to startPos at the start of every time loop for deterministic replays.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 moveOffset = new Vector3(4f, 0f, 0f);
        public float moveSpeed = 3.2f;
        public float returnSpeed = 2.6f;
        public bool requireAllButtons = false;
        public PressureButton[] activationButtons;

        [Header("Visuals (Optional)")]
        public SpriteRenderer runeOverlay;
        public Color idleColor = new Color(0.33f, 0.80f, 0.90f, 1f);
        public Color activeColor = new Color(0.84f, 0.97f, 0.78f, 1f);
        public bool showTrackRail = true;

        public Vector2 FrameDelta { get; private set; }
        public Vector3 StartPosition => _startPos;
        public Vector3 EndPosition => _startPos + moveOffset;

        private Vector3 _startPos;
        private Vector3 _lastPos;
        private bool _goingToEnd = true;
        private LineRenderer _rail;
        private bool _initialized;

        private void Awake()
        {
            InitializePositions();
            EnsureTrackRail();
        }

        private void InitializePositions()
        {
            if (_initialized) return;
            _initialized = true;
            _startPos = transform.position;
            _lastPos = _startPos;
        }

        private void EnsureTrackRail()
        {
            if (!showTrackRail) return;
            Transform t = transform.Find("TrackRail");
            if (t == null)
            {
                var go = new GameObject("TrackRail");
                go.transform.SetParent(transform, false);
                _rail = go.AddComponent<LineRenderer>();
                _rail.useWorldSpace = true;
                _rail.alignment = LineAlignment.TransformZ;
                _rail.positionCount = 2;
                _rail.startWidth = 0.09375f; // 3 px
                _rail.endWidth = 0.09375f;
                _rail.sortingLayerName = "Background";
                _rail.sortingOrder = 6;
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh != null) _rail.sharedMaterial = new Material(sh);
                _rail.startColor = new Color(0.18f, 0.22f, 0.34f, 0.78f);
                _rail.endColor = new Color(0.18f, 0.22f, 0.34f, 0.78f);
                _rail.numCapVertices = 0;
            }
            else
            {
                _rail = t.GetComponent<LineRenderer>();
            }
            if (_rail != null)
            {
                Vector3 railOffset = new Vector3(0f, -0.22f, 0f);
                _rail.SetPosition(0, _startPos + railOffset);
                _rail.SetPosition(1, _startPos + moveOffset + railOffset);
            }
        }

        private void FixedUpdate()
        {
            InitializePositions();
            Vector3 target;
            float speed;
            bool isActive = EvaluateActive();

            if (activationButtons != null && activationButtons.Length > 0)
            {
                target = isActive ? (_startPos + moveOffset) : _startPos;
                speed = isActive ? moveSpeed : returnSpeed;
            }
            else
            {
                target = _goingToEnd ? (_startPos + moveOffset) : _startPos;
                speed = moveSpeed;
                if (Vector3.Distance(transform.position, target) < 0.02f)
                    _goingToEnd = !_goingToEnd;
            }

            Vector3 nextPos = Vector3.MoveTowards(transform.position, target, speed * Time.fixedDeltaTime);
            FrameDelta = (Vector2)(nextPos - _lastPos);
            _lastPos = nextPos;
            transform.position = nextPos;

            if (runeOverlay != null)
            {
                bool lit = (activationButtons == null || activationButtons.Length == 0) || isActive;
                runeOverlay.color = Color.Lerp(runeOverlay.color, lit ? activeColor : idleColor, Time.fixedDeltaTime * 10f);
            }
        }

        public void ResetPlatform()
        {
            InitializePositions();
            transform.position = _startPos;
            _lastPos = _startPos;
            _goingToEnd = true;
            FrameDelta = Vector2.zero;
        }

        private bool EvaluateActive()
        {
            if (activationButtons == null || activationButtons.Length == 0) return true;
            if (requireAllButtons)
            {
                foreach (var b in activationButtons)
                    if (b == null || !b.IsPressed) return false;
                return true;
            }
            foreach (var b in activationButtons)
                if (b != null && b.IsPressed) return true;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 a = Application.isPlaying ? _startPos : transform.position;
            Gizmos.color = activeColor;
            Gizmos.DrawLine(a, a + moveOffset);
            Gizmos.DrawWireCube(a + moveOffset, new Vector3(3f, 0.56f, 0.1f));
        }
    }
}
