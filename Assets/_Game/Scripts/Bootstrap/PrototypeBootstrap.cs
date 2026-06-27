using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Data;
using Game.GameCamera;
using Game.Player;
using Game.Scoring;
using Game.Track;
using UnityEngine;

namespace Game.BootstrapProto
{
    /// <summary>
    /// ZERO-ART playable bootstrap. Put this one component on an empty GameObject in an otherwise
    /// empty scene and press Play — it builds configs, a capsule player, a procedural primitive
    /// track with cube obstacles, the chase camera, and scoring entirely in code, then auto-starts
    /// the run. This exists so the gameplay can be seen running before any meshes/prefabs/UXML are
    /// authored. Real builds use authored prefabs + the GameBootstrap composition root instead.
    ///
    /// Controls (keyboard, works in Editor + WebGL on desktop): ← → switch lane, ↑/Space jump,
    /// ↓ slide. Touch swipes work on mobile/touch screens.
    /// </summary>
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        [Header("Prototype track shape")]
        [SerializeField] private float _laneWidth = 2.5f;
        [SerializeField] private float _chunkLength = 30f;

        private PlayerConfigSO _playerCfg;
        private GameConfigSO _gameCfg;
        private PlayerController _player;

        // HUD state (drawn with IMGUI for visibility — not the real UI Toolkit HUD).
        private long _score;
        private int _coins, _distance, _hits = 3;
        private GameState _state;

        private void Awake()
        {
            BuildConfigs();
            EnsureGameManager();

            var playerGo = BuildPlayer();
            var catalog = BuildTrackAssets();
            BuildSpawner(catalog, playerGo.transform);
            BuildCamera(playerGo.transform);
            BuildScore(playerGo.transform);
            BuildLight();

            SubscribeHud();
        }

        private IEnumerator Start()
        {
            // Wait one frame so every Awake/Start (incl. GameManager.Start -> MainMenu) has run.
            yield return null;
            GameManager.Instance.BeginCountdown();   // MainMenu -> Countdown (systems reset here)
            GameManager.Instance.StartRun();         // Countdown  -> Running
        }

        // ---- Configs ---------------------------------------------------------------------------

        private void BuildConfigs()
        {
            _playerCfg = ScriptableObject.CreateInstance<PlayerConfigSO>();
            _gameCfg = ScriptableObject.CreateInstance<GameConfigSO>();
            _playerCfg.LaneWidth = _laneWidth;   // keep config + track geometry in sync
        }

        private void EnsureGameManager()
        {
            if (GameManager.Instance == null)
                new GameObject("GameManager").AddComponent<GameManager>();
        }

        // ---- Player ----------------------------------------------------------------------------

        private GameObject BuildPlayer()
        {
            var go = new GameObject("Player");
            go.SetActive(false);                 // build fully, THEN activate so Awake sees configs
            go.tag = "Player";
            go.transform.position = new Vector3(0f, 1.2f, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = _playerCfg.StandingHeight;
            cc.radius = _playerCfg.StandingRadius;
            cc.center = new Vector3(0f, _playerCfg.StandingHeight * 0.5f, 0f);

            // Kinematic Rigidbody so the near-miss trigger probe fires OnTriggerEnter/Exit.
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;

            var input = go.AddComponent<SwipeInputSource>();
            var pc = go.AddComponent<PlayerController>();
            var collision = go.AddComponent<CollisionHandler>();
            var magnet = go.AddComponent<Game.Powerups.CoinMagnet>();

            // Visual capsule (strip its collider — the CharacterController is the real one).
            var vis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false);
            vis.transform.localPosition = new Vector3(0f, _playerCfg.StandingHeight * 0.5f, 0f);
            vis.GetComponent<Renderer>().material.color = new Color(0.2f, 0.6f, 1f);

            // Near-miss probe (wide trigger).
            var probe = new GameObject("NearMissProbe");
            probe.transform.SetParent(go.transform, false);
            probe.transform.localPosition = new Vector3(0f, _playerCfg.StandingHeight * 0.5f, 0f);
            var ps = probe.AddComponent<SphereCollider>();
            ps.isTrigger = true;
            ps.radius = _playerCfg.StandingRadius + _gameCfg.NearMissDistance;
            probe.AddComponent<NearMissProbe>();

            // Inject configs/deps, then activate.
            pc.Initialize(new UnityClock(), input, NullAnimationDriver.Instance, _playerCfg, _gameCfg);
            collision.Bind(_playerCfg, _gameCfg, ~0);     // ~0 = collide with everything; filtered by IObstacle
            magnet.Bind(_gameCfg, pc, ~0);

            go.SetActive(true);
            _player = pc;
            return go;
        }

        // ---- Track assets (built in memory, no prefab files) -----------------------------------

