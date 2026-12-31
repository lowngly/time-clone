using System.Collections.Generic;
using UnityEngine;

namespace TimeClone.Puzzle
{
    /// <summary>
    /// Visual glowing circuit wire connecting a PressureButton to a DoorGate.
    /// Gives players instant visual readability (zero text needed) with idle slow pulses
    /// and high-energy bright pulses when the button is active.
    /// Reusable across Levels 1-5.
    /// </summary>
    [ExecuteAlways]
    public class PuzzleLinkWire : MonoBehaviour
    {
        [Header("Link Endpoints")]
        public PressureButton sourceButton;
        public TimeImmuneKey sourceKey;
        public DoorGate targetGate;

        [Tooltip("Orthogonal world-space path from sourceButton to targetGate. If empty, an auto elbow path is generated.")]
        public Vector3[] worldWaypoints;

        [Header("Colors")]
        public Color casingColor = Color.white;
        public Color idleColor = new Color(0.33f, 0.80f, 0.90f, 1f);
        public Color activeColor = new Color(0.74f, 0.97f, 0.78f, 1f);

        [Header("Line Dimensions (units, 1px = 0.03125)")]
        public float casingWidth = 0.3125f;  // 10 px (matches wire_casing_strip.png)
        public float coreWidth = 0.125f;     // 4 px (fits inside stone groove)
        public float glowWidth = 0.4375f;    // 14 px (stepped pixel halo)
        public float pulseScale = 1.0f;
        public float nodeScale = 1.0f;

        [Header("Animation")]
        public int pulseCount = 5;
        public int idleVisiblePulses = 2;
        public float idlePulseSpeed = 1.6f;     // world units per second
        public float activePulseSpeed = 6.2f;   // world units per second
        public float idleGlowAlpha = 0.24f;
        public float activeGlowAlpha = 0.62f;

        [Header("Sorting & Assets")]
        public string sortingLayerName = "Background";
        public int baseSortingOrder = 8;
        public Sprite nodeSprite;
        public Sprite nodeGemSprite;
        public Sprite pulseSprite;
        public Texture2D casingStripTexture;
        public Texture2D glowStripTexture;
        public Texture2D coreStripTexture;
        public Material unlitMaterial;
        public Material additiveMaterial;

        private LineRenderer _casingLine;
        private LineRenderer _glowLine;
        private LineRenderer _coreLine;
        private readonly List<SpriteRenderer> _nodes = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _nodeGems = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _pulses = new List<SpriteRenderer>();

        private Vector3[] _pathPoints = new Vector3[0];
        private float[] _cumulativeLen = new float[0];
        private float _totalLen;
        private float _pulsePhase;
        private float _activeBlend;
        private float _lastBuiltHash = -1f;
        private MaterialPropertyBlock _casingBlock;
        private MaterialPropertyBlock _glowBlock;
        private MaterialPropertyBlock _coreBlock;

        private void OnEnable()
        {
            RebuildVisuals();
            UpdateAnimation(0f, false);
        }

        private void OnValidate()
        {
            _lastBuiltHash = -1f;
        }

        private void Update()
        {
            float currentHash = ComputePathHash();
            if (_casingLine == null || _glowLine == null || _coreLine == null || Mathf.Abs(currentHash - _lastBuiltHash) > 0.0001f)
            {
                RebuildVisuals();
            }

            if (_pathPoints.Length < 2 || _totalLen <= 0.01f) return;

            bool isActive = Application.isPlaying && (
                (sourceButton != null && sourceButton.IsPressed) ||
                (sourceKey != null && sourceKey.IsCollected));
            float dt = Application.isPlaying ? Time.deltaTime : 0f;
            UpdateAnimation(dt, isActive);
        }

