#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using TimeClone.Core;
using TimeClone.Puzzle;
using TimeClone.TimeLoop;

namespace TimeClone.EditorTools
{
    public static class TimeCloneLevelBuilder
    {
        private const string PropsDir = "Assets/_Game/Art/Props";
        private const string WireDir = "Assets/_Game/Art/Props/VFX/Wire";
        private const string MatDir = "Assets/_Game/Art/Props/VFX/Materials";
        private const string GroundTilePath = "Assets/_Game/Art/Tilesets/Tiles/Ground_RuleTile.asset";

        [MenuItem("Tools/TimeClone/Build All Levels (1-5)")]
        public static void BuildAllLevels()
        {
            UpgradeLevel01();
            BuildLevel02();
            BuildLevel03();
            BuildLevel04();
            BuildLevel05();
            RegisterBuildSettings();
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Level_01.unity");
            Debug.Log("[TimeCloneLevelBuilder] Built & registered Levels 01-05 successfully!");
        }

        private static void RegisterBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Game/Scenes/Level_01.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Scenes/Level_02.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Scenes/Level_03.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Scenes/Level_04.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Scenes/Level_05.unity", true),
            };
        }

        private static void ClearExtraObjects()
        {
            string[] prefixes = { "Key_", "Wire_", "Button_", "Gate_", "Platform_", "Cannon_" };
            var all = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var go in all)
            {
                if (go == null || go.transform.parent != null) continue;
                foreach (var pref in prefixes)
                {
                    if (go.name.StartsWith(pref))
                    {
                        Object.DestroyImmediate(go);
                        break;
                    }
                }
            }
        }

        private static void PaintTilemap(string[] rows)
        {
            // rows[0] corresponds to y = 5, rows[11] corresponds to y = -6; x runs -10..9 (20 chars)
            var tm = Object.FindFirstObjectByType<Tilemap>();
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(GroundTilePath);
            tm.ClearAllTiles();
            for (int r = 0; r < rows.Length; r++)
            {
                int y = 5 - r;
                string line = rows[r];
                for (int c = 0; c < line.Length; c++)
                {
                    int x = -10 + c;
                    if (line[c] == '#')
                        tm.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }
            // Pad outer columns (-11 and 10) so left/right L-corners match RuleTile inside-corner rules cleanly
            for (int y = -6; y <= 5; y++)
            {
                tm.SetTile(new Vector3Int(-11, y, 0), tile);
                tm.SetTile(new Vector3Int(10, y, 0), tile);
            }
            tm.RefreshAllTiles();

            // Unity 6 CompositeCollider2D rebuild gotcha from AGENTS.md
            var tcol = tm.GetComponent<TilemapCollider2D>();
            var ccol = tm.GetComponent<CompositeCollider2D>();
            if (tcol != null)
            {
                tcol.ProcessTilemapChanges();
                tcol.enabled = false;
                tcol.enabled = true;
            }
            if (ccol != null)
            {
                ccol.GenerateGeometry();
            }
        }

        private static void EnsureBackgroundAndAtmosphere()
        {
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Environment/bg_hutan_timeloop.png");
            var unlitMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/SpriteUnlit_Pixel.mat");

            var oldBg = GameObject.Find("Background_Forest");
            if (oldBg != null) Object.DestroyImmediate(oldBg);
            var bgGo = new GameObject("Background_Forest");
            bgGo.transform.position = new Vector3(0f, -0.375f, 0f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = bgSprite;
            bgSr.sortingLayerName = "Background";
            bgSr.sortingOrder = -20;
            bgSr.color = new Color(0.76f, 0.82f, 0.90f, 1f);
            if (unlitMat != null) bgSr.sharedMaterial = unlitMat;

            var oldIc = GameObject.Find("InsideCorner_Decor");
            if (oldIc != null) Object.DestroyImmediate(oldIc);

            if (Camera.main != null)
                Camera.main.backgroundColor = new Color(0.090f, 0.078f, 0.145f, 1f);
        }

        private static GameManager SetupBase(string title, string nextScene, float loopDur, Vector2 p1Spawn, Vector2 p2Spawn, Vector3 portalPos)
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            gm.levelTitle = title;
            gm.nextSceneName = nextScene;
            gm.loopDuration = loopDur;
            gm.maxClonesPerPlayer = 3;
            gm.autoLoop = true;
            gm.p1Spawn = p1Spawn;
            gm.p2Spawn = p2Spawn;
            if (gm.player1 != null) gm.player1.transform.position = new Vector3(p1Spawn.x, p1Spawn.y, 0f);
            if (gm.player2 != null) gm.player2.transform.position = new Vector3(p2Spawn.x, p2Spawn.y, 0f);
            if (gm.p1SpawnIndicator != null) gm.p1SpawnIndicator.transform.position = new Vector3(p1Spawn.x, p1Spawn.y, 0f);
            if (gm.p2SpawnIndicator != null) gm.p2SpawnIndicator.transform.position = new Vector3(p2Spawn.x, p2Spawn.y, 0f);
            gm.mainButton = null;
            gm.mainGate = null;

            var portal = Object.FindFirstObjectByType<GoalPortal>();
            portal.transform.position = portalPos;
            portal.requiredKeys = new TimeImmuneKey[0];
            gm.goalPortal = portal;
            return gm;
        }

        private static void EnsurePortalSeal(GoalPortal portal, TimeImmuneKey[] keys)
        {
            var lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/key_lock_seal.png");
            var sealT = portal.transform.Find("LockSeal");
            var sealGo = sealT != null ? sealT.gameObject : new GameObject("LockSeal");
            sealGo.transform.SetParent(portal.transform, false);
            sealGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            var sealSr = sealGo.GetComponent<SpriteRenderer>();
            if (sealSr == null) sealSr = sealGo.AddComponent<SpriteRenderer>();
            sealSr.sprite = lockSprite;
            sealSr.sortingLayerName = "Props";
            sealSr.sortingOrder = 3;
            sealSr.enabled = keys != null && keys.Length > 0;
            portal.lockSealOverlay = sealSr;
            portal.requiredKeys = keys;
            EditorUtility.SetDirty(portal);
        }

        private static PressureButton CreateButton(string name, Vector2 pos, Color idleCol, Color activeCol, float holdSec = 0.5f)
        {
            var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/pressure_button.png");
            var runeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/pressure_button_rune.png");
            var unlitMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/SpriteUnlit_Pixel.mat");

            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Interactable");
            if (go.layer < 0) go.layer = 10;
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = btnSprite;
            sr.sortingLayerName = "Props";
            sr.sortingOrder = 2;
            sr.color = Color.white;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2(0f, 0.16f);
            col.size = new Vector2(1.0f, 0.35f);

            var btn = go.AddComponent<PressureButton>();
            btn.idleColor = idleCol;
            btn.activeColor = activeCol;
            btn.holdAfterReleaseSeconds = holdSec;

            var rGo = new GameObject("RuneOverlay");
            rGo.transform.SetParent(go.transform, false);
            var rSr = rGo.AddComponent<SpriteRenderer>();
            rSr.sprite = runeSprite;
            rSr.sortingLayerName = "Props";
            rSr.sortingOrder = 3;
            rSr.color = idleCol;
            if (unlitMat != null) rSr.sharedMaterial = unlitMat;
            btn.runeOverlay = rSr;

            return btn;
        }

        private static DoorGate CreateGate(string name, Vector2 pos, PressureButton[] buttons, bool requireAll, TimeImmuneKey reqKey, Color closedCol, Color openCol)
        {
            var gateSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/door_gate.png");
            var runeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/door_gate_rune.png");
            var lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/key_lock_seal.png");
            var unlitMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/SpriteUnlit_Pixel.mat");

            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = gateSprite;
            sr.sortingLayerName = "Props";
            sr.sortingOrder = 4;
            sr.color = Color.white;

            var col = go.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 0.80f);
            col.size = new Vector2(1.45f, 1.60f);

            var gate = go.AddComponent<DoorGate>();
            gate.buttons = buttons;
            gate.requireAllButtons = requireAll;
            gate.requiredKey = reqKey;
            gate.closedColor = closedCol;
            gate.openColor = openCol;
            gate.openOffset = new Vector3(0f, 1.85f, 0f);

            var rGo = new GameObject("RuneOverlay");
            rGo.transform.SetParent(go.transform, false);
            var rSr = rGo.AddComponent<SpriteRenderer>();
            rSr.sprite = runeSprite;
            rSr.sortingLayerName = "Props";
            rSr.sortingOrder = 5;
            rSr.color = closedCol;
            if (unlitMat != null) rSr.sharedMaterial = unlitMat;
            gate.runeOverlay = rSr;

            if (reqKey != null)
            {
                var sGo = new GameObject("LockSeal");
                sGo.transform.SetParent(go.transform, false);
                sGo.transform.localPosition = new Vector3(0f, 0.82f, 0f);
                var sSr = sGo.AddComponent<SpriteRenderer>();
                sSr.sprite = lockSprite;
                sSr.sortingLayerName = "Props";
                sSr.sortingOrder = 6;
                gate.lockSealOverlay = sSr;
            }
            return gate;
        }

        private static TimeImmuneKey CreateKey(string name, Vector2 pos)
        {
            var keySprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/key_green.png");
            var pulseSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{WireDir}/wire_pulse.png");
            var addMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/GlowAdditive_Pixel.mat");

            var go = new GameObject(name);
            go.layer = 0;
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = keySprite;
            sr.sortingLayerName = "Props";
            sr.sortingOrder = 6;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.44f;

            var halo = new GameObject("GlowHalo");
            halo.transform.SetParent(go.transform, false);
            halo.transform.localScale = Vector3.one * 1.65f;
            var hSr = halo.AddComponent<SpriteRenderer>();
            hSr.sprite = pulseSprite;
            hSr.color = new Color(0.62f, 0.92f, 0.48f, 0.28f);
            hSr.sortingLayerName = "Props";
            hSr.sortingOrder = 5;
            if (addMat != null) hSr.sharedMaterial = addMat;

            var key = go.AddComponent<TimeImmuneKey>();
            key.keyId = "green";
            return key;
        }

        private static MovingPlatform CreateMovingPlatform(string name, Vector2 startPos, Vector3 offset, float speed, PressureButton[] buttons, Color idleCol, Color activeCol)
        {
            var platSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/moving_platform.png");
            var runeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/moving_platform_rune.png");
            var unlitMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/SpriteUnlit_Pixel.mat");

            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.position = new Vector3(startPos.x, startPos.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = platSprite;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 2;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.94f, 0.50f);
            col.offset = new Vector2(0f, 0.02f);

            var mp = go.AddComponent<MovingPlatform>();
            mp.moveOffset = offset;
            mp.moveSpeed = speed;
            mp.returnSpeed = Mathf.Max(2.0f, speed * 0.85f);
            mp.activationButtons = buttons;
            mp.idleColor = idleCol;
            mp.activeColor = activeCol;

            var rGo = new GameObject("RuneOverlay");
            rGo.transform.SetParent(go.transform, false);
            var rSr = rGo.AddComponent<SpriteRenderer>();
            rSr.sprite = runeSprite;
            rSr.sortingLayerName = "Ground";
            rSr.sortingOrder = 3;
            rSr.color = idleCol;
            if (unlitMat != null) rSr.sharedMaterial = unlitMat;
            mp.runeOverlay = rSr;

            return mp;
        }

        private static TimeCannon CreateCannon(string name, Vector2 pos, Vector2 dir, float speed, float initialDelay, float interval)
        {
            var cannonSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/time_cannon.png");
            var orbSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PropsDir}/cannon_orb.png");

            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = cannonSprite;
            sr.sortingLayerName = "Props";
            sr.sortingOrder = 4;
            sr.flipX = dir.x < 0f;

            var col = go.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 0.34f);
            col.size = new Vector2(0.80f, 0.68f);

            var c = go.AddComponent<TimeCannon>();
            c.fireDirection = dir.normalized;
            c.projectileSpeed = speed;
            c.initialDelay = initialDelay;
            c.fireInterval = interval;
            c.projectileSprite = orbSprite;
            c.muzzleOffset = new Vector2(0.68f, 0.38f);
            return c;
        }

        private static PuzzleLinkWire CreateWire(string name, PressureButton btn, DoorGate gate, Vector3[] pts, Color idleCol, Color activeCol, int order = 8, bool thin = false, TimeImmuneKey key = null)
        {
            var go = new GameObject(name);
            var wire = go.AddComponent<PuzzleLinkWire>();
            wire.sourceButton = btn;
            wire.sourceKey = key;
            wire.targetGate = gate;
            wire.worldWaypoints = pts;
            wire.casingColor = Color.white;
            wire.idleColor = idleCol;
            wire.activeColor = activeCol;
            wire.casingStripTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{WireDir}/wire_casing_strip.png");
            wire.coreStripTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{WireDir}/wire_core_strip.png");
            wire.glowStripTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{WireDir}/wire_glow_strip.png");
            wire.nodeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{WireDir}/wire_node_stone.png");
            wire.nodeGemSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{WireDir}/wire_node_gem.png");
            wire.pulseSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{WireDir}/wire_pulse.png");
            wire.unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/SpriteUnlit_Pixel.mat");
            wire.additiveMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/GlowAdditive_Pixel.mat");
            wire.casingWidth = thin ? 0.25f : 0.3125f;
            wire.coreWidth = thin ? 0.09375f : 0.125f;
            wire.glowWidth = thin ? 0.3125f : 0.375f;
            wire.pulseCount = thin ? 3 : 5;
            wire.idleVisiblePulses = thin ? 1 : 2;
            wire.idleGlowAlpha = 0.42f;
            wire.activeGlowAlpha = 0.80f;
            wire.sortingLayerName = "Background";
            wire.baseSortingOrder = order;
            wire.RebuildVisuals();
            EditorUtility.SetDirty(wire);
            return wire;
        }

        private static readonly Color CyanIdle = new Color(0.33f, 0.85f, 0.94f, 1f);
        private static readonly Color CyanActive = new Color(0.75f, 1.00f, 0.78f, 1f);
        private static readonly Color AmberIdle = new Color(0.95f, 0.72f, 0.28f, 1f);
        private static readonly Color AmberActive = new Color(1.00f, 0.94f, 0.65f, 1f);
        private static readonly Color GreenIdle = new Color(0.54f, 0.80f, 0.41f, 1f);
        private static readonly Color GreenActive = new Color(0.92f, 0.97f, 0.78f, 1f);

        private static void UpgradeLevel01()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Level_01.unity");
            var gm = Object.FindFirstObjectByType<GameManager>();
            var portal = Object.FindFirstObjectByType<GoalPortal>();
            gm.levelTitle = "L1: THE FIRST ECHO";
            gm.nextSceneName = "Level_02";
            gm.loopDuration = 10f;

            // Remove old Key_Green / Wire_Key_Green if rebuilding
            var oldK = GameObject.Find("Key_Green"); if (oldK != null) Object.DestroyImmediate(oldK);
            var oldW = GameObject.Find("Wire_Key_Green"); if (oldW != null) Object.DestroyImmediate(oldW);

            var key = CreateKey("Key_Green", new Vector2(-4.5f, 2.75f));
            EnsurePortalSeal(portal, new[] { key });
            CreateWire("Wire_Key_Green", null, null, new[] {
                new Vector3(-4.15f, 2.75f, 0f),
                new Vector3(-3.00f, 2.75f, 0f),
                new Vector3(-3.00f, 3.65f, 0f),
                new Vector3(-0.78f, 3.65f, 0f)
            }, GreenIdle, GreenActive, 7, true, key);
            EnsureBackgroundAndAtmosphere();

            EditorUtility.SetDirty(gm);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void CloneFromLevel01(string targetPath)
        {
            AssetDatabase.CopyAsset("Assets/_Game/Scenes/Level_01.unity", targetPath);
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(targetPath);
            ClearExtraObjects();
        }

        private static void BuildLevel02()
        {
            // L2: CLIMB YOUR PAST — +4 tile ledge MUST be climbed via Head-Boost/Stacking!
            string path = "Assets/_Game/Scenes/Level_02.unity";
            CloneFromLevel01(path);

            PaintTilemap(new[] {
                "#..................#", // y= 5
                "#..................#", // y= 4
                "#..................#", // y= 3
                "#...........######.#", // y= 2  (portal balcony x=2..7, top=3.0)
                "#.###..............#", // y= 1  (key perch x=-9..-7, top=2.0)
                "#........###.......#", // y= 0  (mid bridge x=-1..1, top=1.0)
                "#..#####...........#", // y=-1  (HIGH ledge x=-7..-3, top=0.0 -> +4 above floor -4.0!)
                "#..................#", // y=-2
                "#..................#", // y=-3
                "#..................#", // y=-4
                "####################", // y=-5  (floor top=-4.0)
                "####################", // y=-6
            });

            var gm = SetupBase("L2: CLIMB YOUR PAST", "Level_03", 12f,
                new Vector2(-2.2f, -4f), new Vector2(-1.0f, -4f), new Vector3(4.5f, 3.0f, 0f));
            var btn = CreateButton("Button_Cyan", new Vector2(-5.0f, 0.0f), CyanIdle, CyanActive, 0.6f);
            var key = CreateKey("Key_Green", new Vector2(-8.0f, 2.75f));
            var gate = CreateGate("Gate_Cyan", new Vector2(4.5f, 3.0f), new[] { btn }, false, null, CyanIdle, new Color(0.75f, 1f, 0.78f, 0.5f));
            gm.mainButton = btn; gm.mainGate = gate;
            EnsurePortalSeal(gm.goalPortal, new[] { key });

            CreateWire("Wire_Cyan", btn, gate, new[] {
                new Vector3(-5.0f, 0.12f, 0f),
                new Vector3(-5.0f, 3.55f, 0f),
                new Vector3(3.69f, 3.55f, 0f)
            }, CyanIdle, CyanActive, 8, false);
            CreateWire("Wire_Key_Green", null, null, new[] {
                new Vector3(-7.65f, 2.75f, 0f),
                new Vector3(-6.20f, 2.75f, 0f),
                new Vector3(-6.20f, 4.15f, 0f),
                new Vector3(3.69f, 4.15f, 0f)
            }, GreenIdle, GreenActive, 7, true, key);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void BuildLevel03()
        {
            // L3: TWIN SEALS — BOTH Cyan & Amber buttons must be held simultaneously + Time-Immune Key!
            string path = "Assets/_Game/Scenes/Level_03.unity";
            CloneFromLevel01(path);

            PaintTilemap(new[] {
                "#..................#", // y= 5
                "#..................#", // y= 4
                "#..................#", // y= 3
                "#.......####.......#", // y= 2  (portal platform x=-2..1, top=3.0)
                "#.##............##.#", // y= 1  (key perch left x=-9..-8, top=2.0; right perch x=6..7)
                "#.....##....##.....#", // y= 0  (stepping stones x=-4..-3 & x=2..3, top=1.0)
                "#..................#", // y=-1
                "#.####........####.#", // y=-2  (left btn x=-9..-6, right btn x=5..8, top=-1.0)
                "#..................#", // y=-3
                "#..................#", // y=-4
                "####################", // y=-5  (floor top=-4.0)
                "####################", // y=-6
            });

            var gm = SetupBase("L3: TWIN SEALS", "Level_04", 12f,
                new Vector2(-1.6f, -4f), new Vector2(1.4f, -4f), new Vector3(0.0f, 3.0f, 0f));
            var btnC = CreateButton("Button_Cyan", new Vector2(-7.0f, -1.0f), CyanIdle, CyanActive, 0.5f);
            var btnA = CreateButton("Button_Amber", new Vector2(6.5f, -1.0f), AmberIdle, AmberActive, 0.5f);
            var key = CreateKey("Key_Green", new Vector2(-8.0f, 2.75f));
            var gate = CreateGate("Gate_Twin", new Vector2(0.0f, 3.0f), new[] { btnC, btnA }, true, null, CyanIdle, new Color(0.75f, 1f, 0.78f, 0.5f));
            gm.mainGate = gate;
            EnsurePortalSeal(gm.goalPortal, new[] { key });

            CreateWire("Wire_Cyan", btnC, gate, new[] {
                new Vector3(-6.45f, -0.84f, 0f),
                new Vector3(-5.00f, -0.84f, 0f),
                new Vector3(-5.00f, 3.40f, 0f),
                new Vector3(-0.81f, 3.40f, 0f)
            }, CyanIdle, CyanActive, 8, false);
            CreateWire("Wire_Amber", btnA, gate, new[] {
                new Vector3(5.95f, -0.84f, 0f),
                new Vector3(4.50f, -0.84f, 0f),
                new Vector3(4.50f, 3.40f, 0f),
                new Vector3(0.81f, 3.40f, 0f)
            }, AmberIdle, AmberActive, 8, false);
            CreateWire("Wire_Key_Green", null, null, new[] {
                new Vector3(-7.65f, 2.75f, 0f),
                new Vector3(-6.20f, 2.75f, 0f),
                new Vector3(-6.20f, 3.95f, 0f),
                new Vector3(-0.81f, 3.95f, 0f)
            }, GreenIdle, GreenActive, 7, true, key);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void BuildLevel04()
        {
            // L4: CLOCKWORK BRIDGE — Moving platform controlled by Button_Cyan + Amber Gate + Time-Immune Key!
            string path = "Assets/_Game/Scenes/Level_04.unity";
            CloneFromLevel01(path);

            PaintTilemap(new[] {
                "#..................#", // y= 5
                "#..................#", // y= 4
                "#..................#", // y= 3
                "#............#####.#", // y= 2  (portal upper balcony x=3..7, top=3.0)
                "#.........##.......#", // y= 1  (wall top x=0..1, top=2.0)
                "#.........##.......#", // y= 0
                "#.........##.......#", // y=-1
                "#.........##...###.#", // y=-2  (right Amber button ledge x=5..7, top=-1.0)
                "#.........##.......#", // y=-3
                "#.........##.......#", // y=-4
                "####################", // y=-5  (floor top=-4.0)
                "####################", // y=-6
            });

            var gm = SetupBase("L4: CLOCKWORK BRIDGE", "Level_05", 14f,
                new Vector2(-7.8f, -4f), new Vector2(-6.3f, -4f), new Vector3(5.5f, 3.0f, 0f));

            var btnC = CreateButton("Button_Cyan", new Vector2(-4.5f, -4.0f), CyanIdle, CyanActive, 0.7f);
            var btnA = CreateButton("Button_Amber", new Vector2(6.5f, -1.0f), AmberIdle, AmberActive, 0.7f);
            var key = CreateKey("Key_Green", new Vector2(1.0f, 2.75f));
            var plat = CreateMovingPlatform("Platform_Lift", new Vector2(-2.2f, -2.5f), new Vector3(0f, 4.6f, 0f), 2.8f, new[] { btnC }, CyanIdle, CyanActive);
            var gate = CreateGate("Gate_Amber", new Vector2(5.5f, 3.0f), new[] { btnA }, false, null, AmberIdle, new Color(1f, 0.94f, 0.65f, 0.5f));
            gm.mainGate = gate;
            EnsurePortalSeal(gm.goalPortal, new[] { key });

            CreateWire("Wire_Cyan", btnC, null, new[] {
                new Vector3(-3.95f, -3.84f, 0f),
                new Vector3(-2.20f, -3.84f, 0f),
                new Vector3(-2.20f, -2.75f, 0f)
            }, CyanIdle, CyanActive, 8, false);
            CreateWire("Wire_Amber", btnA, gate, new[] {
                new Vector3(7.05f, -0.84f, 0f),
                new Vector3(8.10f, -0.84f, 0f),
                new Vector3(8.10f, 3.50f, 0f),
                new Vector3(6.31f, 3.50f, 0f)
            }, AmberIdle, AmberActive, 8, false);
            CreateWire("Wire_Key_Green", null, null, new[] {
                new Vector3(1.35f, 2.75f, 0f),
                new Vector3(2.80f, 2.75f, 0f),
                new Vector3(2.80f, 3.70f, 0f),
                new Vector3(4.69f, 3.70f, 0f)
            }, GreenIdle, GreenActive, 7, true, key);
            EnsureBackgroundAndAtmosphere();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void BuildLevel05()
        {
            // L5: THE TIME BASTION — Grand Finale: Cannon + Ghost Time-Shield + Moving Bridge + Twin Seals + Time-Immune Key!
            string path = "Assets/_Game/Scenes/Level_05.unity";
            CloneFromLevel01(path);

            PaintTilemap(new[] {
                "#..................#", // y= 5
                "#..................#", // y= 4
                "#..................#", // y= 3
                "#.......####.......#", // y= 2  (portal platform x=-2..1, top=3.0)
                "#..................#", // y= 1
                "#..................#", // y= 0
                "#..................#", // y=-1
                "#.####........####.#", // y=-2  (left Cyan btn x=-9..-6, right Amber btn x=5..8, top=-1.0)
                "#..................#", // y=-3
                "#.....#............#", // y=-4  (spawn shield block x=-4 protects P1/P2 from cannon!)
                "####################", // y=-5  (floor top=-4.0)
                "####################", // y=-6
            });

            var gm = SetupBase("L5: THE TIME BASTION", "", 15f,
                new Vector2(-7.8f, -4f), new Vector2(-6.3f, -4f), new Vector3(0.0f, 3.0f, 0f));

            var btnC = CreateButton("Button_Cyan", new Vector2(-7.0f, -1.0f), CyanIdle, CyanActive, 0.6f);
            var btnA = CreateButton("Button_Amber", new Vector2(6.5f, -1.0f), AmberIdle, AmberActive, 0.6f);
            var key = CreateKey("Key_Green", new Vector2(5.2f, -3.25f));
            var plat = CreateMovingPlatform("Platform_Bridge", new Vector2(-2.2f, 0.3f), new Vector3(4.4f, 0f, 0f), 2.6f, new PressureButton[0], GreenIdle, GreenActive);
            var cannon = CreateCannon("Cannon_Bastion", new Vector2(8.0f, -4.0f), Vector2.left, 5.2f, 0.7f, 1.55f);
            var gate = CreateGate("Gate_Bastion", new Vector2(0.0f, 3.0f), new[] { btnC, btnA }, true, key, CyanIdle, new Color(0.75f, 1f, 0.78f, 0.5f));
            gm.mainGate = gate;
            EnsurePortalSeal(gm.goalPortal, new[] { key });

            CreateWire("Wire_Cyan", btnC, gate, new[] {
                new Vector3(-7.0f, -0.78f, 0f),
                new Vector3(-7.0f, 3.50f, 0f),
                new Vector3(-0.81f, 3.50f, 0f)
            }, CyanIdle, CyanActive, 8, false);
            CreateWire("Wire_Amber", btnA, gate, new[] {
                new Vector3(6.5f, -0.78f, 0f),
                new Vector3(6.5f, 3.50f, 0f),
                new Vector3(0.81f, 3.50f, 0f)
            }, AmberIdle, AmberActive, 8, false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
    }
}
#endif
