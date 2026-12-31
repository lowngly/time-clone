using System.Collections.Generic;
using UnityEngine;

namespace TimeClone.TimeLoop
{
    /// <summary>
    /// Crisp pixel-art world-space marker showing where a player and their past Ghost Clones
    /// spawn at the start of every synchronized time loop.
    /// Displays active clone slots as tiny diamond pips, pulses gently during loop countdown,
    /// and emits an expanding rewind ring whenever the loop resets.
    /// </summary>
    [ExecuteAlways]
    public class SpawnIndicator : MonoBehaviour
    {
        [Header("Appearance")]
        public Color primaryColor = new Color(0.38f, 0.90f, 1.00f, 1f);
        public Color urgentColor = new Color(1.00f, 0.48f, 0.32f, 1f);
        public int maxCloneSlots = 3;

        [Header("Assets")]
        public Sprite padSprite;
        public Sprite padRuneSprite;
        public Sprite bracketsSprite;
        public Sprite pipSprite;
        public Sprite pipEmptySprite;
        public Sprite burstSprite;
        public Material unlitMaterial;
        public Material additiveMaterial;

        [Header("Sorting")]
        public string sortingLayerName = "Background";
        public int baseSortingOrder = 14;

        private SpriteRenderer _padSr;
        private SpriteRenderer _padGlowSr;
        private SpriteRenderer _bracketsSr;
        private SpriteRenderer _burstSr;
        private readonly List<SpriteRenderer> _pips = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _motes = new List<SpriteRenderer>();

        private int _activeCloneCount;
        private bool _isUrgent;
        private bool _needsRebuild;
        private float _burstTimer = -1f;
        private const float BurstDuration = 0.48f;

        private void OnEnable()
        {
            BuildVisuals();
            UpdateVisualState(0f);
        }

        private void OnValidate()
        {
            _needsRebuild = true;
        }

        public void SetState(int cloneCount, int maxClones, bool urgent)
        {
            _activeCloneCount = cloneCount;
            if (maxClones > 0 && maxClones != maxCloneSlots)
            {
                maxCloneSlots = maxClones;
                BuildVisuals();
            }
            _isUrgent = urgent;
        }

        public void TriggerBurst()
        {
            _burstTimer = 0f;
        }

        [ContextMenu("Rebuild Spawn Indicator")]
        public void BuildVisuals()
        {
            _padSr = GetOrCreateSprite("Pad_Base", new Vector3(0f, -0.0625f, 0f), padSprite, 0, unlitMaterial);
            if (_padSr != null) _padSr.transform.localScale = new Vector3(1.16f, 1.0f, 1f);
            _padGlowSr = GetOrCreateSprite("Pad_Glow", new Vector3(0f, -0.0625f, 0f), padRuneSprite != null ? padRuneSprite : padSprite, 1, additiveMaterial != null ? additiveMaterial : unlitMaterial);
            if (_padGlowSr != null) _padGlowSr.transform.localScale = new Vector3(1.16f, 1.0f, 1f);
            _bracketsSr = GetOrCreateSprite("Holo_Brackets", new Vector3(0f, 0.03125f, 0f), bracketsSprite, 2, unlitMaterial);
            if (_bracketsSr != null) _bracketsSr.transform.localScale = new Vector3(1.12f, 1.06f, 1f);
            _burstSr = GetOrCreateSprite("Rewind_Burst", new Vector3(0f, 0.5625f, 0f), burstSprite, 4, additiveMaterial != null ? additiveMaterial : unlitMaterial);

            // Clone slot diamond pips evenly spaced along the base pad
            Transform pipGroup = GetOrCreateGroup("ClonePips");
            _pips.Clear();
            int count = Mathf.Max(0, maxCloneSlots);
            while (pipGroup.childCount < count)
            {
                var go = new GameObject("Pip_" + pipGroup.childCount);
                go.transform.SetParent(pipGroup, false);
                go.AddComponent<SpriteRenderer>();
            }
            float spacing = 0.25f; // 8 px
            float startX = -((count - 1) * 0.5f) * spacing;
            for (int i = 0; i < pipGroup.childCount; i++)
            {
                Transform c = pipGroup.GetChild(i);
                bool active = i < count && (pipSprite != null || pipEmptySprite != null);
                c.gameObject.SetActive(active);
                if (!active) continue;
                c.localPosition = new Vector3(startX + i * spacing, 0.03125f, 0f);
                var sr = c.GetComponent<SpriteRenderer>();
                sr.sprite = pipEmptySprite != null ? pipEmptySprite : pipSprite;
                sr.sortingLayerName = sortingLayerName;
                sr.sortingOrder = baseSortingOrder + 3;
                if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
                _pips.Add(sr);
            }

            // 2 subtle rising time motes
            Transform moteGroup = GetOrCreateGroup("RisingMotes");
            _motes.Clear();
            int moteCount = 2;
            while (moteGroup.childCount < moteCount)
            {
                var go = new GameObject("Mote_" + moteGroup.childCount);
                go.transform.SetParent(moteGroup, false);
                go.AddComponent<SpriteRenderer>();
            }
            for (int i = 0; i < moteGroup.childCount; i++)
            {
                Transform c = moteGroup.GetChild(i);
                bool active = i < moteCount && pipSprite != null;
                c.gameObject.SetActive(active);
                if (!active) continue;
                var sr = c.GetComponent<SpriteRenderer>();
                sr.sprite = pipSprite;
                sr.sortingLayerName = sortingLayerName;
                sr.sortingOrder = baseSortingOrder + 2;
                if (additiveMaterial != null) sr.sharedMaterial = additiveMaterial;
                else if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
                c.localScale = Vector3.one * 0.65f;
                _motes.Add(sr);
            }
        }

