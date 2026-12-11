#if UNITY_EDITOR
using System.IO;
using SkyStrike.AI;
using SkyStrike.Combat;
using SkyStrike.Flight;
using SkyStrike.UI;
using SkyStrike.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyStrike.EditorTools
{
    /// <summary>
    /// Automatically builds PBR Materials, 3D Prefabs, procedural Mountain/Coastal Terrain,
    /// Airbase Runway, Audio wiring, and Assets/Scenes/SkyBattle.unity on first open
    /// (or anytime via SKYSTRIKE > Build SkyBattle Scene & Assets).
    /// </summary>
    [InitializeOnLoad]
    public static class SkyStrikeProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/SkyBattle.unity";

        static SkyStrikeProjectBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    BuildAll();
                }
            };
        }

        [MenuItem("SKYSTRIKE/Build SkyBattle Scene & Assets")]
        public static void BuildAll()
        {
            EnsureFolders();
            ConfigureNormalMaps();
            AssetDatabase.Refresh();

            // 1. PBR Materials
            Material playerJetMat = CreatePbrMat("PlayerJetMat", "PlayerJet_Albedo", "PlayerJet_Normal", "PlayerJet_Emission", 0.55f, 0.65f, Color.white, Color.white);
            Material enemyJetMat = CreatePbrMat("EnemyJetMat", "EnemyJet_Albedo", "EnemyJet_Normal", "EnemyJet_Emission", 0.5f, 0.58f, Color.white, Color.white);
            Material runwayMat = CreatePbrMat("RunwayMat", "Runway_Albedo", "Runway_Normal", null, 0.05f, 0.25f, Color.white, Color.black);
            Material oceanMat = CreatePbrMat("OceanMat", "Ocean_Albedo", null, null, 0.2f, 0.85f, new Color(0.75f, 0.9f, 1f), Color.black);
            Material airbaseMat = CreatePbrMat("AirbaseMat", "Airbase_Albedo", null, null, 0.25f, 0.4f, Color.white, Color.black);
            Material cockpitMat = CreateSolidMat("CockpitMat", new Color(0.12f, 0.14f, 0.16f), Color.black, 0.3f, 0.4f);
            Material flameMat = CreateSolidMat("FlameMat", new Color(1f, 0.55f, 0.12f), new Color(1f, 0.5f, 0.1f) * 3.0f, 0f, 0.2f);
            Material tracerMat = CreateSolidMat("TracerMat", new Color(1f, 0.92f, 0.35f), new Color(1f, 0.85f, 0.2f) * 3.2f, 0f, 0.2f);
            Material missileMat = CreateSolidMat("MissileMat", new Color(0.88f, 0.90f, 0.92f), Color.black, 0.4f, 0.6f);
            Material flareMat = CreateSolidMat("FlareMat", new Color(1f, 0.8f, 0.3f), new Color(1f, 0.65f, 0.15f) * 4.0f, 0f, 0.2f);
            Material trailMat = new Material(Shader.Find("Sprites/Default") ?? FindLitShader()) { color = new Color(0.95f, 0.96f, 0.98f, 0.55f) };
            SaveOrReplaceAsset(trailMat, "Assets/Materials/TrailMat.mat");

            // 2. Combat Prefabs
            GameObject tracerPrefab = CreateTracerPrefab(tracerMat);
            GameObject missilePrefab = CreateMissilePrefab(missileMat, trailMat);
            GameObject flarePrefab = CreateFlarePrefab(flareMat, trailMat);
            GameObject enemyPrefab = CreateJetPrefab("EnemyJet", "EnemyJet", enemyJetMat, flameMat, trailMat, cockpitMat, tracerPrefab, missilePrefab, flarePrefab, false);
            GameObject playerPrefab = CreateJetPrefab("PlayerJet", "PlayerJet", playerJetMat, flameMat, trailMat, cockpitMat, tracerPrefab, missilePrefab, flarePrefab, true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 3. Build SkyBattle Scene
            BuildSkyBattleScene(playerPrefab, enemyPrefab, runwayMat, oceanMat, airbaseMat);
            Debug.Log("[SKYSTRIKE] Successfully built all 3D Prefabs, Terrain, Airbase, and Assets/Scenes/SkyBattle.unity!");
        }

        private static void EnsureFolders()
        {
            foreach (string f in new[] { "Assets/Materials", "Assets/Prefabs", "Assets/Scenes" })
            {
                if (!AssetDatabase.IsValidFolder(f))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(f).Replace("\\", "/"), Path.GetFileName(f));
                }
            }
        }

        private static void ConfigureNormalMaps()
        {
            foreach (string file in new[] { "PlayerJet_Normal.png", "EnemyJet_Normal.png", "Runway_Normal.png" })
            {
                string path = $"Assets/Textures/{file}";
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.SaveAndReimport();
                }
            }
        }

        private static Shader FindLitShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        private static void SaveOrReplaceAsset(Object asset, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        private static Material CreatePbrMat(string name, string albedoName, string normalName, string emisName, float metallic, float smooth, Color baseColor, Color emisColor)
        {
            string path = $"Assets/Materials/{name}.mat";
            Material mat = new Material(FindLitShader()) { color = baseColor };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);

            if (!string.IsNullOrEmpty(albedoName))
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{albedoName}.png");
                if (tex != null)
                {
                    mat.mainTexture = tex;
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                }
            }
            if (!string.IsNullOrEmpty(normalName))
            {
                Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{normalName}.png");
                if (nrm != null && mat.HasProperty("_BumpMap"))
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", nrm);
                }
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);

            if (!string.IsNullOrEmpty(emisName) || emisColor != Color.black)
            {
                mat.EnableKeyword("_EMISSION");
                if (!string.IsNullOrEmpty(emisName))
                {
                    Texture2D em = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{emisName}.png");
                    if (em != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", em);
                }
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emisColor);
            }

            SaveOrReplaceAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Material CreateSolidMat(string name, Color col, Color emis, float met, float sm)
        {
            return CreatePbrMat(name, null, null, null, met, sm, col, emis);
        }

        private static GameObject InstantiateModel(string objName, PrimitiveType fallback, Transform parent, Material mat)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{objName}.obj");
            GameObject inst = asset != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(asset, parent)
                : GameObject.CreatePrimitive(fallback);
            inst.transform.SetParent(parent, false);
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            return inst;
        }

        private static GameObject CreateTracerPrefab(Material tracerMat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TracerBullet";
            go.transform.localScale = new Vector3(0.22f, 0.22f, 4.2f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = tracerMat;
            go.AddComponent<TracerBullet>();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/TracerBullet.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject CreateMissilePrefab(Material missileMat, Material trailMat)
        {
            GameObject go = new GameObject("HomingMissile");
            InstantiateModel("Missile", PrimitiveType.Capsule, go.transform, missileMat);
            go.AddComponent<HomingMissile>();
            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = trailMat;
            tr.time = 1.6f;
            tr.startWidth = 0.65f;
            tr.endWidth = 0.05f;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/HomingMissile.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject CreateFlarePrefab(Material flareMat, Material trailMat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "CountermeasureFlare";
            go.transform.localScale = Vector3.one * 0.9f;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = flareMat;
            go.AddComponent<CountermeasureFlare>();
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.65f, 0.2f);
            l.range = 45f;
            l.intensity = 6f;
            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = trailMat;
            tr.time = 1.2f;
            tr.startWidth = 0.8f;
            tr.endWidth = 0.1f;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/CountermeasureFlare.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject CreateJetPrefab(
            string prefabName,
            string modelName,
            Material jetMat,
            Material flameMat,
            Material trailMat,
            Material cockpitMat,
            GameObject tracerPrefab,
            GameObject missilePrefab,
            GameObject flarePrefab,
            bool isPlayer)
        {
            GameObject root = new GameObject(prefabName);
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 1200f;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(10.5f, 2.8f, 14f);
            col.center = new Vector3(0f, 0.2f, 0f);

            InstantiateModel(modelName, PrimitiveType.Cube, root.transform, jetMat);

            // Cockpit Frame (Player only, toggled in Cockpit Cam)
            if (isPlayer)
            {
                GameObject cockpit = InstantiateModel("CockpitFrame", PrimitiveType.Cube, root.transform, cockpitMat);
                cockpit.name = "CockpitFrame";
                cockpit.transform.localPosition = new Vector3(0f, 0.9f, 2.35f);
                cockpit.SetActive(false);
            }

            // Twin Afterburner Flames
            Transform[] flames = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject f = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                f.name = $"AfterburnerFlame_{i}";
                f.transform.SetParent(root.transform, false);
                f.transform.localPosition = new Vector3(i == 0 ? -0.42f : 0.42f, 0f, -7.8f);
                f.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Object.DestroyImmediate(f.GetComponent<Collider>());
                f.GetComponent<Renderer>().sharedMaterial = flameMat;
                flames[i] = f.transform;
            }

            // Wingtip Contrails
            TrailRenderer[] contrails = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject tip = new GameObject($"WingtipContrail_{i}");
                tip.transform.SetParent(root.transform, false);
                tip.transform.localPosition = new Vector3(i == 0 ? -5.6f : 5.6f, -0.1f, -3.4f);
                TrailRenderer tr = tip.AddComponent<TrailRenderer>();
                tr.sharedMaterial = trailMat;
                tr.time = 0.85f;
                tr.startWidth = 0.28f;
                tr.endWidth = 0.02f;
                tr.emitting = false;
                contrails[i] = tr;
            }

            // Engine Audio Loop
            AudioSource engAudio = root.AddComponent<AudioSource>();
            engAudio.clip = LoadClip("jet_engine_loop");
            engAudio.loop = true;
            engAudio.playOnAwake = true;
            engAudio.spatialBlend = isPlayer ? 0f : 1f;
            engAudio.maxDistance = 600f;

            // Flight Controller
            FighterFlightController flight = root.AddComponent<FighterFlightController>();
            flight.isPlayerControlled = isPlayer;
            flight.afterburnerFlames = flames;
            flight.wingtipContrails = contrails;
            flight.engineAudio = engAudio;
            flight.stallAlarmClip = LoadClip("stall_alarm");

            // Damage Smoke Particle System
            GameObject smokeObj = new GameObject("DamageSmoke");
            smokeObj.transform.SetParent(root.transform, false);
            smokeObj.transform.localPosition = new Vector3(0f, 0.2f, -6.5f);
            ParticleSystem ps = smokeObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = 1.4f;
            main.startSpeed = 4f;
            main.startSize = 3.2f;
            main.startColor = new Color(0.16f, 0.16f, 0.18f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var psr = smokeObj.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = trailMat;

            // Health
            AircraftHealth health = root.AddComponent<AircraftHealth>();
            health.team = isPlayer ? Team.Player : Team.Enemy;
            health.displayName = isPlayer ? "VIPER-1" : "BANDIT";
            health.maxHealth = isPlayer ? 150f : 90f;
            health.explosionClip = LoadClip("explosion");
            health.hitClip = LoadClip("hit_confirm");
            health.damageSmoke = ps;

            // Weapons Hardpoints
            Transform mL = CreateChild(root.transform, "GunMuzzle_L", new Vector3(-1.3f, -0.15f, 4.8f));
            Transform mR = CreateChild(root.transform, "GunMuzzle_R", new Vector3(1.3f, -0.15f, 4.8f));
            Transform pL = CreateChild(root.transform, "MissilePylon_L", new Vector3(-3.6f, -0.4f, -1.0f));
            Transform pR = CreateChild(root.transform, "MissilePylon_R", new Vector3(3.6f, -0.4f, -1.0f));
            Transform flr = CreateChild(root.transform, "FlareDispenser", new Vector3(0f, -0.5f, -6.2f));

            FighterWeapons weapons = root.AddComponent<FighterWeapons>();
            weapons.gunMuzzles = new[] { mL, mR };
            weapons.missilePylons = new[] { pL, pR };
            weapons.flareDispenser = flr;
            weapons.tracerPrefab = tracerPrefab;
            weapons.missilePrefab = missilePrefab;
            weapons.flarePrefab = flarePrefab;
            weapons.cannonClip = LoadClip("cannon_fire");
            weapons.lockChirpClip = LoadClip("missile_lock_chirp");
            weapons.lockedToneClip = LoadClip("missile_locked_tone");
            weapons.missileLaunchClip = LoadClip("missile_launch");
            weapons.flarePopClip = LoadClip("flare_pop");
            weapons.missileWarningClip = LoadClip("missile_warning");

            if (!isPlayer)
            {
                root.AddComponent<EnemyFighterAI>();
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Prefabs/{prefabName}.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Transform CreateChild(Transform parent, string name, Vector3 localPos)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            return g.transform;
        }

        private static void BuildSkyBattleScene(
            GameObject playerPrefab,
            GameObject enemyPrefab,
            Material runwayMat,
            Material oceanMat,
            Material airbaseMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Sun Light
            GameObject sunObj = new GameObject("Sun Light");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(16f, -40f, 0f);

            // Ocean Plane
            GameObject ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ocean.name = "Ocean";
            ocean.transform.position = new Vector3(0f, 0f, 0f);
            ocean.transform.localScale = new Vector3(1200f, 1f, 1200f);
            ocean.GetComponent<Renderer>().sharedMaterial = oceanMat;

            // Procedural Coastal Mountain Terrain with flat Airbase Plateau at center
            BuildMountainTerrain();

            // Airbase Runway 09 + Tower + Hangars on plateau (y = 22m)
            GameObject airbaseRoot = new GameObject("Airbase_09");
            GameObject runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            runway.name = "Runway_09";
            runway.transform.SetParent(airbaseRoot.transform, false);
            runway.transform.position = new Vector3(0f, 21.8f, 0f);
            runway.transform.localScale = new Vector3(42f, 1.0f, 820f);
            runway.GetComponent<Renderer>().sharedMaterial = runwayMat;

            GameObject tower = InstantiateModel("ControlTower", PrimitiveType.Cube, airbaseRoot.transform, airbaseMat);
            tower.name = "ControlTower";
            tower.transform.position = new Vector3(58f, 22f, -40f);

            for (int i = 0; i < 2; i++)
            {
                GameObject hangar = InstantiateModel("Hangar", PrimitiveType.Cube, airbaseRoot.transform, airbaseMat);
                hangar.name = $"Hangar_{i + 1}";
                hangar.transform.position = new Vector3(64f, 22f, 80f + i * 52f);
                hangar.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            }

            // Spawn Points
            Transform runwaySpawn = CreateChild(airbaseRoot.transform, "RunwaySpawnPoint", new Vector3(0f, 24.0f, -340f));
            Transform airSpawn = CreateChild(airbaseRoot.transform, "AirScrambleSpawnPoint", new Vector3(0f, 520f, -500f));

            // Player Fighter Jet
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerObj.name = "Player_Viper1";
            playerObj.transform.position = airSpawn.position;

            // Main Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.farClipPlane = 12000f;
            camObj.AddComponent<AudioListener>();
            FighterCameraController camCtrl = camObj.AddComponent<FighterCameraController>();
            camCtrl.targetFlight = playerObj.GetComponent<FighterFlightController>();
            camCtrl.targetWeapons = playerObj.GetComponent<FighterWeapons>();
            Transform cf = playerObj.transform.Find("CockpitFrame");
            if (cf != null) camCtrl.cockpitFrameObject = cf.gameObject;

            // World + Clouds + Battle Manager + Fighter HUD
            GameObject sysObj = new GameObject("SkyStrike_Systems");
            SkyWorldBuilder world = sysObj.AddComponent<SkyWorldBuilder>();
            world.sunLight = sun;

            SkyBattleManager manager = sysObj.AddComponent<SkyBattleManager>();
            manager.playerFlight = playerObj.GetComponent<FighterFlightController>();
            manager.playerHealth = playerObj.GetComponent<AircraftHealth>();
            manager.playerWeapons = playerObj.GetComponent<FighterWeapons>();
            manager.enemyJetPrefab = enemyPrefab;
            manager.runwaySpawnPoint = runwaySpawn;
            manager.airScrambleSpawnPoint = airSpawn;

            FighterHUD hud = sysObj.AddComponent<FighterHUD>();
            hud.playerFlight = manager.playerFlight;
            hud.playerWeapons = manager.playerWeapons;
            hud.playerHealth = manager.playerHealth;
            hud.battleManager = manager;
            hud.cameraController = camCtrl;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void BuildMountainTerrain()
        {
            const int res = 257;
            TerrainData td = new TerrainData
            {
                heightmapResolution = res,
                size = new Vector3(4400f, 520f, 4400f)
            };

            float[,] heights = new float[res, res];
            float plateauH = 22f / 520f;

            for (int y = 0; y < res; y++)
            {
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = (x / (float)(res - 1)) * 2f - 1f;
                    float distFromCenter = Mathf.Sqrt(nx * nx + ny * ny);

                    // Coastal falloff near outer edges
                    float islandMask = Mathf.Clamp01(1.15f - distFromCenter * 1.15f);

                    float n1 = Mathf.PerlinNoise(x * 0.032f + 10f, y * 0.032f + 10f);
                    float n2 = Mathf.PerlinNoise(x * 0.085f + 40f, y * 0.085f + 40f) * 0.45f;
                    float ridge = Mathf.Pow(n1 + n2, 1.85f) * 0.55f * islandMask;

                    // Flatten central corridor for Airbase Runway 09
                    float runwayDistX = Mathf.Abs(nx) * 2200f;
                    float runwayDistZ = Mathf.Abs(ny) * 2200f;
                    float flatBlend = Mathf.Clamp01(Mathf.Max((runwayDistX - 160f) / 260f, (runwayDistZ - 520f) / 320f));

                    heights[y, x] = Mathf.Lerp(plateauH, Mathf.Max(0f, ridge), flatBlend);
                }
            }

            td.SetHeights(0, 0, heights);

            Texture2D terrainTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Terrain_Albedo.png");
            if (terrainTex != null)
            {
                TerrainLayer layer = new TerrainLayer
                {
                    diffuseTexture = terrainTex,
                    tileSize = new Vector2(80f, 80f)
                };
                SaveOrReplaceAsset(layer, "Assets/Materials/AlpineLayer.terrainlayer");
                td.terrainLayers = new[] { AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Materials/AlpineLayer.terrainlayer") };
            }

            SaveOrReplaceAsset(td, "Assets/Materials/SkyBattleTerrain.asset");
            GameObject terrainObj = Terrain.CreateTerrainGameObject(AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Materials/SkyBattleTerrain.asset"));
            terrainObj.name = "CoastalMountains_Terrain";
            terrainObj.transform.position = new Vector3(-2200f, 0f, -2200f);
        }

        private static AudioClip LoadClip(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{name}.wav");
        }
    }
}
#endif