        private void UpdateAnimation(float dt, bool isActive)
        {
            if (_pathPoints.Length < 2 || _totalLen <= 0.01f || _coreLine == null || _glowLine == null) return;

            float targetBlend = isActive ? 1f : 0f;
            _activeBlend = Application.isPlaying
                ? Mathf.MoveTowards(_activeBlend, targetBlend, dt * 6f)
                : 0f;

            Color mainColor = Color.Lerp(idleColor, activeColor, _activeBlend);
            float breathe = Application.isPlaying
                ? (Mathf.Sin(Time.time * Mathf.Lerp(2.4f, 9.0f, _activeBlend)) * 0.5f + 0.5f)
                : 0.5f;

            // Core wire color (slightly dimmed when idle so active state pops hard)
            float coreBrightness = Mathf.Lerp(0.84f, 1.0f, _activeBlend);
            Color coreCol = new Color(
                mainColor.r * coreBrightness,
                mainColor.g * coreBrightness,
                mainColor.b * coreBrightness,
                Mathf.Lerp(0.92f, 1.0f, _activeBlend));
            _coreLine.startColor = coreCol;
            _coreLine.endColor = coreCol;

            // Glow halo color & width breathing
            float gAlpha = Mathf.Lerp(idleGlowAlpha, activeGlowAlpha, _activeBlend) * Mathf.Lerp(0.88f, 1.12f, breathe);
            Color glowCol = new Color(mainColor.r, mainColor.g, mainColor.b, Mathf.Clamp01(gAlpha));
            _glowLine.startColor = glowCol;
            _glowLine.endColor = glowCol;
            float w = glowWidth * Mathf.Lerp(0.88f, 1.25f, _activeBlend) * Mathf.Lerp(0.94f, 1.08f, breathe);
            _glowLine.startWidth = w;
            _glowLine.endWidth = w;

            // Animate texture UV scrolling slightly on core
            if (_coreBlock == null) _coreBlock = new MaterialPropertyBlock();
            if (Application.isPlaying)
            {
                float speed = Mathf.Lerp(idlePulseSpeed, activePulseSpeed, _activeBlend);
                _pulsePhase = (_pulsePhase + dt * speed) % _totalLen;
            }
            if (coreStripTexture != null)
            {
                _coreBlock.SetTexture("_BaseMap", coreStripTexture);
                _coreBlock.SetTexture("_MainTex", coreStripTexture);
                float offset = Application.isPlaying ? -(_pulsePhase * 0.65f) : 0f;
                float tileX = Mathf.Max(1f, _totalLen * 1.5f);
                _coreBlock.SetVector("_BaseMap_ST", new Vector4(tileX, 1f, offset, 0f));
                _coreBlock.SetVector("_MainTex_ST", new Vector4(tileX, 1f, offset, 0f));
                _coreLine.SetPropertyBlock(_coreBlock);
            }

            // Keep stone casing in its true twilight-violet art colors
            _casingLine.startColor = casingColor;
            _casingLine.endColor = casingColor;
            if (casingStripTexture != null)
            {
                if (_casingBlock == null) _casingBlock = new MaterialPropertyBlock();
                _casingBlock.SetTexture("_BaseMap", casingStripTexture);
                _casingBlock.SetTexture("_MainTex", casingStripTexture);
                float cTileX = Mathf.Max(1f, _totalLen * 2.0f);
                _casingBlock.SetVector("_BaseMap_ST", new Vector4(cTileX, 1f, 0f, 0f));
                _casingBlock.SetVector("_MainTex_ST", new Vector4(cTileX, 1f, 0f, 0f));
                _casingLine.SetPropertyBlock(_casingBlock);
            }

            // Corner & endpoint stone sockets stay full twilight art color; center gems glow with state!
            for (int i = 0; i < _nodes.Count; i++)
            {
                var sr = _nodes[i];
                if (sr == null) continue;
                bool isEndpoint = (i == 0 || i == _nodes.Count - 1);
                sr.color = Color.white;
                float baseS = isEndpoint ? nodeScale * 1.08f : nodeScale * 1.0f;
                sr.transform.localScale = Vector3.one * baseS;
            }
            for (int i = 0; i < _nodeGems.Count; i++)
            {
                var gsr = _nodeGems[i];
                if (gsr == null) continue;
                bool isEndpoint = (i == 0 || i == _nodeGems.Count - 1);
                Color gemCol = Color.Lerp(idleColor, activeColor, _activeBlend);
                gemCol = Color.Lerp(gemCol, Color.white, isEndpoint ? 0.16f + _activeBlend * 0.28f : _activeBlend * 0.22f);
                gemCol.a = Mathf.Lerp(0.92f, 1f, _activeBlend);
                gsr.color = gemCol;
                float baseS = isEndpoint ? nodeScale * 1.08f : nodeScale * 1.0f;
                gsr.transform.localScale = Vector3.one * baseS;
            }

            // Energy pulse dots traveling from sourceButton -> targetGate
            int visibleCount = isActive ? _pulses.Count : Mathf.Min(idleVisiblePulses, _pulses.Count);
            float spacing = _totalLen / Mathf.Max(1, visibleCount);
            for (int i = 0; i < _pulses.Count; i++)
            {
                var p = _pulses[i];
                if (p == null) continue;
                bool show = i < visibleCount;
                p.enabled = show;
                if (!show) continue;

                float dist = Application.isPlaying
                    ? (_pulsePhase + i * spacing) % _totalLen
                    : (i + 0.42f) * spacing;

                Vector3 pos = SamplePath(dist);
                p.transform.position = pos;

                // Soft fade near endpoints so pulses emerge & absorb cleanly
                float edgeIn = Mathf.Clamp01(dist / 0.45f);
                float edgeOut = Mathf.Clamp01((_totalLen - dist) / 0.45f);
                float edgeFade = Mathf.Min(edgeIn, edgeOut);

                Color pCol = Color.Lerp(mainColor, Color.white, 0.32f + _activeBlend * 0.35f);
                pCol.a = Mathf.Lerp(0.80f, 1.0f, _activeBlend) * edgeFade;
                p.color = pCol;

                float pScale = pulseScale * Mathf.Lerp(0.95f, 1.35f, _activeBlend) * Mathf.Lerp(0.85f, 1.12f, edgeFade);
                p.transform.localScale = new Vector3(pScale, pScale, 1f);
            }
        }