        private void Update()
        {
            if (_needsRebuild)
            {
                _needsRebuild = false;
                BuildVisuals();
            }

            float t = Application.isPlaying ? Time.time : 0f;
            float dt = Application.isPlaying ? Time.deltaTime : 0f;

            if (_burstTimer >= 0f && Application.isPlaying)
            {
                _burstTimer += dt;
                if (_burstTimer >= BurstDuration)
                    _burstTimer = -1f;
            }

            UpdateVisualState(t);
        }

        private void UpdateVisualState(float t)
        {
            Color col = _isUrgent && Application.isPlaying
                ? Color.Lerp(primaryColor, urgentColor, Mathf.Sin(t * 14f) * 0.5f + 0.5f)
                : primaryColor;

            float pulse = Application.isPlaying ? (Mathf.Sin(t * 3.0f) * 0.5f + 0.5f) : 0.5f;
            float urgentBoost = (_isUrgent && Application.isPlaying) ? 0.25f : 0f;

            if (_padSr != null)
            {
                // Preserve exact hand-painted twilight stone & moss colors!
                _padSr.color = Color.white;
            }
            if (_padGlowSr != null)
            {
                _padGlowSr.color = new Color(col.r, col.g, col.b, Mathf.Clamp01(0.58f + pulse * 0.26f + urgentBoost));
                _padGlowSr.transform.localScale = new Vector3(1.16f, 1.0f, 1f);
            }
            if (_bracketsSr != null)
            {
                float bAlpha = Mathf.Clamp01(0.55f + pulse * 0.22f + urgentBoost);
                _bracketsSr.color = new Color(col.r, col.g, col.b, bAlpha);
                float bob = Application.isPlaying ? Mathf.Round(Mathf.Sin(t * 2.2f) * 1.0f) * 0.03125f : 0f;
                _bracketsSr.transform.localPosition = new Vector3(0f, 0.03125f + bob, 0f);
            }

            // Update clone slot pips (empty dark stone diamond vs lit crystal diamond)
            for (int i = 0; i < _pips.Count; i++)
            {
                var sr = _pips[i];
                if (sr == null) continue;
                bool filled = Application.isPlaying && i < _activeCloneCount;
                if (filled)
                {
                    if (pipSprite != null) sr.sprite = pipSprite;
                    sr.color = Color.Lerp(col, Color.white, 0.35f + pulse * 0.20f);
                    sr.transform.localScale = Vector3.one;
                }
                else
                {
                    if (pipEmptySprite != null)
                    {
                        sr.sprite = pipEmptySprite;
                        sr.color = Color.white;
                    }
                    else
                    {
                        sr.sprite = pipSprite;
                        sr.color = new Color(col.r * 0.30f, col.g * 0.30f, col.b * 0.30f, 0.70f);
                    }
                    sr.transform.localScale = Vector3.one;
                }
            }

            // Subtle rising motes
            for (int i = 0; i < _motes.Count; i++)
            {
                var sr = _motes[i];
                if (sr == null) continue;
                if (!Application.isPlaying)
                {
                    sr.transform.localPosition = new Vector3(i == 0 ? -0.25f : 0.25f, 0.35f + i * 0.28f, 0f);
                    sr.color = new Color(col.r, col.g, col.b, 0.25f);
                    continue;
                }
                float cycle = Mathf.Repeat(t * 0.52f + i * 0.5f, 1f);
                float x = (i == 0 ? -0.26f : 0.26f) + Mathf.Sin(t * 2.4f + i * 2.1f) * 0.04f;
                float y = 0.08f + cycle * 0.92f;
                float a = Mathf.Sin(cycle * Mathf.PI) * (0.48f + urgentBoost * 0.7f);
                sr.transform.localPosition = new Vector3(x, y, 0f);
                sr.color = new Color(col.r, col.g, col.b, Mathf.Clamp01(a));
            }

            // Rewind burst ring
            if (_burstSr != null)
            {
                if (_burstTimer >= 0f && Application.isPlaying)
                {
                    float u = Mathf.Clamp01(_burstTimer / BurstDuration);
                    float eased = 1f - (1f - u) * (1f - u);
                    _burstSr.enabled = true;
                    _burstSr.transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.85f, eased);
                    Color bCol = Color.Lerp(col, Color.white, 0.4f * (1f - u));
                    bCol.a = (1f - u) * 0.90f;
                    _burstSr.color = bCol;
                }
                else
                {
                    _burstSr.enabled = false;
                }
            }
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

        private SpriteRenderer GetOrCreateSprite(string childName, Vector3 localPos, Sprite sprite, int orderOffset, Material mat)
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
            go.transform.localPosition = localPos;
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = baseSortingOrder + orderOffset;
            if (mat != null) sr.sharedMaterial = mat;
            return sr;
        }
    }
}
