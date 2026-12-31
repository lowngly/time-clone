using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TimeClone.Player;
using TimeClone.TimeLoop;
using TimeClone.Puzzle;

namespace TimeClone.Core
{
    public enum GameMode
    {
        SoloTimeClone = 0,
        CoopTwoPlayers = 1
    }

    public class GameManager : MonoBehaviour
    {
        [Header("Level Info & Progression")]
        public string levelTitle = "L1: THE FIRST ECHO";
        public string nextSceneName = "";

        [Header("UI Style & Level-Complete Buttons")]
        public Font uiFont;
        public Texture2D replayButtonSheet;
        public Texture2D nextButtonSheet;

        [Header("Mode & Time-Loop Settings")]
        public GameMode mode = GameMode.SoloTimeClone;
        public bool autoLoop = true;
        public float loopDuration = 10f;
        public int maxClonesPerPlayer = 3;
        public AudioClip loopResetSfx;
        public AudioClip hazardHitSfx;
        public AudioClip uiHoverSfx;
        public AudioClip uiClickSfx;
        public AudioClip uiToggleSfx;

        public static GameMode? PersistedMode;

        [Header("Scene References")]
        public PlayerController2D player1;
        public PlayerController2D player2;
        public GhostRecorder p1Recorder;
        public GhostRecorder p2Recorder;
        public GoalPortal goalPortal;
        public PressureButton mainButton;
        public DoorGate mainGate;

        [Header("Spawn Positions")]
        public Vector2 p1Spawn = new Vector2(-5.5f, -4f);
        public Vector2 p2Spawn = new Vector2(-7.0f, -4f);
        public SpawnIndicator p1SpawnIndicator;
        public SpawnIndicator p2SpawnIndicator;

        public int CurrentLoop { get; private set; } = 1;
        public float LoopTimeRemaining { get; private set; }
        public int P1CloneCount => _p1Clones.Count;
        public int P2CloneCount => _p2Clones.Count;

        private readonly List<GhostClone> _p1Clones = new List<GhostClone>();
        private readonly List<GhostClone> _p2Clones = new List<GhostClone>();
        private PressureButton[] _allButtons = new PressureButton[0];
        private DoorGate[] _allGates = new DoorGate[0];
        private TimeImmuneKey[] _allKeys = new TimeImmuneKey[0];
        private MovingPlatform[] _allPlatforms = new MovingPlatform[0];
        private TimeCannon[] _allCannons = new TimeCannon[0];
        private bool _levelWon;
        private float _flashAlpha;
        private Color _flashColor = new Color(0.35f, 0.90f, 1f, 1f);

        private static readonly string[] LevelScenes =
        {
            "Level_01", "Level_02", "Level_03", "Level_04", "Level_05"
        };

        private RuntimeAnimatorController _p1AnimCtrl;
        private Sprite _p1Sprite;
        private RuntimeAnimatorController _p2AnimCtrl;
        private Sprite _p2Sprite;
        private AudioSource _audio;

        private static readonly Color[] P1ClonePalette =
        {
            new Color(0.38f, 0.90f, 1.00f, 0.65f), // cyan
            new Color(0.55f, 1.00f, 0.72f, 0.62f), // mint
            new Color(0.75f, 0.60f, 1.00f, 0.62f)  // lavender
        };

        private static readonly Color[] P2ClonePalette =
        {
            new Color(1.00f, 0.52f, 0.65f, 0.65f), // coral pink
            new Color(1.00f, 0.78f, 0.42f, 0.62f), // warm amber
            new Color(1.00f, 0.45f, 0.90f, 0.62f)  // magenta
        };

        private GUIStyle _badgeStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _timerStyle;
        private GUIStyle _winTitleStyle;
        private GUIStyle _winSubStyle;
        private string _lastHoveredBtn = "";
        private float _lastHoverSfxTime = -10f;

        private void Start()
        {
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }

            if (player1 != null)
            {
                var sr = player1.GetComponent<SpriteRenderer>();
                var anim = player1.GetComponent<Animator>();
                if (sr != null) _p1Sprite = sr.sprite;
                if (anim != null) _p1AnimCtrl = anim.runtimeAnimatorController;
                if (p1Recorder == null) p1Recorder = player1.GetComponent<GhostRecorder>();
            }
            if (player2 != null)
            {
                var sr = player2.GetComponent<SpriteRenderer>();
                var anim = player2.GetComponent<Animator>();
                if (sr != null) _p2Sprite = sr.sprite;
                if (anim != null) _p2AnimCtrl = anim.runtimeAnimatorController;
                if (p2Recorder == null) p2Recorder = player2.GetComponent<GhostRecorder>();
            }