        [ContextMenu("Rebuild Wire Visuals")]
        public void RebuildVisuals()
        {
            BuildPathPoints();
            EnsureLines();
            ApplyPathToLines();
            EnsureNodes();
            EnsurePulses();
            _lastBuiltHash = ComputePathHash();
            UpdateAnimation(0f, Application.isPlaying && sourceButton != null && sourceButton.IsPressed);
        }

        private float ComputePathHash()
        {
            float h = casingWidth * 13f + coreWidth * 17f + glowWidth * 19f + pulseCount * 23f + baseSortingOrder;
            if (worldWaypoints != null)
            {
                h += worldWaypoints.Length * 7.1f;
                for (int i = 0; i < worldWaypoints.Length; i++)
                    h += worldWaypoints[i].x * (i + 1.3f) + worldWaypoints[i].y * (i + 2.7f);
            }
            if (sourceButton != null)
                h += sourceButton.transform.position.x * 3.1f + sourceButton.transform.position.y * 5.3f;
            if (targetGate != null)
                h += targetGate.transform.position.x * 2.9f + targetGate.transform.position.y * 4.7f;
            return h;
        }

        private void BuildPathPoints()
        {
            var pts = new List<Vector3>();
            if (worldWaypoints != null && worldWaypoints.Length >= 2)
            {
                for (int i = 0; i < worldWaypoints.Length; i++)
                    pts.Add(new Vector3(worldWaypoints[i].x, worldWaypoints[i].y, 0f));
            }
            else if (sourceButton != null && targetGate != null)
            {
                Vector3 a = sourceButton.transform.position + new Vector3(0f, 0.1f, 0f);
                Vector3 b = targetGate.transform.position + new Vector3(0f, 0.4f, 0f);
                float midX = (a.x + b.x) * 0.5f;
                pts.Add(a);
                pts.Add(new Vector3(midX, a.y, 0f));
                pts.Add(new Vector3(midX, b.y, 0f));
                pts.Add(b);
            }

            _pathPoints = pts.ToArray();
            _cumulativeLen = new float[_pathPoints.Length];
            _totalLen = 0f;
            for (int i = 1; i < _pathPoints.Length; i++)
            {
                _totalLen += Vector3.Distance(_pathPoints[i - 1], _pathPoints[i]);
                _cumulativeLen[i] = _totalLen;
            }
        }

