#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Week3.EditorTools
{
    /// <summary>
    /// Builds the playable level scene from Assets/Tools~/level_layout.txt:
    /// the tilemaps, the player, both enemies, coins, the finish flag, the camera, the
    /// audio sources and the mobile HUD (virtual joystick, jump button, safe area).
    ///
    /// Menu: Tools > Week 3 > Rebuild Level Scene.
    /// The scene is also built automatically the first time the project is opened, so a fresh
    /// copy of this project only needs to be added in Unity Hub and opened.
    /// </summary>
    public static class LevelBuilder
    {
        const int PixelsPerUnit = 16;
        public const string ScenePath = "Assets/Scenes/Level.unity";
        const string LayoutPath = "Assets/Tools~/level_layout.txt";

        [MenuItem("Tools/Week 3/Rebuild Level Scene", false, 0)]
        public static void RebuildFromMenu()
        {
            BuildScene();
            EditorUtility.DisplayDialog(
                "Week 3",
                "Level scene rebuilt and saved to " + ScenePath + ".\nPress Play to run it.",
                "OK");
        }

        [MenuItem("Tools/Week 3/Open Level Scene", false, 1)]
        public static void OpenLevelScene()
        {
            if (SceneExists()) EditorSceneManager.OpenScene(ScenePath);
            else BuildScene();
        }

        public static void BuildScene()
        {
            EnsureFolders();
            ConfigureArtImporters();

            Dictionary<char, Tile> tiles = CreateTileAssets();
            string[] rows = ReadLayout();
            int width = 1;
            for (int i = 0; i < rows.Length; i++) width = Mathf.Max(width, rows[i].Length);
            int height = rows.Length;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ------------------------------------------------------------------ camera
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.45f, 0.73f, 0.9f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            cameraGo.transform.position = new Vector3(width * 0.5f, height * 0.5f, -10f);
            cameraGo.AddComponent<AudioListener>();
            CameraFollow follow = cameraGo.AddComponent<CameraFollow>();
            follow.Setup(null, new Rect(0f, 0f, width, height));

            // ------------------------------------------------------------------ tilemaps
            GameObject gridGo = new GameObject("Grid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Tilemap groundMap = CreateTilemap(gridGo.transform, "Ground", 0);
            Tilemap platformMap = CreateTilemap(gridGo.transform, "Platforms", 1);
            Tilemap hazardMap = CreateTilemap(gridGo.transform, "Hazards", 2);

            SetupSolidTilemap(groundMap);
            SetupOneWayTilemap(platformMap);
            SetupHazardTilemap(hazardMap);

            // ------------------------------------------------------------------ tiles + markers
            List<Vector3> coinPositions = new List<Vector3>();
            List<Vector3> patrolPositions = new List<Vector3>();
            List<Vector3> chasePositions = new List<Vector3>();
            Vector3 spawnPosition = new Vector3(2f, 2f, 0f);
            Vector3 finishPosition = new Vector3(width - 3f, 2f, 0f);
            bool hasFinish = false;

            for (int row = 0; row < height; row++)
            {
                string line = rows[row];
                int cellY = height - 1 - row;

                for (int x = 0; x < line.Length; x++)
                {
                    char symbol = line[x];
                    Vector3Int cell = new Vector3Int(x, cellY, 0);

                    switch (symbol)
                    {
                        case '#':
                            groundMap.SetTile(cell, IsSolid(rows, row - 1, x) ? tiles['#'] : tiles['G']);
                            break;
                        case 'B':
                            groundMap.SetTile(cell, tiles['B']);
                            break;
                        case '=':
                            platformMap.SetTile(cell, tiles['=']);
                            break;
                        case '^':
                            hazardMap.SetTile(cell, tiles['^']);
                            break;
                        case 'o':
                            coinPositions.Add(new Vector3(x + 0.5f, cellY + 0.5f, 0f));
                            break;
                        case 'S':
                            patrolPositions.Add(new Vector3(x + 0.5f, SurfaceY(rows, row, x), 0f));
                            break;
                        case 'b':
                            chasePositions.Add(new Vector3(x + 0.5f, SurfaceY(rows, row, x), 0f));
                            break;
                        case 'P':
                            spawnPosition = new Vector3(x + 0.5f, SurfaceY(rows, row, x), 0f);
                            break;
                        case 'F':
                            finishPosition = new Vector3(x + 0.5f, SurfaceY(rows, row, x), 0f);
                            hasFinish = true;
                            break;
                    }
                }
            }

            // ------------------------------------------------------------------ prefabs
            GameObject coinPrefab = CreateCoinPrefab();
            GameObject patrolPrefab = CreatePatrolPrefab();
            GameObject chasePrefab = CreateChasePrefab();
            GameObject flagPrefab = CreateFinishPrefab();

            foreach (Vector3 position in coinPositions) InstantiatePrefab(coinPrefab, scene, position);
            foreach (Vector3 position in patrolPositions) InstantiatePrefab(patrolPrefab, scene, position);
            foreach (Vector3 position in chasePositions) InstantiatePrefab(chasePrefab, scene, position);
            if (hasFinish) InstantiatePrefab(flagPrefab, scene, finishPosition);

            // ------------------------------------------------------------------ player
            GameObject playerGo = CreatePlayer(scene, spawnPosition);
            PlayerController player = playerGo.GetComponent<PlayerController>();

            GameObject spawnGo = new GameObject("SpawnPoint");
            spawnGo.transform.position = spawnPosition;

            // ------------------------------------------------------------------ managers
            GameObject managerGo = new GameObject("GameManager");
            GameManager gameManager = managerGo.AddComponent<GameManager>();
            AudioManager audioManager = managerGo.AddComponent<AudioManager>();
            audioManager.music = LoadClip("Assets/Audio/Music/music_level.wav");
            audioManager.jump = LoadClip("Assets/Audio/SFX/sfx_jump.wav");
            audioManager.coin = LoadClip("Assets/Audio/SFX/sfx_coin.wav");
            audioManager.death = LoadClip("Assets/Audio/SFX/sfx_death.wav");
            audioManager.win = LoadClip("Assets/Audio/SFX/sfx_win.wav");
            audioManager.stomp = LoadClip("Assets/Audio/SFX/sfx_stomp.wav");

            ParticleBurst burst = managerGo.AddComponent<ParticleBurst>();
            burst.dotSprite = LoadSprite("Sprites", "particle_dot");

            gameManager.Setup(player, spawnGo.transform);
            follow.Setup(playerGo.transform, new Rect(0f, 0f, width, height));

            // ------------------------------------------------------------------ UI
            BuildHud(scene);

            // ------------------------------------------------------------------ project settings
            ApplyPlayerSettings();

            // ------------------------------------------------------------------ save
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = null;
            Debug.Log("Week 3: level scene built at " + ScenePath + " (" + coinPositions.Count + " coins).");
        }

        // ---------------------------------------------------------------------- level helpers

        /// <summary>True once the scene has been generated and saved.</summary>
        public static bool SceneExists()
        {
            return File.Exists(Path.Combine(Application.dataPath, "Scenes/Level.unity"));
        }

        static string[] ReadLayout()
        {
            string path = Path.Combine(Application.dataPath, LayoutPath.Substring("Assets/".Length));
            if (!File.Exists(path))
                throw new FileNotFoundException("Level layout not found: " + path);

            string[] raw = File.ReadAllLines(path);
            List<string> rows = new List<string>();
            for (int i = 0; i < raw.Length; i++)
            {
                if (string.IsNullOrEmpty(raw[i])) continue;
                rows.Add(raw[i]);
            }
            return rows.ToArray();
        }

        static bool IsSolid(string[] rows, int row, int x)
        {
            if (row < 0 || row >= rows.Length) return false;
            if (x < 0 || x >= rows[row].Length) return false;
            char c = rows[row][x];
            return c == '#' || c == 'B';
        }

        /// <summary>Top of the first solid cell below a marker, so enemies and the flag stand on the floor.</summary>
        static float SurfaceY(string[] rows, int row, int x)
        {
            for (int r = row + 1; r < rows.Length; r++)
            {
                if (x >= rows[r].Length) break;
                char c = rows[r][x];
                if (c == '#' || c == 'B' || c == '=') return rows.Length - 1 - r + 1f;
            }
            return rows.Length - 1 - row + 0.5f;
        }

        // ---------------------------------------------------------------------- tilemaps

        static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tilemap = go.AddComponent<Tilemap>();
            TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            return tilemap;
        }

        static void SetupSolidTilemap(Tilemap tilemap)
        {
            GameObject go = tilemap.gameObject;
            // Keep the tilemap collider native and explicit. The CompositeCollider2D
            // cache in the generated scene was empty in some Unity versions, allowing
            // the player to fall through every solid tile.
            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            TilemapCollider2D collider = go.AddComponent<TilemapCollider2D>();
            collider.usedByComposite = false;
            go.AddComponent<LevelGeometry>();
        }

        static void SetupOneWayTilemap(Tilemap tilemap)
        {
            GameObject go = tilemap.gameObject;

            // One-way platforms: the tile collider feeds a PlatformEffector2D, so the player
            // can jump up through the wooden planks and land on top of them.
            TilemapCollider2D collider = go.AddComponent<TilemapCollider2D>();
            collider.usedByEffector = true;

            PlatformEffector2D effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            effector.surfaceArc = 170f;

            go.AddComponent<LevelGeometry>();
        }

        static void SetupHazardTilemap(Tilemap tilemap)
        {
            GameObject go = tilemap.gameObject;
            TilemapCollider2D collider = go.AddComponent<TilemapCollider2D>();
            collider.isTrigger = true;
            go.AddComponent<Hazard>();
        }

        // ---------------------------------------------------------------------- prefabs

        static GameObject CreateCoinPrefab()
        {
            GameObject go = new GameObject("Coin");

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite("Sprites", "coin_0");
            renderer.sortingOrder = 5;

            SpriteFrameAnimator animator = go.AddComponent<SpriteFrameAnimator>();
            animator.frames = new[]
            {
                LoadSprite("Sprites", "coin_0"),
                LoadSprite("Sprites", "coin_1"),
                LoadSprite("Sprites", "coin_2"),
                LoadSprite("Sprites", "coin_3")
            };
            animator.framesPerSecond = 9f;

            CircleCollider2D collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.34f;

            go.AddComponent<Coin>();
            return SavePrefab(go, "Assets/Prefabs/Coin.prefab");
        }

        static GameObject CreatePatrolPrefab()
        {
            GameObject go = CreateEnemyObject("Patrol Enemy", "enemy_patrol_0", "enemy_patrol_1");
            PatrolEnemy enemy = go.AddComponent<PatrolEnemy>();
            enemy.moveSpeed = 2.6f;
            return SavePrefab(go, "Assets/Prefabs/Patrol Enemy.prefab");
        }

        static GameObject CreateChasePrefab()
        {
            GameObject go = CreateEnemyObject("Chase Enemy", "enemy_chase_0", "enemy_chase_1");
            ChaseEnemy enemy = go.AddComponent<ChaseEnemy>();
            enemy.moveSpeed = 2.2f;
            return SavePrefab(go, "Assets/Prefabs/Chase Enemy.prefab");
        }

        static GameObject CreateEnemyObject(string name, string frameA, string frameB)
        {
            GameObject go = new GameObject(name);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite("Sprites", frameA);
            renderer.sortingOrder = 8;

            SpriteFrameAnimator animator = go.AddComponent<SpriteFrameAnimator>();
            animator.frames = new[]
            {
                LoadSprite("Sprites", frameA),
                LoadSprite("Sprites", frameB)
            };
            animator.framesPerSecond = 4f;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 3f;
            body.freezeRotation = true;

            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.82f, 0.82f);
            collider.offset = new Vector2(0f, 0.44f);

            return go;
        }

        static GameObject CreateFinishPrefab()
        {
            GameObject go = new GameObject("Finish Flag");

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite("Sprites", "finish_flag");
            renderer.sortingOrder = 3;

            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(1f, 2f);
            collider.offset = new Vector2(0f, 1f);

            go.AddComponent<FinishFlag>();
            return SavePrefab(go, "Assets/Prefabs/Finish Flag.prefab");
        }

        static GameObject SavePrefab(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static void InstantiatePrefab(GameObject prefab, Scene scene, Vector3 position)
        {
            if (prefab == null) return;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.position = position;
        }

        // ---------------------------------------------------------------------- player

        static GameObject CreatePlayer(Scene scene, Vector3 position)
        {
            GameObject go = new GameObject("Player");
            go.transform.position = position;

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite("Sprites", "player_idle_0");
            renderer.sortingOrder = 10;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.5f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.62f, 0.96f);
            collider.offset = new Vector2(0f, 0.48f);

            go.AddComponent<PlayerController>();

            PlayerAnimator animator = go.AddComponent<PlayerAnimator>();
            animator.idle = new[]
            {
                LoadSprite("Sprites", "player_idle_0"),
                LoadSprite("Sprites", "player_idle_1")
            };
            animator.run = new[]
            {
                LoadSprite("Sprites", "player_run_0"),
                LoadSprite("Sprites", "player_run_1"),
                LoadSprite("Sprites", "player_run_2"),
                LoadSprite("Sprites", "player_run_3")
            };
            animator.jump = new[] { LoadSprite("Sprites", "player_jump_0") };
            animator.framesPerSecond = 10f;

            return go;
        }

        // ---------------------------------------------------------------------- HUD

        static void BuildHud(Scene scene)
        {
            GameObject canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(null);

            GameObject safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform safeRect = safeGo.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeArea>();

            Font font = BuiltinFont();

            Text coinText = CreateText(safeGo.transform, "CoinText", "Coins  0 / 0", font, 44,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -36f), new Vector2(560f, 64f),
                TextAnchor.MiddleLeft);

            Text livesText = CreateText(safeGo.transform, "LivesText", "Lives  3", font, 40,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -104f), new Vector2(560f, 64f),
                TextAnchor.MiddleLeft);

            Text frameText = CreateText(safeGo.transform, "FrameStats", "FPS", font, 26,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(1100f, 44f),
                TextAnchor.MiddleCenter);
            frameText.color = new Color(1f, 1f, 1f, 0.9f);
            FrameStats frameStats = frameText.gameObject.AddComponent<FrameStats>();
            frameStats.Setup(frameText);

            // sound toggle
            GameObject muteGo = CreateImage(safeGo.transform, "MuteButton", LoadSprite("UI", "ui_button_round"),
                new Color(1f, 1f, 1f, 0.9f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -32f), new Vector2(112f, 112f));
            muteGo.GetComponent<Image>().raycastTarget = true;
            Button muteButton = muteGo.AddComponent<Button>();
            muteButton.targetGraphic = muteGo.GetComponent<Image>();
            Text muteLabel = CreateText(muteGo.transform, "Label", "Sound", font, 26,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 40f),
                TextAnchor.MiddleCenter);
            muteLabel.color = Color.black;

            GameObject pauseGo = CreateImage(safeGo.transform, "PauseButton", LoadSprite("UI", "ui_button_round"),
                new Color(1f, 1f, 1f, 0.9f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-174f, -32f), new Vector2(112f, 112f));
            pauseGo.GetComponent<Image>().raycastTarget = true;
            Button pauseButton = pauseGo.AddComponent<Button>();
            pauseButton.targetGraphic = pauseGo.GetComponent<Image>();
            Text pauseLabel = CreateText(pauseGo.transform, "Label", "Pause", font, 24,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 40f),
                TextAnchor.MiddleCenter);
            pauseLabel.color = Color.black;

            // virtual joystick
            GameObject joystickGo = CreateImage(safeGo.transform, "Joystick", LoadSprite("UI", "ui_joystick_base"),
                new Color(1f, 1f, 1f, 0.82f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(210f, 160f), new Vector2(152f, 152f));
            joystickGo.GetComponent<Image>().raycastTarget = true;

            GameObject knobGo = CreateImage(joystickGo.transform, "Knob", LoadSprite("UI", "ui_joystick_knob"),
                new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(88f, 88f));
            knobGo.GetComponent<Image>().raycastTarget = false;

            VirtualJoystick joystick = joystickGo.AddComponent<VirtualJoystick>();
            joystick.background = joystickGo.GetComponent<RectTransform>();
            joystick.knob = knobGo.GetComponent<RectTransform>();
            joystick.radius = 54f;

            // jump button
            GameObject jumpGo = CreateImage(safeGo.transform, "JumpButton", LoadSprite("UI", "ui_button_jump"),
                new Color(1f, 1f, 1f, 0.82f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-260f, 160f), new Vector2(140f, 140f));
            jumpGo.GetComponent<Image>().raycastTarget = true;
            jumpGo.AddComponent<JumpButton>();

            // end-of-level panels
            GameObject completePanel = CreatePanel(canvasGo.transform, "CompletePanel", new Vector2(960f, 480f));
            CreateText(completePanel.transform, "Title", "Level Complete!", font, 68,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(900f, 100f),
                TextAnchor.MiddleCenter);
            CreateText(completePanel.transform, "Subtitle", "You reached the flag.", font, 34,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 60f),
                TextAnchor.MiddleCenter);
            Button playAgain = CreateButton(completePanel.transform, "PlayAgainButton", "Play Again", font,
                new Vector2(0f, -110f));

            GameObject gameOverPanel = CreatePanel(canvasGo.transform, "GameOverPanel", new Vector2(960f, 480f));
            CreateText(gameOverPanel.transform, "Title", "Out of Lives", font, 68,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(900f, 100f),
                TextAnchor.MiddleCenter);
            CreateText(gameOverPanel.transform, "Subtitle", "The spikes got you.", font, 34,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 60f),
                TextAnchor.MiddleCenter);
            Button retry = CreateButton(gameOverPanel.transform, "RetryButton", "Try Again", font,
                new Vector2(0f, -110f));

            GameObject mainMenuPanel = CreatePanel(canvasGo.transform, "MainMenuPanel", new Vector2(1920f, 1080f));
            RectTransform mainMenuRect = mainMenuPanel.GetComponent<RectTransform>();
            mainMenuRect.anchorMin = Vector2.zero;
            mainMenuRect.anchorMax = Vector2.one;
            mainMenuRect.offsetMin = Vector2.zero;
            mainMenuRect.offsetMax = Vector2.zero;
            CreateText(mainMenuPanel.transform, "Title", "Coin Quest", font, 100,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1500f, 150f),
                TextAnchor.MiddleCenter);
            CreateText(mainMenuPanel.transform, "Subtitle", "Collect the coins. Reach the flag.", font, 42,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1500f, 80f),
                TextAnchor.MiddleCenter);
            Button startButton = CreateButton(mainMenuPanel.transform, "StartButton", "Play", font, new Vector2(0f, -100f));

            GameObject pausePanel = CreatePanel(canvasGo.transform, "PausePanel", new Vector2(960f, 700f));
            CreateText(pausePanel.transform, "Title", "Paused", font, 72,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(900f, 100f),
                TextAnchor.MiddleCenter);
            Button resumeButton = CreateButton(pausePanel.transform, "ResumeButton", "Resume", font, new Vector2(0f, 100f));
            Button restartPauseButton = CreateButton(pausePanel.transform, "RestartButton", "Restart Level", font, new Vector2(0f, -20f));
            Button returnToMenuButton = CreateButton(pausePanel.transform, "MainMenuButton", "Main Menu", font, new Vector2(0f, -140f));

            completePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            mainMenuPanel.SetActive(false);
            pausePanel.SetActive(false);

            HudUI hud = safeGo.AddComponent<HudUI>();
            hud.coinText = coinText;
            hud.livesText = livesText;
            hud.muteLabel = muteLabel;
            hud.muteButton = muteButton;
            hud.playAgainButton = playAgain;
            hud.retryButton = retry;
            hud.completePanel = completePanel;
            hud.gameOverPanel = gameOverPanel;
            hud.startButton = startButton;
            hud.pauseButton = pauseButton;
            hud.resumeButton = resumeButton;
            hud.returnToMenuButton = returnToMenuButton;
            hud.mainMenuPanel = mainMenuPanel;
            hud.pausePanel = pausePanel;
            restartPauseButton.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.RestartLevel(); });
        }

        static Font BuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return font;
        }

        static GameObject CreateImage(Transform parent, string name, Sprite sprite, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            return go;
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int fontSize,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 rectSize, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);

            Text text = go.GetComponent<Text>();
            text.text = content;
            text.font = font;
            text.material = font != null ? font.material : null;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = rectSize;

            return text;
        }

        static GameObject CreatePanel(Transform parent, string name, Vector2 size)
        {
            GameObject go = CreateImage(parent, name, LoadSprite("Sprites", "white_square"),
                new Color(0.07f, 0.08f, 0.13f, 0.92f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, size);
            go.GetComponent<Image>().raycastTarget = true;
            return go;
        }

        static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 position)
        {
            GameObject go = CreateImage(parent, name, LoadSprite("UI", "ui_button_round"),
                new Color(0.35f, 0.8f, 0.55f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                position, new Vector2(360f, 96f));
            go.GetComponent<Image>().raycastTarget = true;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();

            CreateText(go.transform, "Label", label, font, 40,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 70f),
                TextAnchor.MiddleCenter).color = Color.white;

            return button;
        }

        // ---------------------------------------------------------------------- assets

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Week 3 Coursework";
            PlayerSettings.productName = "Coin Quest";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.example.week3platformer");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.example.week3platformer");
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
        }

        static void EnsureFolders()
        {
            string[] folders = { "Assets/Scenes", "Assets/Tiles", "Assets/Prefabs" };
            for (int i = 0; i < folders.Length; i++)
            {
                if (AssetDatabase.IsValidFolder(folders[i])) continue;
                string parent = Path.GetDirectoryName(folders[i]);
                if (parent != null) parent = parent.Replace('\\', '/');
                string leaf = Path.GetFileName(folders[i]);
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }

        static Dictionary<char, Tile> CreateTileAssets()
        {
            Dictionary<char, Tile> tiles = new Dictionary<char, Tile>();
            tiles['G'] = CreateTile("tile_grass", "Assets/Tiles/TileGrass.asset", true);
            tiles['#'] = CreateTile("tile_dirt", "Assets/Tiles/TileDirt.asset", true);
            tiles['B'] = CreateTile("tile_stone", "Assets/Tiles/TileStone.asset", true);
            tiles['='] = CreateTile("tile_platform", "Assets/Tiles/TilePlatform.asset", true);
            tiles['^'] = CreateTile("tile_spikes", "Assets/Tiles/TileSpikes.asset", true);
            return tiles;
        }

        static Tile CreateTile(string spriteName, string assetPath, bool solid)
        {
            Sprite sprite = LoadSprite("Sprites", spriteName);
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, assetPath);
            }

            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        static void ConfigureArtImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isUi = path.Contains("/Art/UI/");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = isUi ? 100f : PixelsPerUnit;
                importer.filterMode = isUi ? FilterMode.Bilinear : FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteExtrude = 1;
                settings.spriteAlignment = isUi ? (int)SpriteAlignment.Center : (int)PivotFor(path);
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        static SpriteAlignment PivotFor(string path)
        {
            if (path.Contains("player_") || path.Contains("enemy_") || path.Contains("finish_flag"))
                return SpriteAlignment.BottomCenter;
            return SpriteAlignment.Center;
        }

        static Sprite LoadSprite(string folder, string name)
        {
            string path = "Assets/Art/" + folder + "/" + name + ".png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning("Week 3: missing sprite " + path);
            return sprite;
        }

        static AudioClip LoadClip(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning("Week 3: missing audio clip " + path);
            return clip;
        }
    }

    /// <summary>
    /// Builds the scene once when the project is first opened, so a student can add the folder
    /// to Unity Hub, open it and press Play without running a menu item first.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelBuilderAutoRun
    {
        const string SessionKey = "Week3.AutoBuild.Attempted";

        static LevelBuilderAutoRun()
        {
            EditorApplication.delayCall += Run;
        }

        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Run;
                return;
            }
            if (LevelBuilder.SceneExists()) return;
            if (SessionState.GetBool(SessionKey, false)) return;

            SessionState.SetBool(SessionKey, true);
            try
            {
                LevelBuilder.BuildScene();
            }
            catch (System.Exception error)
            {
                Debug.LogError("Week 3: the automatic level build failed. Fix the error below, then run Tools > Week 3 > Rebuild Level Scene.\n" + error);
            }
        }
    }
}
#endif