            if (PersistedMode.HasValue)
                mode = PersistedMode.Value;

            _allButtons = FindObjectsByType<PressureButton>(FindObjectsSortMode.None);
            _allGates = FindObjectsByType<DoorGate>(FindObjectsSortMode.None);
            _allKeys = FindObjectsByType<TimeImmuneKey>(FindObjectsSortMode.None);
            _allPlatforms = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None);
            _allCannons = FindObjectsByType<TimeCannon>(FindObjectsSortMode.None);

            if (p1Recorder != null) p1Recorder.SetMaxDuration(loopDuration);
            if (p2Recorder != null) p2Recorder.SetMaxDuration(loopDuration);

            IgnoreBodyCollisionBetweenPlayers();
            CurrentLoop = 1;
            LoopTimeRemaining = loopDuration;
            ApplyMode();
        }

        private void IgnoreBodyCollisionBetweenPlayers()
        {
            if (player1 == null || player2 == null) return;
            var c1 = player1.GetComponent<BoxCollider2D>();
            var c2 = player2.GetComponent<BoxCollider2D>();
            if (c1 != null && c2 != null)
                Physics2D.IgnoreCollision(c1, c2, true);
        }

        private void Update()
        {
            if (_flashAlpha > 0f)
                _flashAlpha = Mathf.Max(0f, _flashAlpha - Time.deltaTime * 2.5f);

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame)
                    ToggleMode();

                if (kb.lKey.wasPressedThisFrame)
                    autoLoop = !autoLoop;

                if (kb.rKey.wasPressedThisFrame)
                    ResetLevel();

                if (!_levelWon && kb.eKey.wasPressedThisFrame)
                    AdvanceLoop();

                if (kb.cKey.wasPressedThisFrame)
                    ClearClones();

                if (_levelWon && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                {
                    PlayUiSfx(uiClickSfx, 0.50f);
                    LoadNextLevel();
                }

                // Quick level select 1..5
                if (kb.digit1Key.wasPressedThisFrame) TryLoadScene("Level_01");
                if (kb.digit2Key.wasPressedThisFrame) TryLoadScene("Level_02");
                if (kb.digit3Key.wasPressedThisFrame) TryLoadScene("Level_03");
                if (kb.digit4Key.wasPressedThisFrame) TryLoadScene("Level_04");
                if (kb.digit5Key.wasPressedThisFrame) TryLoadScene("Level_05");
            }

            if (_levelWon) return;

            CheckWinCondition();
            if (_levelWon) return;

            bool urgent = autoLoop && LoopTimeRemaining <= 2.0f;
            UpdateSpawnIndicators(urgent);

            // Automatic synchronized Time-Loop countdown!
            if (autoLoop)
            {
                LoopTimeRemaining -= Time.deltaTime;
                if (LoopTimeRemaining <= 0f)
                    AdvanceLoop();
            }
        }

        /// <summary>Ends the current loop, turns player recordings into Ghost Clones, rewinds ALL clones to frame 0, and resets players to spawn.</summary>
        public void AdvanceLoop()
        {
            // Snapshot P1 recording into a synchronized Ghost Clone
            if (player1 != null && p1Recorder != null && p1Recorder.HasEnoughFrames)
            {
                Color tint = P1ClonePalette[_p1Clones.Count % P1ClonePalette.Length];
                var clone = CreateGhostCloneObject(
                    "Ghost_P1_Loop" + CurrentLoop,
                    p1Recorder.ConsumeFrames(),
                    _p1AnimCtrl,
                    _p1Sprite,
                    tint,
                    CurrentLoop);
                AddCloneCapped(_p1Clones, clone);
            }
            else if (p1Recorder != null)
            {
                p1Recorder.Clear();
            }

            // Snapshot P2 recording too when in Co-op mode!
            if (mode == GameMode.CoopTwoPlayers && player2 != null && p2Recorder != null && p2Recorder.HasEnoughFrames)
            {
                Color tint = P2ClonePalette[_p2Clones.Count % P2ClonePalette.Length];
                var clone = CreateGhostCloneObject(
                    "Ghost_P2_Loop" + CurrentLoop,
                    p2Recorder.ConsumeFrames(),
                    _p2AnimCtrl,
                    _p2Sprite,
                    tint,
                    CurrentLoop);
                AddCloneCapped(_p2Clones, clone);
            }
            else if (p2Recorder != null)
            {
                p2Recorder.Clear();
            }

            // Rewind ALL existing clones back to t = 0 so every past loop plays in perfect sync!
            foreach (var c in _p1Clones) if (c != null) c.RestartPlayback();
            foreach (var c in _p2Clones) if (c != null) c.RestartPlayback();

            // Rewind active players back to spawn
            if (player1 != null) player1.TeleportTo(p1Spawn);
            if (player2 != null && mode == GameMode.CoopTwoPlayers) player2.TeleportTo(p2Spawn);

            if (p1SpawnIndicator != null) p1SpawnIndicator.TriggerBurst();
            if (p2SpawnIndicator != null && mode == GameMode.CoopTwoPlayers) p2SpawnIndicator.TriggerBurst();

            // Reset puzzle state for the new synchronized loop (Time-Immune keys STAY collected!)
            ResetLoopResettableProps();

            CurrentLoop++;
            LoopTimeRemaining = loopDuration;
            _flashColor = new Color(0.35f, 0.90f, 1f, 1f);
            _flashAlpha = 0.36f;

            if (loopResetSfx != null && _audio != null)
                _audio.PlayOneShot(loopResetSfx, 0.35f);
        }

        public void RespawnPlayerFromHazard(PlayerController2D pc)
        {
            if (pc == null || _levelWon) return;
            Vector2 target = pc == player1 ? p1Spawn : p2Spawn;
            pc.TeleportTo(target);
            if (pc == player1 && p1SpawnIndicator != null) p1SpawnIndicator.TriggerBurst();
            if (pc == player2 && p2SpawnIndicator != null) p2SpawnIndicator.TriggerBurst();
            _flashColor = new Color(1.0f, 0.35f, 0.25f, 1f);
            _flashAlpha = 0.42f;
            if (hazardHitSfx != null && _audio != null)
                _audio.PlayOneShot(hazardHitSfx, 0.45f);
        }

        private void ResetLoopResettableProps()
        {
            if (_allButtons != null)
                foreach (var b in _allButtons) if (b != null) b.ResetButton();
            if (mainButton != null) mainButton.ResetButton();

            if (_allGates != null)
                foreach (var g in _allGates) if (g != null) g.ResetGate();
            if (mainGate != null) mainGate.ResetGate();

            if (_allPlatforms != null)
                foreach (var mp in _allPlatforms) if (mp != null) mp.ResetPlatform();

            if (_allCannons != null)
                foreach (var cn in _allCannons) if (cn != null) cn.ResetCannon();

            var projectiles = FindObjectsByType<CannonProjectile>(FindObjectsSortMode.None);
            foreach (var p in projectiles)
                if (p != null) Destroy(p.gameObject);
        }

        public void LoadNextLevel()
        {
            PersistedMode = mode;
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                TryLoadScene(nextSceneName);
                return;
            }
            string active = SceneManager.GetActiveScene().name;
            int idx = System.Array.IndexOf(LevelScenes, active);
            if (idx >= 0 && idx + 1 < LevelScenes.Length)
                TryLoadScene(LevelScenes[idx + 1]);
            else
                TryLoadScene(LevelScenes[0]);
        }

        private void TryLoadScene(string sceneName)
        {
            PersistedMode = mode;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
        }

        private void AddCloneCapped(List<GhostClone> list, GhostClone clone)
        {
            while (list.Count >= maxClonesPerPlayer)
            {
                if (list[0] != null) Destroy(list[0].gameObject);
                list.RemoveAt(0);
            }
            list.Add(clone);
        }

        private GhostClone CreateGhostCloneObject(
            string goName,
            List<GhostFrame> frames,
            RuntimeAnimatorController animCtrl,
            Sprite fallbackSprite,
            Color tint,
            int loopCreated)
        {
            var go = new GameObject(goName);
            go.layer = LayerMask.NameToLayer("Ghost");
            go.tag = "Player";

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Ghost";
            sr.sortingOrder = 1;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Trigger body presses PressureButtons without blocking active players
            var body = go.AddComponent<BoxCollider2D>();
            body.isTrigger = true;
            body.size = new Vector2(0.56f, 0.90f);
            body.offset = new Vector2(0f, 0.45f);

            // One-way head platform so players can stand & jump on past selves!
            var headGo = new GameObject("HeadPlatform");
            headGo.layer = LayerMask.NameToLayer("Ground");
            headGo.tag = "HeadPlatform";
            headGo.transform.SetParent(go.transform, false);
            var headCol = headGo.AddComponent<BoxCollider2D>();
            headCol.size = new Vector2(0.62f, 0.12f);
            headCol.offset = new Vector2(0f, 0.88f);
            headCol.usedByEffector = true;
            var eff = headGo.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 140f;

            go.AddComponent<Animator>();
            var clone = go.AddComponent<GhostClone>();
            clone.Initialize(frames, animCtrl, fallbackSprite, tint, loopCreated);
            return clone;
        }

        public void ToggleMode()
        {
            mode = mode == GameMode.CoopTwoPlayers ? GameMode.SoloTimeClone : GameMode.CoopTwoPlayers;
            PersistedMode = mode;
            ResetLevel();
        }

        private void ApplyMode()
        {
            bool coop = mode == GameMode.CoopTwoPlayers;
            if (player2 != null) player2.gameObject.SetActive(coop);
            if (p2Recorder != null) p2Recorder.isRecording = coop;
            if (player1 != null) player1.SetInputEnabled(!_levelWon);
            if (player2 != null && coop) player2.SetInputEnabled(!_levelWon);
            if (p1SpawnIndicator != null)
            {
                p1SpawnIndicator.transform.position = new Vector3(p1Spawn.x, p1Spawn.y, 0f);
                p1SpawnIndicator.gameObject.SetActive(true);
            }
            if (p2SpawnIndicator != null)
            {
                p2SpawnIndicator.transform.position = new Vector3(p2Spawn.x, p2Spawn.y, 0f);
                p2SpawnIndicator.gameObject.SetActive(coop);
            }
            UpdateSpawnIndicators(false);
        }

        private void UpdateSpawnIndicators(bool urgent)
        {
            if (p1SpawnIndicator != null)
                p1SpawnIndicator.SetState(_p1Clones.Count, maxClonesPerPlayer, urgent);
            if (p2SpawnIndicator != null && mode == GameMode.CoopTwoPlayers)
                p2SpawnIndicator.SetState(_p2Clones.Count, maxClonesPerPlayer, urgent);
        }

        public void ClearClones()
        {
            foreach (var c in _p1Clones) if (c != null) Destroy(c.gameObject);
            foreach (var c in _p2Clones) if (c != null) Destroy(c.gameObject);
            _p1Clones.Clear();
            _p2Clones.Clear();
            if (p1Recorder != null) p1Recorder.Clear();
            if (p2Recorder != null) p2Recorder.Clear();
        }

        public void ResetLevel()
        {
            _levelWon = false;
            CurrentLoop = 1;
            LoopTimeRemaining = loopDuration;
            ClearClones();
            if (player1 != null) player1.TeleportTo(p1Spawn);
            if (player2 != null) player2.TeleportTo(p2Spawn);
            if (_allKeys != null)
                foreach (var k in _allKeys) if (k != null) k.ResetKeyFull();
            ResetLoopResettableProps();
            if (goalPortal != null) goalPortal.ResetPortal();
            ApplyMode();
        }

        private void CheckWinCondition()
        {
            if (goalPortal == null) return;
            bool won = mode == GameMode.SoloTimeClone
                ? goalPortal.HasPlayer(player1)
                : (goalPortal.HasPlayer(player1) && goalPortal.HasPlayer(player2));

            if (won)
            {
                _levelWon = true;
                goalPortal.PlayWinSfx();
                if (player1 != null) player1.SetInputEnabled(false);
                if (player2 != null) player2.SetInputEnabled(false);
            }
        }

        private void InitStyles()
        {
            if (_badgeStyle != null) return;
            _badgeStyle = new GUIStyle(GUI.skin.box)
            {
                font = uiFont,
                fontSize = 20,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter
            };
            _badgeStyle.normal.textColor = new Color32(0xCE, 0xCE, 0xF7, 0xFF);

            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 20,
                alignment = TextAnchor.MiddleLeft
            };
            _hintStyle.normal.textColor = new Color32(0xCE, 0xCE, 0xF7, 0xEA);

            _timerStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 22,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter
            };
            _timerStyle.normal.textColor = new Color32(0xCE, 0xCE, 0xF7, 0xFF);

            _winTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 84,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter
            };
            _winTitleStyle.normal.textColor = new Color32(0x88, 0xBD, 0x69, 0xFF);

            _winSubStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter
            };
            _winSubStyle.normal.textColor = new Color32(0xCE, 0xCE, 0xF7, 0xFF);
        }

        private void OnGUI()
        {
            InitStyles();

            // Rewind / hazard flash overlay
            if (_flashAlpha > 0f)
            {
                var prevC = GUI.color;
                GUI.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevC;
            }

            // TOP-CENTER: Prominent TIME-LOOP BAR!
            float barW = 280f;
            float barX = Screen.width * 0.5f - barW * 0.5f;
            float ratio = loopDuration > 0f ? Mathf.Clamp01(LoopTimeRemaining / loopDuration) : 0f;
            bool urgent = autoLoop && LoopTimeRemaining <= 2.0f;

            GUI.Box(new Rect(barX, 10, barW, 28), "");
            if (autoLoop)
            {
                var prev = GUI.color;
                GUI.color = urgent ? new Color(1f, 0.42f, 0.30f, 1f) : new Color(0.22f, 0.85f, 1f, 1f);
                GUI.Box(new Rect(barX + 2, 12, (barW - 4) * ratio, 24), "");
                GUI.color = prev;
            }
            string loopText = autoLoop
                ? "LOOP #" + CurrentLoop + "   |   " + Mathf.Max(0f, LoopTimeRemaining).ToString("0.0") + "s"
                : "LOOP #" + CurrentLoop + "   |   AUTO: OFF";
            GUI.Label(new Rect(barX, 10, barW, 28), loopText, _timerStyle);

            // Clones counter + Time-Immune Key badge right below timer
            int totalKeys = _allKeys != null ? _allKeys.Length : 0;
            int gotKeys = 0;
            if (_allKeys != null)
                foreach (var k in _allKeys) if (k != null && k.IsCollected) gotKeys++;

            string cloneInfo = mode == GameMode.CoopTwoPlayers
                ? "Ghosts: P1 (" + _p1Clones.Count + "/" + maxClonesPerPlayer + ")  P2 (" + _p2Clones.Count + "/" + maxClonesPerPlayer + ")"
                : "Ghosts: " + _p1Clones.Count + "/" + maxClonesPerPlayer;
            if (totalKeys > 0)
                cloneInfo += gotKeys >= totalKeys ? "  |  KEY: " + gotKeys + "/" + totalKeys + " ✓" : "  |  KEY: " + gotKeys + "/" + totalKeys;
            GUI.Label(new Rect(barX - 40, 38, barW + 80, 20), cloneInfo, _timerStyle);

            // TOP-RIGHT: Mode + Auto-Loop buttons (with hover SFX per Visitasi 2!)
            string newHover = "";
            Vector2 mousePos = Event.current != null ? Event.current.mousePosition : new Vector2(-999f, -999f);

            Rect modeRect = new Rect(Screen.width - 236, 10, 224, 28);
            if (modeRect.Contains(mousePos)) newHover = "mode";
            string modeLabel = mode == GameMode.CoopTwoPlayers
                ? "MODE: 2P CO-OP  [TAB]"
                : "MODE: SOLO LOOP  [TAB]";
            if (GUI.Button(modeRect, modeLabel, _badgeStyle))
            {
                PlayUiSfx(uiToggleSfx != null ? uiToggleSfx : uiClickSfx, 0.50f);
                ToggleMode();
            }

            Rect autoRect = new Rect(Screen.width - 236, 42, 224, 24);
            if (autoRect.Contains(mousePos)) newHover = "auto";
            string autoLabel = autoLoop ? "AUTO-LOOP: ON  [L]" : "AUTO-LOOP: OFF  [L]";
            if (GUI.Button(autoRect, autoLabel, _badgeStyle))
            {
                PlayUiSfx(uiToggleSfx != null ? uiToggleSfx : uiClickSfx, 0.45f);
                autoLoop = !autoLoop;
            }

            // TOP-LEFT: Level Title + Controls
            string ctrl = mode == GameMode.CoopTwoPlayers
                ? levelTitle + "\nP1: WASD | P2: Arrows | E: Loop | R: Reset | [1-5]: Lv"
                : levelTitle + "\nP1: WASD | E: Loop | C: Clear | R: Reset | [1-5]: Lv";
            GUI.Label(new Rect(14, 10, 390, 42), ctrl, _hintStyle);

            // Goal count in Co-op
            if (goalPortal != null && !_levelWon && mode == GameMode.CoopTwoPlayers && goalPortal.PlayersInsideCount > 0)
                GUI.Label(new Rect(barX, 58, barW, 22), "PORTAL: " + goalPortal.PlayersInsideCount + " / 2", _winSubStyle);

            // Win overlay
            if (_levelWon)
            {
                var prev = GUI.color;
                GUI.color = new Color32(0x04, 0x04, 0x1F, 0xD8);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;

                float cx = Screen.width * 0.5f;
                float cy = Screen.height * 0.5f;

                string cleanTitle = levelTitle;
                int colonIdx = cleanTitle.IndexOf(':');
                if (colonIdx >= 0 && colonIdx + 1 < cleanTitle.Length)
                    cleanTitle = cleanTitle.Substring(colonIdx + 1).Trim();

                GUI.Label(new Rect(0, cy - 118, Screen.width, 96),
                    cleanTitle + " CLEAR!", _winTitleStyle);

                // Crisp 3-frame animated Replay & Next stone buttons (96x96 = exact 3x pixel scale of 32x32!)
                float btnSize = 96f;
                float gap = 44f;
                Rect replayRect = new Rect(cx - btnSize - gap * 0.5f, cy - 4f, btnSize, btnSize);
                Rect nextRect = new Rect(cx + gap * 0.5f, cy - 4f, btnSize, btnSize);

                if (DrawSheetButton(replayRect, replayButtonSheet, mousePos, "replay", ref newHover))
                {
                    PlayUiSfx(uiClickSfx, 0.50f);
                    ResetLevel();
                }
                GUI.Label(new Rect(replayRect.x - 16f, replayRect.yMax + 6f, replayRect.width + 32f, 28f),
                    "REPLAY [R]", _winSubStyle);

                if (DrawSheetButton(nextRect, nextButtonSheet, mousePos, "next", ref newHover))
                {
                    PlayUiSfx(uiClickSfx, 0.50f);
                    LoadNextLevel();
                }
                GUI.Label(new Rect(nextRect.x - 24f, nextRect.yMax + 6f, nextRect.width + 48f, 28f),
                    !string.IsNullOrEmpty(nextSceneName) ? "NEXT [ENTER]" : "AGAIN [ENTER]", _winSubStyle);
            }

            if (Event.current != null && Event.current.type == EventType.Repaint && newHover != _lastHoveredBtn)
            {
                if (!string.IsNullOrEmpty(newHover) && Time.unscaledTime - _lastHoverSfxTime >= 0.12f)
                {
                    PlayUiSfx(uiHoverSfx, 0.35f);
                    _lastHoverSfxTime = Time.unscaledTime;
                }
                _lastHoveredBtn = newHover;
            }
        }

        private bool DrawSheetButton(Rect rect, Texture2D sheet, Vector2 mousePos, string id, ref string newHover)
        {
            bool hovered = rect.Contains(mousePos);
            if (hovered) newHover = id;
            int ctrlId = GUIUtility.GetControlID(FocusType.Passive);
            bool pressed = false;
            bool clicked = false;

            var e = Event.current;
            if (e != null)
            {
                if (e.type == EventType.MouseDown && e.button == 0 && hovered)
                {
                    GUIUtility.hotControl = ctrlId;
                    e.Use();
                }
                else if (e.type == EventType.MouseUp && e.button == 0 && GUIUtility.hotControl == ctrlId)
                {
                    GUIUtility.hotControl = 0;
                    if (hovered) clicked = true;
                    e.Use();
                }
                pressed = hovered && (GUIUtility.hotControl == ctrlId || (InputSystemMousePressed()));
            }

            if (sheet != null)
            {
                int frame = pressed ? 2 : (hovered ? 1 : 0);
                Rect uv = new Rect(frame / 3f, 0f, 1f / 3f, 1f);
                GUI.DrawTextureWithTexCoords(rect, sheet, uv, true);
            }
            else
            {
                if (GUI.Button(rect, id.ToUpper(), _badgeStyle))
                    clicked = true;
            }
            return clicked;
        }

        private static bool InputSystemMousePressed()
        {
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
        }

        private void PlayUiSfx(AudioClip clip, float vol)
        {
            AudioManager.PlayUiOneShot(clip, vol);
        }
    }
}