        private Vector3 SamplePath(float distance)
        {
            if (_pathPoints.Length == 0) return transform.position;
            if (_pathPoints.Length == 1 || distance <= 0f) return _pathPoints[0];
            if (distance >= _totalLen) return _pathPoints[_pathPoints.Length - 1];

            for (int i = 1; i < _pathPoints.Length; i++)
            {
                if (distance <= _cumulativeLen[i])
                {
                    float segStart = _cumulativeLen[i - 1];
                    float segLen = Mathf.Max(0.0001f, _cumulativeLen[i] - segStart);
                    float t = (distance - segStart) / segLen;
                    return Vector3.Lerp(_pathPoints[i - 1], _pathPoints[i], t);
                }
            }
            return _pathPoints[_pathPoints.Length - 1];
        }

        private LineRenderer GetOrCreateLine(string childName, int orderOffset, float width, Material mat, Texture2D tex, Color col)
        {
            Transform t = transform.Find(childName);
            GameObject go;
            if (t == null)
            {
                go = new GameObject(childName);
                go.transform.SetParent(transform, false);
            }
            else
            {
                go = t.gameObject;
            }

            var lr = go.GetComponent<LineRenderer>();
            if (lr == null) lr = go.AddComponent<LineRenderer>();

            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = tex != null ? LineTextureMode.Tile : LineTextureMode.Stretch;
            lr.numCornerVertices = 0;
            lr.numCapVertices = 0;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sortingLayerName = sortingLayerName;
            lr.sortingOrder = baseSortingOrder + orderOffset;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = col;
            lr.endColor = col;
            if (mat != null) lr.sharedMaterial = mat;
            return lr;
        }

        private void EnsureLines()
        {
            _casingLine = GetOrCreateLine("Wire_Casing", 0, casingWidth, unlitMaterial, casingStripTexture, casingColor);
            _glowLine = GetOrCreateLine("Wire_Glow", 1, glowWidth, additiveMaterial != null ? additiveMaterial : unlitMaterial, glowStripTexture, new Color(idleColor.r, idleColor.g, idleColor.b, idleGlowAlpha));
            _coreLine = GetOrCreateLine("Wire_Core", 2, coreWidth, unlitMaterial, coreStripTexture, idleColor);

            if (casingStripTexture != null && _casingLine != null)
            {
                if (_casingBlock == null) _casingBlock = new MaterialPropertyBlock();
                _casingBlock.SetTexture("_BaseMap", casingStripTexture);
                _casingBlock.SetTexture("_MainTex", casingStripTexture);
                _casingLine.SetPropertyBlock(_casingBlock);
            }
            if (glowStripTexture != null && _glowLine != null)
            {
                if (_glowBlock == null) _glowBlock = new MaterialPropertyBlock();
                _glowBlock.SetTexture("_BaseMap", glowStripTexture);
                _glowBlock.SetTexture("_MainTex", glowStripTexture);
                _glowLine.SetPropertyBlock(_glowBlock);
            }
            if (coreStripTexture != null && _coreLine != null)
            {
                if (_coreBlock == null) _coreBlock = new MaterialPropertyBlock();
                _coreBlock.SetTexture("_BaseMap", coreStripTexture);
                _coreBlock.SetTexture("_MainTex", coreStripTexture);
                _coreLine.SetPropertyBlock(_coreBlock);
            }
        }