        private TrackCatalogSO BuildTrackAssets()
        {
            var chunkTemplate = BuildChunkTemplate();
            var obstacleTemplate = BuildObstacleTemplate();

            var biome = ScriptableObject.CreateInstance<BiomeSO>();
            biome.DisplayName = "Prototype";
            biome.Chunks = new List<BiomeSO.WeightedChunk> { new() { Prefab = chunkTemplate, Weight = 1f } };
            biome.Obstacles = new List<Obstacle> { obstacleTemplate };

            var catalog = ScriptableObject.CreateInstance<TrackCatalogSO>();
            catalog.Biomes = new List<BiomeSO> { biome };
            catalog.ChunksAhead = 6;
            catalog.DespawnBehind = 40f;
            return catalog;
        }

        private TrackChunk BuildChunkTemplate()
        {
            var go = new GameObject("ChunkTemplate");
            go.SetActive(false);

            // Ground slab: top surface sits at y = 0.
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(go.transform, false);
            ground.transform.localScale = new Vector3(_laneWidth * 3f + 1f, 1f, _chunkLength);
            ground.transform.localPosition = new Vector3(0f, -0.5f, _chunkLength * 0.5f);
            ground.GetComponent<Renderer>().material.color = new Color(0.3f, 0.32f, 0.36f);

            var chunk = go.AddComponent<TrackChunk>();
            chunk.Length = _chunkLength;
            chunk.Biome = "Prototype";

            var exit = new GameObject("Exit").transform;
            exit.SetParent(go.transform, false);
            exit.localPosition = new Vector3(0f, 0f, _chunkLength);
            chunk.ExitAnchor = exit;

            // Obstacle slots: two rows, three lanes each (spawner keeps ≥1 lane open per row).
            chunk.ObstacleSlots = new List<ObstacleSlot>();
            foreach (float z in new[] { _chunkLength * 0.45f, _chunkLength * 0.8f })
            {
                for (int lane = 0; lane < 3; lane++)
                {
                    var anchor = new GameObject($"Slot_{lane}_{(int)z}").transform;
                    anchor.SetParent(go.transform, false);
                    anchor.localPosition = new Vector3((lane - 1) * _laneWidth, 0.6f, z);
                    chunk.ObstacleSlots.Add(new ObstacleSlot { Anchor = anchor, Lane = lane, Allowed = AvoidBy.Jump });
                }
            }
            return chunk;
        }

        private Obstacle BuildObstacleTemplate()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ObstacleTemplate";
            go.SetActive(false);
            go.transform.localScale = new Vector3(1.4f, 1.2f, 1.4f);
            go.GetComponent<Renderer>().material.color = new Color(0.85f, 0.3f, 0.25f);
            return go.AddComponent<Obstacle>();   // defaults: Barrier / AvoidBy.Jump
        }

        // ---- Spawner / camera / score ----------------------------------------------------------

        private void BuildSpawner(TrackCatalogSO catalog, Transform player)
        {
            var go = new GameObject("ChunkSpawner");
            go.SetActive(false);
            var cs = go.AddComponent<ChunkSpawner>();
            cs.Bind(catalog, _gameCfg, player);
            go.SetActive(true);
        }

        private void BuildCamera(Transform player)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 4f, -7f);
            var rc = go.AddComponent<RunnerCamera>();
            rc.Bind(player, _gameCfg, 0);   // mask 0 = no clip-pull (clean for the primitive scene)
        }

        private void BuildScore(Transform player)
        {
            var go = new GameObject("ScoreService");
            var ss = go.AddComponent<ScoreService>();
            ss.Bind(_gameCfg, player);
        }

        private void BuildLight()
        {
            var go = new GameObject("Sun");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        // ---- IMGUI HUD (debug visibility only) -------------------------------------------------

        private void SubscribeHud()
        {
            EventBus.Subscribe<ScoreChanged>(e => _score = e.Score);
            EventBus.Subscribe<DistanceChanged>(e => _distance = e.Meters);
            EventBus.Subscribe<CoinCollected>(e => _coins += e.Amount);
            EventBus.Subscribe<PlayerHit>(e => _hits = e.HitsRemaining);
            EventBus.Subscribe<GameStateChanged>(e => _state = e.Current);
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            GUI.color = Color.white;
            GUI.Label(new Rect(20, 16, 600, 30), $"SCORE {_score:N0}", style);
            GUI.Label(new Rect(20, 50, 600, 30), $"{_distance} m", style);
            GUI.Label(new Rect(20, 84, 600, 30), $"COINS {_coins}", style);
            GUI.Label(new Rect(20, 118, 600, 30), $"HITS LEFT {_hits}", style);
            if (_state == GameState.GameOver)
                GUI.Label(new Rect(Screen.width / 2 - 120, Screen.height / 2 - 20, 400, 40),
                          "GAME OVER", new GUIStyle(style) { fontSize = 40 });
        }
    }
}