        private void ApplyPathToLines()
        {
            if (_casingLine != null) { _casingLine.positionCount = _pathPoints.Length; _casingLine.SetPositions(_pathPoints); }
            if (_glowLine != null) { _glowLine.positionCount = _pathPoints.Length; _glowLine.SetPositions(_pathPoints); }
            if (_coreLine != null) { _coreLine.positionCount = _pathPoints.Length; _coreLine.SetPositions(_pathPoints); }
        }

        private Transform GetOrCreateGroup(string groupName)
        {
            Transform g = transform.Find(groupName);
            if (g == null)
            {
                var go = new GameObject(groupName);
                go.transform.SetParent(transform, false);
                g = go.transform;
            }
            return g;
        }

        private void EnsureNodes()
        {
            Transform group = GetOrCreateGroup("Nodes");
            Transform gemGroup = GetOrCreateGroup("NodeGems");
            _nodes.Clear();
            _nodeGems.Clear();

            int needed = _pathPoints.Length;
            while (group.childCount < needed)
            {
                var go = new GameObject("Node_" + group.childCount);
                go.transform.SetParent(group, false);
                go.AddComponent<SpriteRenderer>();
            }
            for (int i = 0; i < group.childCount; i++)
            {
                Transform child = group.GetChild(i);
                bool active = i < needed && nodeSprite != null;
                child.gameObject.SetActive(active);
                if (!active) continue;

                child.position = _pathPoints[i];
                var sr = child.GetComponent<SpriteRenderer>();
                sr.sprite = nodeSprite;
                sr.color = Color.white;
                sr.sortingLayerName = sortingLayerName;
                sr.sortingOrder = baseSortingOrder + 3;
                if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
                _nodes.Add(sr);
            }

            while (gemGroup.childCount < needed)
            {
                var go = new GameObject("Gem_" + gemGroup.childCount);
                go.transform.SetParent(gemGroup, false);
                go.AddComponent<SpriteRenderer>();
            }
            for (int i = 0; i < gemGroup.childCount; i++)
            {
                Transform child = gemGroup.GetChild(i);
                bool active = i < needed && nodeGemSprite != null;
                child.gameObject.SetActive(active);
                if (!active) continue;

                child.position = _pathPoints[i];
                var sr = child.GetComponent<SpriteRenderer>();
                sr.sprite = nodeGemSprite;
                sr.sortingLayerName = sortingLayerName;
                sr.sortingOrder = baseSortingOrder + 4;
                if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
                _nodeGems.Add(sr);
            }
        }

        private void EnsurePulses()
        {
            Transform group = GetOrCreateGroup("Pulses");
            _pulses.Clear();

            int needed = Mathf.Max(0, pulseCount);
            while (group.childCount < needed)
            {
                var go = new GameObject("Pulse_" + group.childCount);
                go.transform.SetParent(group, false);
                go.AddComponent<SpriteRenderer>();
            }
            for (int i = 0; i < group.childCount; i++)
            {
                Transform child = group.GetChild(i);
                bool active = i < needed && pulseSprite != null;
                child.gameObject.SetActive(active);
                if (!active) continue;

                var sr = child.GetComponent<SpriteRenderer>();
                sr.sprite = pulseSprite;
                sr.sortingLayerName = sortingLayerName;
                sr.sortingOrder = baseSortingOrder + 5;
                if (additiveMaterial != null) sr.sharedMaterial = additiveMaterial;
                else if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
                _pulses.Add(sr);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_pathPoints == null || _pathPoints.Length < 2) return;
            Gizmos.color = activeColor;
            for (int i = 1; i < _pathPoints.Length; i++)
                Gizmos.DrawLine(_pathPoints[i - 1], _pathPoints[i]);
        }
    }
}
