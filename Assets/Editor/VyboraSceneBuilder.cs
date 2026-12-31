#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vybora.Character;
using Vybora.Core;
using Vybora.Environment;
using Vybora.Fuel;
using Vybora.Player;
using Vybora.UI;
using Vybora.Vehicle;

namespace Vybora.Editor
{
    /// <summary>
    /// Programmatically constructs all five required VYBORA scenes (Boot, MainMenu,
    /// CharacterCreator, GameWorld, TestEnvironment), materials, lighting, city geometry,
    /// interactive petrol station, vehicle physics rig, player rig, and Android UI.
    /// </summary>
    public static class VyboraSceneBuilder
    {
        private const string ScenesDir = "Assets/Scenes";

        [MenuItem("VYBORA/Generate All Scenes")]
        public static void GenerateAllScenes()
        {
            Directory.CreateDirectory(ScenesDir);
            BuildBootScene();
            BuildMainMenuScene();
            BuildCharacterCreatorScene();
            BuildGameWorldScene();
            BuildTestEnvironmentScene();
            RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VyboraSceneBuilder] Successfully generated all 5 VYBORA scenes.");
        }

        private static void RegisterBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesDir}/Boot.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/CharacterCreator.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/GameWorld.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/TestEnvironment.unity", true)
            };
        }

        private static Scene NewEmptyScene()
        {
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void BuildBootScene()
        {
            Scene scene = NewEmptyScene();
            var camObj = new GameObject("Main Camera");
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.14f);
            camObj.tag = "MainCamera";
            camObj.AddComponent<AudioListener>();

            var core = new GameObject("VyboraCore");
            core.AddComponent<SaveManager>();
            core.AddComponent<AudioManager>();
            core.AddComponent<SceneLoader>();
            core.AddComponent<GameManager>();

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Boot.unity");
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = NewEmptyScene();
            EnsureCoreManagers();
            EnsureEventSystem();

            var camObj = new GameObject("Main Camera");
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.10f, 0.18f);
            camObj.tag = "MainCamera";
            camObj.AddComponent<AudioListener>();

            Canvas canvas = CreateCanvas("MenuCanvas");
            RectTransform safe = CreateSafePanel(canvas.transform);

            CreatePanel(safe, "Backdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.09f, 0.16f, 0.96f));
            CreateText(safe, "Title", "VYBORA", 84, FontStyle.Bold, new Color(0.95f, 0.97f, 1f),
                new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.88f), TextAnchor.MiddleLeft);
            CreateText(safe, "Tagline", "YOUR FACE.  YOUR WORLD.  YOUR JOURNEY.", 28, FontStyle.Normal, new Color(0.32f, 0.82f, 0.96f),
                new Vector2(0.08f, 0.65f), new Vector2(0.92f, 0.73f), TextAnchor.MiddleLeft);
            Text status = CreateText(safe, "StatusText", "Offline Ready  |  Default Avatar", 22, FontStyle.Normal, new Color(0.75f, 0.82f, 0.90f),
                new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.63f), TextAnchor.MiddleLeft);

            Button playBtn = CreateButton(safe, "PlayButton", "ENTER CITY", new Color(0.14f, 0.62f, 0.94f),
                new Vector2(0.08f, 0.42f), new Vector2(0.40f, 0.52f), 28);
            Button charBtn = CreateButton(safe, "CharacterButton", "CREATE PERSONAL AVATAR", new Color(0.16f, 0.24f, 0.36f),
                new Vector2(0.08f, 0.30f), new Vector2(0.40f, 0.39f), 24);
            Button testBtn = CreateButton(safe, "TestEnvButton", "TEST ENVIRONMENT", new Color(0.16f, 0.24f, 0.36f),
                new Vector2(0.08f, 0.19f), new Vector2(0.40f, 0.27f), 22);
            Button setBtn = CreateButton(safe, "SettingsButton", "SETTINGS", new Color(0.20f, 0.26f, 0.34f),
                new Vector2(0.08f, 0.08f), new Vector2(0.23f, 0.16f), 22);
            Button quitBtn = CreateButton(safe, "QuitButton", "QUIT", new Color(0.55f, 0.18f, 0.18f),
                new Vector2(0.25f, 0.08f), new Vector2(0.40f, 0.16f), 22);

            GameObject settingsPanel = BuildSettingsPanel(safe);
            var menuUi = canvas.gameObject.AddComponent<MainMenuUI>();
            menuUi.WireReferences(playBtn, charBtn, testBtn, setBtn, quitBtn, settingsPanel, status);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/MainMenu.unity");
        }

        private static void BuildCharacterCreatorScene()
        {
            Scene scene = NewEmptyScene();
            EnsureCoreManagers();
            EnsureEventSystem();

            var camObj = new GameObject("Main Camera");
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.09f, 0.15f);
            camObj.tag = "MainCamera";
            camObj.AddComponent<AudioListener>();

            Canvas canvas = CreateCanvas("CreatorCanvas");
            RectTransform safe = CreateSafePanel(canvas.transform);
            CreatePanel(safe, "BG", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 1f));

            CreateText(safe, "Header", "PERSONAL 3D AVATAR STUDIO", 44, FontStyle.Bold, Color.white,
                new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.94f), TextAnchor.MiddleLeft);
            CreateText(safe, "Sub", "Upload a clear front-facing JPG/PNG photo (Neural4D OpenAPI v1 via secure backend).", 20,
                FontStyle.Normal, new Color(0.72f, 0.82f, 0.92f),
                new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.84f), TextAnchor.MiddleLeft);

            // Preview frame
            var previewObj = new GameObject("PhotoPreview", typeof(RectTransform), typeof(RawImage));
            previewObj.transform.SetParent(safe, false);
            var pRt = previewObj.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.06f, 0.24f);
            pRt.anchorMax = new Vector2(0.42f, 0.74f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            var rawImg = previewObj.GetComponent<RawImage>();
            rawImg.color = new Color(0.14f, 0.20f, 0.30f, 1f);

            Text status = CreateText(safe, "StatusText", "Select a JPG or PNG photo to begin, or use the offline default avatar.", 22,
                FontStyle.Normal, new Color(0.85f, 0.90f, 0.96f),
                new Vector2(0.48f, 0.62f), new Vector2(0.94f, 0.74f), TextAnchor.MiddleLeft);

            Slider progress = CreateSlider(safe, "ProgressBar", new Vector2(0.48f, 0.54f), new Vector2(0.94f, 0.59f),
                new Color(0.16f, 0.76f, 0.95f));
            progress.interactable = false;

            Button pickBtn = CreateButton(safe, "PickPhotoBtn", "SELECT PHOTO (JPG / PNG)", new Color(0.18f, 0.36f, 0.58f),
                new Vector2(0.48f, 0.42f), new Vector2(0.94f, 0.50f), 22);
            Button genBtn = CreateButton(safe, "GenerateBtn", "GENERATE 3D CHARACTER", new Color(0.14f, 0.64f, 0.94f),
                new Vector2(0.48f, 0.32f), new Vector2(0.94f, 0.40f), 22);
            Button retryBtn = CreateButton(safe, "RetryBtn", "RETRY GENERATION", new Color(0.82f, 0.48f, 0.14f),
                new Vector2(0.48f, 0.22f), new Vector2(0.70f, 0.29f), 20);
            retryBtn.gameObject.SetActive(false);
            Button fallbackBtn = CreateButton(safe, "FallbackBtn", "USE DEFAULT AVATAR", new Color(0.18f, 0.52f, 0.36f),
                new Vector2(0.72f, 0.22f), new Vector2(0.94f, 0.29f), 19);

            Button backBtn = CreateButton(safe, "BackBtn", "BACK TO MENU", new Color(0.22f, 0.26f, 0.34f),
                new Vector2(0.06f, 0.08f), new Vector2(0.32f, 0.16f), 22);
            Button enterBtn = CreateButton(safe, "EnterCityBtn", "ENTER VYBORA CITY", new Color(0.14f, 0.70f, 0.48f),
                new Vector2(0.62f, 0.08f), new Vector2(0.94f, 0.16f), 24);

            var gen = canvas.gameObject.AddComponent<CharacterGenerator>();
            var ui = canvas.gameObject.AddComponent<CharacterCreatorUI>();
            ui.WireReferences(gen, rawImg, progress, status, pickBtn, genBtn, retryBtn, fallbackBtn, enterBtn, backBtn);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/CharacterCreator.unity");
        }

        private static void BuildGameWorldScene()
        {
            Scene scene = NewEmptyScene();
            EnsureCoreManagers();
            EnsureEventSystem();

            var interactionMgr = new GameObject("InteractionManager");
            interactionMgr.AddComponent<InteractionManager>();

            var lighting = BuildLighting();
            BuildCityEnvironment();
            var station = BuildPetrolStation(new Vector3(24f, 0f, -24f));

            GameObject player = BuildPlayerRig(new Vector3(0f, 0.1f, -12f));
            GameObject car = BuildPlayableVehicle(new Vector3(5.2f, 0.75f, -10f));
            VehicleController vc = car.GetComponent<VehicleController>();

            var cam = BuildMainCamera(player.transform, car.transform, vc);
            player.GetComponent<PlayerController>().SetCameraTransform(cam.transform);

            var trafficObj = new GameObject("TrafficManager");
            var tm = trafficObj.AddComponent<TrafficManager>();
            tm.ConfigureLoop(new[]
            {
                new Vector3(-70f, 0.55f, -70f),
                new Vector3(70f, 0.55f, -70f),
                new Vector3(70f, 0.55f, 70f),
                new Vector3(-70f, 0.55f, 70f)
            }, 5);

            var envObj = new GameObject("EnvironmentManager");
            var env = envObj.AddComponent<EnvironmentManager>();
            env.SetLightingRefs(lighting.sun, lighting.streetLights, lighting.probe);

            BuildGameplayUI(cam);
            _ = station;

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/GameWorld.unity");
        }

        private static void BuildTestEnvironmentScene()
        {
            Scene scene = NewEmptyScene();
            EnsureCoreManagers();
            EnsureEventSystem();

            new GameObject("InteractionManager").AddComponent<InteractionManager>();
            var lighting = BuildLighting();

            // Flat asphalt test pad with walls, ramp, cones, vehicle, and petrol station right beside spawn
            Material asphaltMat = CreateMaterial("TestAsphalt", new Color(0.18f, 0.19f, 0.21f), 0.15f, "Textures/asphalt_albedo");
            CreateBox("TestGround", new Vector3(0f, -0.5f, 0f), new Vector3(180f, 1f, 180f), asphaltMat, "Ground");

            Material wallMat = CreateMaterial("TestWall", new Color(0.72f, 0.74f, 0.78f), 0.2f);
            CreateBox("NorthWall", new Vector3(0f, 2f, 65f), new Vector3(130f, 4f, 2f), wallMat, "Building");
            CreateBox("SouthWall", new Vector3(0f, 2f, -65f), new Vector3(130f, 4f, 2f), wallMat, "Building");

            // Driving ramp test
            GameObject ramp = CreateBox("TestRamp", new Vector3(-16f, 0.6f, 18f), new Vector3(6f, 0.5f, 12f), wallMat, "Ground");
            ramp.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);

            BuildPetrolStation(new Vector3(18f, 0f, 12f));
            GameObject player = BuildPlayerRig(new Vector3(0f, 0.1f, -6f));
            GameObject car = BuildPlayableVehicle(new Vector3(4.2f, 0.75f, -4f));
            VehicleCamera cam = BuildMainCamera(player.transform, car.transform, car.GetComponent<VehicleController>());
            player.GetComponent<PlayerController>().SetCameraTransform(cam.transform);

            var env = new GameObject("EnvironmentManager").AddComponent<EnvironmentManager>();
            env.SetLightingRefs(lighting.sun, lighting.streetLights, lighting.probe);

            BuildGameplayUI(cam);
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/TestEnvironment.unity");
        }

        private static void EnsureCoreManagers()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            var core = new GameObject("VyboraCore");
            core.AddComponent<SaveManager>();
            core.AddComponent<AudioManager>();
            core.AddComponent<SceneLoader>();
            core.AddComponent<GameManager>();
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private struct LightingBundle
        {
            public Light sun;
            public Light[] streetLights;
            public ReflectionProbe probe;
        }

        private static LightingBundle BuildLighting()
        {
            var sunObj = new GameObject("SunLight");
            var sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.97f, 0.92f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            var probeObj = new GameObject("CityReflectionProbe");
            probeObj.transform.position = new Vector3(0f, 8f, 0f);
            var probe = probeObj.AddComponent<ReflectionProbe>();
            probe.size = new Vector3(220f, 60f, 220f);
            probe.resolution = 128;

            var lamps = new List<Light>();
            float[] lampCoords = { -45f, -15f, 15f, 45f };
            Material poleMat = CreateMaterial("LampPole", new Color(0.22f, 0.24f, 0.28f), 0.6f, null, 0.8f);
            Material bulbMat = CreateMaterial("LampBulb", new Color(1f, 0.94f, 0.78f), 0.8f);
            bulbMat.EnableKeyword("_EMISSION");
            bulbMat.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.65f) * 2.2f);

            var lampsParent = new GameObject("StreetLights").transform;
            foreach (float z in lampCoords)
            {
                foreach (float xSide in new[] { -9.5f, 9.5f })
                {
                    var pole = CreateBox($"StreetLamp_{xSide}_{z}", new Vector3(xSide, 3.5f, z), new Vector3(0.22f, 7f, 0.22f), poleMat, "Building");
                    pole.transform.SetParent(lampsParent, true);
                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bulb.transform.SetParent(pole.transform, false);
                    bulb.transform.localPosition = new Vector3(xSide < 0 ? 1.8f : -1.8f, 0.48f, 0f);
                    bulb.transform.localScale = new Vector3(3.6f, 0.06f, 1.4f);
                    bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;
                    Object.DestroyImmediate(bulb.GetComponent<Collider>());

                    var lObj = new GameObject("LampLight");
                    lObj.transform.SetParent(bulb.transform, false);
                    lObj.transform.localPosition = new Vector3(0f, -0.8f, 0f);
                    var pt = lObj.AddComponent<Light>();
                    pt.type = LightType.Point;
                    pt.color = new Color(1f, 0.88f, 0.64f);
                    pt.range = 18f;
                    pt.intensity = 2.4f;
                    pt.enabled = false;
                    lamps.Add(pt);
                }
            }

            return new LightingBundle { sun = sun, streetLights = lamps.ToArray(), probe = probe };
        }

        private static void BuildCityEnvironment()
        {
            var city = new GameObject("VyboraCity").transform;

            Material grassMat = CreateMaterial("Grass", new Color(0.21f, 0.38f, 0.19f), 0.1f, "Textures/grass_albedo");
            Material asphaltMat = CreateMaterial("AsphaltRoad", new Color(0.16f, 0.17f, 0.19f), 0.18f, "Textures/road_albedo");
            Material sidewalkMat = CreateMaterial("Sidewalk", new Color(0.62f, 0.63f, 0.64f), 0.15f, "Textures/sidewalk_albedo");
            Material stripeMat = CreateMaterial("RoadStripe", new Color(0.95f, 0.92f, 0.78f), 0.25f);
            Material glassTowerMat = CreateMaterial("GlassBuilding", new Color(0.22f, 0.36f, 0.48f), 0.86f, "Textures/building_glass", 0.55f);
            Material concreteMat = CreateMaterial("ConcreteBuilding", new Color(0.76f, 0.74f, 0.70f), 0.2f, "Textures/building_residential");
            Material commMat = CreateMaterial("CommercialBuilding", new Color(0.45f, 0.38f, 0.34f), 0.28f, "Textures/building_commercial");
            Material trunkMat = CreateMaterial("TreeTrunk", new Color(0.32f, 0.22f, 0.14f), 0.1f);
            Material leafMat = CreateMaterial("TreeLeaves", new Color(0.18f, 0.44f, 0.18f), 0.15f);

            // Base terrain plane (solid Ground collider)
            CreateBox("GroundTerrain", new Vector3(0f, -0.5f, 0f), new Vector3(280f, 1f, 280f), grassMat, "Ground").transform.SetParent(city);

            // Main N-S Boulevard & E-W Avenue + Outer Ring Highway
            BuildRoadSegment(city, "MainBoulevard_NS", new Vector3(0f, 0.02f, 0f), new Vector3(14f, 0.04f, 170f), asphaltMat, stripeMat, true);
            BuildRoadSegment(city, "CentralAvenue_EW", new Vector3(0f, 0.025f, 0f), new Vector3(170f, 0.04f, 14f), asphaltMat, stripeMat, false);

            // Outer ring highway
            BuildRoadSegment(city, "Highway_South", new Vector3(0f, 0.02f, -70f), new Vector3(156f, 0.04f, 14f), asphaltMat, stripeMat, false);
            BuildRoadSegment(city, "Highway_North", new Vector3(0f, 0.02f, 70f), new Vector3(156f, 0.04f, 14f), asphaltMat, stripeMat, false);
            BuildRoadSegment(city, "Highway_West", new Vector3(-70f, 0.02f, 0f), new Vector3(14f, 0.04f, 156f), asphaltMat, stripeMat, true);
            BuildRoadSegment(city, "Highway_East", new Vector3(70f, 0.02f, 0f), new Vector3(14f, 0.04f, 156f), asphaltMat, stripeMat, true);

            // Sidewalks along main boulevard
            CreateBox("Sidewalk_W", new Vector3(-9.5f, 0.09f, 0f), new Vector3(5f, 0.18f, 156f), sidewalkMat, "Ground").transform.SetParent(city);
            CreateBox("Sidewalk_E", new Vector3(9.5f, 0.09f, 0f), new Vector3(5f, 0.18f, 156f), sidewalkMat, "Ground").transform.SetParent(city);

            // Parking bay beside start area
            CreateBox("StartParkingPad", new Vector3(5.5f, 0.03f, -10f), new Vector3(10f, 0.04f, 12f), asphaltMat, "Ground").transform.SetParent(city);

            // Varied city districts (commercial glass towers, residential blocks, park)
            var bldgSpecs = new (Vector3 pos, Vector3 size, Material mat, string name)[]
            {
                (new Vector3(-34f, 14f, 34f), new Vector3(20f, 28f, 18f), glassTowerMat, "VyboraTower_NW"),
                (new Vector3(-52f, 10f, 28f), new Vector3(12f, 20f, 16f), concreteMat, "ResBlock_NW1"),
                (new Vector3(-28f, 8f, 52f), new Vector3(18f, 16f, 10f), commMat, "PlazaShop_NW"),
                (new Vector3(36f, 18f, 36f), new Vector3(22f, 36f, 22f), glassTowerMat, "HorizonCorp_NE"),
                (new Vector3(54f, 9f, 22f), new Vector3(12f, 18f, 14f), concreteMat, "Apartments_NE"),
                (new Vector3(28f, 7f, 54f), new Vector3(16f, 14f, 10f), commMat, "CafeRow_NE"),
                (new Vector3(-36f, 9f, -34f), new Vector3(18f, 18f, 16f), concreteMat, "ResComplex_SW"),
                (new Vector3(-24f, 6f, -52f), new Vector3(14f, 12f, 12f), commMat, "Market_SW"),
                (new Vector3(48f, 11f, -44f), new Vector3(18f, 22f, 14f), concreteMat, "StationHotel_SE"),
                (new Vector3(-54f, 6.5f, -48f), new Vector3(12f, 13f, 14f), glassTowerMat, "StudioLoft_SW")
            };

            foreach (var b in bldgSpecs)
            {
                CreateBox(b.name, b.pos, b.size, b.mat, "Building").transform.SetParent(city);
            }

            // Road signs & central park trees
            Vector3[] treePositions =
            {
                new Vector3(-16f, 0f, -14f), new Vector3(-20f, 0f, -20f), new Vector3(-16f, 0f, 18f),
                new Vector3(-22f, 0f, 26f), new Vector3(16f, 0f, 18f), new Vector3(20f, 0f, 26f),
                new Vector3(-15f, 0f, 44f), new Vector3(15f, 0f, 44f), new Vector3(-44f, 0f, -16f),
                new Vector3(44f, 0f, -14f), new Vector3(-86f, 0f, -40f), new Vector3(86f, 0f, 40f)
            };
            var treesParent = new GameObject("CityTrees").transform;
            treesParent.SetParent(city);
            for (int i = 0; i < treePositions.Length; i++)
            {
                BuildTree($"Tree_{i + 1}", treePositions[i], trunkMat, leafMat).SetParent(treesParent, true);
            }

            // City perimeter safety walls so players/vehicles never drive off the world
            Material fenceMat = CreateMaterial("BoundaryWall", new Color(0.45f, 0.47f, 0.50f), 0.1f);
            CreateBox("Bound_N", new Vector3(0f, 1.5f, 96f), new Vector3(194f, 3f, 2f), fenceMat, "Building").transform.SetParent(city);
            CreateBox("Bound_S", new Vector3(0f, 1.5f, -96f), new Vector3(194f, 3f, 2f), fenceMat, "Building").transform.SetParent(city);
            CreateBox("Bound_E", new Vector3(96f, 1.5f, 0f), new Vector3(2f, 3f, 194f), fenceMat, "Building").transform.SetParent(city);
            CreateBox("Bound_W", new Vector3(-96f, 1.5f, 0f), new Vector3(2f, 3f, 194f), fenceMat, "Building").transform.SetParent(city);
        }

        private static void BuildRoadSegment(Transform parent, string name, Vector3 pos, Vector3 size, Material asphalt, Material stripe, bool alongZ)
        {
            GameObject road = CreateBox(name, pos, size, asphalt, "Ground");
            road.transform.SetParent(parent, true);
            int dashCount = alongZ ? Mathf.FloorToInt(size.z / 8f) : Mathf.FloorToInt(size.x / 8f);
            for (int i = -dashCount / 2; i <= dashCount / 2; i++)
            {
                Vector3 dPos = alongZ
                    ? new Vector3(pos.x, pos.y + 0.03f, pos.z + i * 7.5f)
                    : new Vector3(pos.x + i * 7.5f, pos.y + 0.03f, pos.z);
                Vector3 dSize = alongZ ? new Vector3(0.28f, 0.01f, 3.6f) : new Vector3(3.6f, 0.01f, 0.28f);
                var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dash.name = $"{name}_Dash_{i}";
                dash.transform.SetParent(parent, true);
                dash.transform.position = dPos;
                dash.transform.localScale = dSize;
                dash.GetComponent<Renderer>().sharedMaterial = stripe;
                Object.DestroyImmediate(dash.GetComponent<Collider>());
            }
        }

        private static RefuelingManager BuildPetrolStation(Vector3 origin)
        {
            var st = new GameObject("VyboraPetrolStation");
            st.transform.position = origin;

            Material padMat = CreateMaterial("StationPad", new Color(0.28f, 0.29f, 0.31f), 0.22f);
            Material canopyMat = CreateMaterial("StationCanopy", new Color(0.95f, 0.96f, 0.98f), 0.4f);
            Material accentMat = CreateMaterial("StationAccent", new Color(0.08f, 0.62f, 0.88f), 0.6f);
            Material pumpMat = CreateMaterial("FuelPump", new Color(0.90f, 0.26f, 0.16f), 0.5f);
            Material screenMat = CreateMaterial("PumpScreen", new Color(0.10f, 0.85f, 0.62f), 0.8f);
            screenMat.EnableKeyword("_EMISSION");
            screenMat.SetColor("_EmissionColor", new Color(0.08f, 0.72f, 0.52f) * 1.6f);

            // Concrete apron & canopy
            CreateBox("StationApron", origin + new Vector3(0f, 0.03f, 0f), new Vector3(18f, 0.06f, 14f), padMat, "Ground").transform.SetParent(st.transform, true);
            CreateBox("CanopyRoof", origin + new Vector3(0f, 4.8f, 0f), new Vector3(14f, 0.55f, 9f), canopyMat, "Building").transform.SetParent(st.transform, true);
            CreateBox("CanopyFascia", origin + new Vector3(0f, 4.82f, 0f), new Vector3(14.2f, 0.28f, 9.2f), accentMat, "Building").transform.SetParent(st.transform, true);

            // Support pillars
            foreach (float px in new[] { -5.2f, 5.2f })
            {
                foreach (float pz in new[] { -2.8f, 2.8f })
                {
                    CreateBox($"Pillar_{px}_{pz}", origin + new Vector3(px, 2.4f, pz), new Vector3(0.45f, 4.8f, 0.45f), canopyMat, "Building").transform.SetParent(st.transform, true);
                }
            }

            // Fuel pump islands
            foreach (float px in new[] { -2.2f, 2.2f })
            {
                var island = CreateBox($"PumpIsland_{px}", origin + new Vector3(px, 0.14f, 0f), new Vector3(1.5f, 0.22f, 2.8f), padMat, "Building");
                island.transform.SetParent(st.transform, true);
                var pump = CreateBox($"FuelPump_{px}", origin + new Vector3(px, 1.05f, 0f), new Vector3(0.75f, 1.65f, 0.55f), pumpMat, "FuelPump");
                pump.transform.SetParent(st.transform, true);
                var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
                screen.name = "PumpDisplay";
                screen.transform.SetParent(pump.transform, false);
                screen.transform.localPosition = new Vector3(0f, 0.22f, 0.52f);
                screen.transform.localScale = new Vector3(0.72f, 0.26f, 0.08f);
                screen.GetComponent<Renderer>().sharedMaterial = screenMat;
                Object.DestroyImmediate(screen.GetComponent<Collider>());
            }

            // Station convenience store & glowing sign pylon
            CreateBox("StationShop", origin + new Vector3(0f, 2.1f, -8.5f), new Vector3(12f, 4.2f, 5f), canopyMat, "Building").transform.SetParent(st.transform, true);
            CreateBox("PricePylon", origin + new Vector3(-7.8f, 3.0f, 5.2f), new Vector3(1.4f, 6f, 0.45f), accentMat, "Building").transform.SetParent(st.transform, true);

            // Canopy overhead light
            var cl = new GameObject("CanopyLight");
            cl.transform.SetParent(st.transform, false);
            cl.transform.localPosition = new Vector3(0f, 4.3f, 0f);
            var light = cl.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.95f, 0.98f, 1f);
            light.range = 20f;
            light.intensity = 2.6f;

            // Refueling trigger zone
            var refuel = st.AddComponent<RefuelingManager>();
            return refuel;
        }

        private static Transform BuildTree(string name, Vector3 pos, Material trunkMat, Material leafMat)
        {
            var tree = new GameObject(name).transform;
            tree.position = pos;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree, false);
            trunk.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 1.5f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Canopy";
            crown.transform.SetParent(tree, false);
            crown.transform.localPosition = new Vector3(0f, 3.8f, 0f);
            crown.transform.localScale = new Vector3(3.2f, 2.8f, 3.2f);
            crown.GetComponent<Renderer>().sharedMaterial = leafMat;
            Object.DestroyImmediate(crown.GetComponent<Collider>());
            return tree;
        }

        private static GameObject BuildPlayerRig(Vector3 spawnPos)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) player.layer = pLayer;
            player.transform.position = spawnPos;

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.78f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.89f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.35f;

            var visual = new GameObject("AvatarVisual");
            visual.transform.SetParent(player.transform, false);
            CharacterLoader.BuildArticulatedFallbackAvatar(visual.transform);

            player.AddComponent<PlayerAnimation>();
            player.AddComponent<PlayerController>();
            player.AddComponent<PlayerInteraction>();
            player.AddComponent<CharacterLoader>();
            return player;
        }

        private static GameObject BuildPlayableVehicle(Vector3 spawnPos)
        {
            var car = new GameObject("VyboraSedan");
            car.tag = "Vehicle";
            int vLayer = LayerMask.NameToLayer("Vehicle");
            if (vLayer >= 0) car.layer = vLayer;
            car.transform.position = spawnPos;

            var rb = car.AddComponent<Rigidbody>();
            rb.mass = 1380f;

            var bodyCol = car.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, 0.45f, 0f);
            bodyCol.size = new Vector3(1.88f, 1.15f, 4.45f);

            Material paintMat = CreateMaterial("SedanPaint", new Color(0.10f, 0.42f, 0.78f), 0.86f, null, 0.75f);
            Material glassMat = CreateMaterial("SedanGlass", new Color(0.08f, 0.13f, 0.20f), 0.94f, null, 0.25f);
            Material trimMat = CreateMaterial("SedanTrim", new Color(0.12f, 0.12f, 0.14f), 0.45f);
            Material rimMat = CreateMaterial("SedanRim", new Color(0.78f, 0.80f, 0.84f), 0.85f, null, 0.85f);
            Material headMat = CreateMaterial("HeadlightMat", Color.white, 0.9f);
            headMat.EnableKeyword("_EMISSION");
            Material brakeMat = CreateMaterial("BrakelightMat", new Color(0.55f, 0.05f, 0.05f), 0.8f);
            brakeMat.EnableKeyword("_EMISSION");

            AddCarMesh(PrimitiveType.Cube, "Chassis", car.transform, new Vector3(0f, 0.25f, 0f), new Vector3(1.88f, 0.60f, 4.40f), paintMat);
            AddCarMesh(PrimitiveType.Cube, "HoodSlope", car.transform, new Vector3(0f, 0.56f, 1.25f), new Vector3(1.76f, 0.18f, 1.55f), paintMat);
            AddCarMesh(PrimitiveType.Cube, "Cabin", car.transform, new Vector3(0f, 0.84f, -0.25f), new Vector3(1.58f, 0.58f, 2.25f), glassMat);
            AddCarMesh(PrimitiveType.Cube, "Roof", car.transform, new Vector3(0f, 1.15f, -0.30f), new Vector3(1.52f, 0.08f, 1.78f), paintMat);
            AddCarMesh(PrimitiveType.Cube, "BumperFront", car.transform, new Vector3(0f, 0.06f, 2.18f), new Vector3(1.90f, 0.24f, 0.18f), trimMat);
            AddCarMesh(PrimitiveType.Cube, "BumperRear", car.transform, new Vector3(0f, 0.06f, -2.18f), new Vector3(1.90f, 0.24f, 0.18f), trimMat);

            var hlL = AddCarMesh(PrimitiveType.Cube, "HeadlightL", car.transform, new Vector3(-0.62f, 0.34f, 2.21f), new Vector3(0.42f, 0.16f, 0.06f), headMat).GetComponent<Renderer>();
            var hlR = AddCarMesh(PrimitiveType.Cube, "HeadlightR", car.transform, new Vector3(0.62f, 0.34f, 2.21f), new Vector3(0.42f, 0.16f, 0.06f), headMat).GetComponent<Renderer>();
            var blL = AddCarMesh(PrimitiveType.Cube, "BrakelightL", car.transform, new Vector3(-0.62f, 0.38f, -2.21f), new Vector3(0.46f, 0.16f, 0.06f), brakeMat).GetComponent<Renderer>();
            var blR = AddCarMesh(PrimitiveType.Cube, "BrakelightR", car.transform, new Vector3(0.62f, 0.38f, -2.21f), new Vector3(0.46f, 0.16f, 0.06f), brakeMat).GetComponent<Renderer>();

            var frontSpotL = CreateHeadlightSpot(car.transform, "SpotL", new Vector3(-0.62f, 0.35f, 2.25f));
            var frontSpotR = CreateHeadlightSpot(car.transform, "SpotR", new Vector3(0.62f, 0.35f, 2.25f));

            var wcFL = CreateWheel(car.transform, "WheelFL", new Vector3(-0.92f, -0.02f, 1.38f), trimMat, rimMat, out Transform mFL);
            var wcFR = CreateWheel(car.transform, "WheelFR", new Vector3(0.92f, -0.02f, 1.38f), trimMat, rimMat, out Transform mFR);
            var wcRL = CreateWheel(car.transform, "WheelRL", new Vector3(-0.92f, -0.02f, -1.38f), trimMat, rimMat, out Transform mRL);
            var wcRR = CreateWheel(car.transform, "WheelRR", new Vector3(0.92f, -0.02f, -1.38f), trimMat, rimMat, out Transform mRR);

            var leftExit = new GameObject("LeftExitPoint").transform;
            leftExit.SetParent(car.transform, false);
            leftExit.localPosition = new Vector3(-1.95f, 0.1f, 0.0f);
            var rightExit = new GameObject("RightExitPoint").transform;
            rightExit.SetParent(car.transform, false);
            rightExit.localPosition = new Vector3(1.95f, 0.1f, 0.0f);

            car.AddComponent<VehicleInput>();
            var fuel = car.AddComponent<FuelSystem>();
            car.AddComponent<FuelWarning>();
            var vc = car.AddComponent<VehicleController>();
            vc.ConfigureReferences(wcFL, wcFR, wcRL, wcRR, mFL, mFR, mRL, mRR,
                new[] { frontSpotL, frontSpotR }, new[] { blL, blR }, new[] { hlL, hlR });
            car.AddComponent<VehicleAudio>();
            var entry = car.AddComponent<VehicleEntryExit>();
            entry.SetExitPoints(leftExit, rightExit);
            _ = fuel;

            return car;
        }

        private static Light CreateHeadlightSpot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = 42f;
            l.spotAngle = 58f;
            l.intensity = 4.2f;
            l.color = new Color(1f, 0.96f, 0.86f);
            l.enabled = false;
            return l;
        }

        private static WheelCollider CreateWheel(Transform carRoot, string name, Vector3 localPos, Material tyreMat, Material rimMat, out Transform meshPivot)
        {
            var wcObj = new GameObject($"{name}_Collider");
            wcObj.transform.SetParent(carRoot, false);
            wcObj.transform.localPosition = localPos;
            var wc = wcObj.AddComponent<WheelCollider>();
            wc.radius = 0.36f;

            var pivot = new GameObject($"{name}_Visual").transform;
            pivot.SetParent(carRoot, false);
            pivot.localPosition = localPos;

            var tyre = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tyre.name = "Tyre";
            tyre.transform.SetParent(pivot, false);
            tyre.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            tyre.transform.localScale = new Vector3(0.72f, 0.14f, 0.72f);
            tyre.GetComponent<Renderer>().sharedMaterial = tyreMat;
            Object.DestroyImmediate(tyre.GetComponent<Collider>());

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "Rim";
            rim.transform.SetParent(pivot, false);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rim.transform.localScale = new Vector3(0.46f, 0.155f, 0.46f);
            rim.GetComponent<Renderer>().sharedMaterial = rimMat;
            Object.DestroyImmediate(rim.GetComponent<Collider>());

            meshPivot = pivot;
            return wc;
        }

        private static VehicleCamera BuildMainCamera(Transform player, Transform vehicle, VehicleController vc)
        {
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 350f;
            cam.fieldOfView = 60f;
            camObj.AddComponent<AudioListener>();

            var vCam = camObj.AddComponent<VehicleCamera>();
            vCam.SetTargets(player, vehicle, vc);
            camObj.transform.position = player.position + new Vector3(0f, 3f, -5f);
            camObj.transform.LookAt(player.position + Vector3.up * 1.4f);
            return vCam;
        }

        private static void BuildGameplayUI(VehicleCamera targetCam)
        {
            Canvas canvas = CreateCanvas("GameHUDCanvas");
            RectTransform safe = CreateSafePanel(canvas.transform);

            // Background touch camera drag zone (behind controls)
            var dragObj = new GameObject("CameraDragZone", typeof(RectTransform), typeof(Image), typeof(CameraDragPanel));
            dragObj.transform.SetParent(safe, false);
            var dRt = dragObj.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.25f, 0.20f);
            dRt.anchorMax = new Vector2(0.85f, 0.90f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;
            dragObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            dragObj.GetComponent<CameraDragPanel>().targetCamera = targetCam;

            // Walking Panel
            GameObject walkPanel = CreateContainer(safe, "WalkingPanel");
            var joyBg = CreatePanel(walkPanel.transform, "JoystickBG", new Vector2(0.04f, 0.08f), new Vector2(0.20f, 0.36f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.16f));
            var joyHandle = CreatePanel(joyBg.transform, "Handle", new Vector2(0.32f, 0.32f), new Vector2(0.68f, 0.68f), Vector2.zero, Vector2.zero, new Color(0.22f, 0.78f, 1f, 0.78f));
            var joy = joyBg.gameObject.AddComponent<VirtualJoystick>();
            joy.handle = joyHandle;
            var runBtnObj = CreateButton(walkPanel.transform, "RunBtn", "RUN", new Color(0.18f, 0.45f, 0.72f, 0.85f), new Vector2(0.84f, 0.10f), new Vector2(0.96f, 0.25f), 22);
            var runHold = runBtnObj.gameObject.AddComponent<HoldControlButton>();
            var interactBtn = CreateButton(walkPanel.transform, "InteractBtn", "ENTER", new Color(0.14f, 0.72f, 0.48f, 0.95f), new Vector2(0.70f, 0.28f), new Vector2(0.88f, 0.42f), 24);
            var interactLabel = interactBtn.GetComponentInChildren<Text>();
            interactBtn.gameObject.SetActive(false);

            // Driving Panel
            GameObject drivePanel = CreateContainer(safe, "DrivingPanel");
            var steerL = CreateButton(drivePanel.transform, "SteerLeft", "<", new Color(0.12f, 0.16f, 0.24f, 0.82f), new Vector2(0.03f, 0.08f), new Vector2(0.13f, 0.26f), 42).gameObject.AddComponent<HoldControlButton>();
            var steerR = CreateButton(drivePanel.transform, "SteerRight", ">", new Color(0.12f, 0.16f, 0.24f, 0.82f), new Vector2(0.15f, 0.08f), new Vector2(0.25f, 0.26f), 42).gameObject.AddComponent<HoldControlButton>();
            var gas = CreateButton(drivePanel.transform, "GasBtn", "GAS", new Color(0.14f, 0.68f, 0.42f, 0.86f), new Vector2(0.86f, 0.08f), new Vector2(0.97f, 0.34f), 26).gameObject.AddComponent<HoldControlButton>();
            var brake = CreateButton(drivePanel.transform, "BrakeBtn", "BRAKE", new Color(0.82f, 0.20f, 0.18f, 0.86f), new Vector2(0.73f, 0.08f), new Vector2(0.84f, 0.28f), 22).gameObject.AddComponent<HoldControlButton>();
            var rev = CreateButton(drivePanel.transform, "ReverseBtn", "REV", new Color(0.68f, 0.46f, 0.14f, 0.85f), new Vector2(0.63f, 0.08f), new Vector2(0.71f, 0.20f), 18).gameObject.AddComponent<HoldControlButton>();
            var hbrake = CreateButton(drivePanel.transform, "HandbrakeBtn", "P", new Color(0.55f, 0.16f, 0.16f, 0.85f), new Vector2(0.73f, 0.30f), new Vector2(0.84f, 0.40f), 20).gameObject.AddComponent<HoldControlButton>();
            var horn = CreateButton(drivePanel.transform, "HornBtn", "HORN", new Color(0.22f, 0.32f, 0.46f, 0.85f), new Vector2(0.86f, 0.36f), new Vector2(0.97f, 0.46f), 18).gameObject.AddComponent<HoldControlButton>();

            Button camBtn = CreateButton(drivePanel.transform, "CamBtn", "CAM", new Color(0.16f, 0.22f, 0.32f, 0.85f), new Vector2(0.74f, 0.86f), new Vector2(0.82f, 0.96f), 18);
            Button lightsBtn = CreateButton(drivePanel.transform, "LightsBtn", "LIGHTS", new Color(0.16f, 0.22f, 0.32f, 0.85f), new Vector2(0.64f, 0.86f), new Vector2(0.73f, 0.96f), 16);
            Button todBtn = CreateButton(drivePanel.transform, "TimeBtn", "TIME", new Color(0.16f, 0.22f, 0.32f, 0.85f), new Vector2(0.55f, 0.86f), new Vector2(0.63f, 0.96f), 16);
            Button exitBtn = CreateButton(drivePanel.transform, "ExitBtn", "EXIT", new Color(0.86f, 0.38f, 0.14f, 0.92f), new Vector2(0.83f, 0.86f), new Vector2(0.91f, 0.96f), 18);
            Button setBtn = CreateButton(drivePanel.transform, "SettingsBtn", "SET", new Color(0.20f, 0.25f, 0.34f, 0.85f), new Vector2(0.92f, 0.86f), new Vector2(0.98f, 0.96f), 16);

            // Driving HUD telemetry cluster
            GameObject hudRoot = CreateContainer(safe, "DrivingHUD");
            RectTransform dash = CreatePanel(hudRoot.transform, "DashPanel", new Vector2(0.03f, 0.72f), new Vector2(0.28f, 0.96f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.09f, 0.15f, 0.80f));
            Text speedTxt = CreateText(dash, "SpeedVal", "0", 56, FontStyle.Bold, Color.white, new Vector2(0.06f, 0.36f), new Vector2(0.56f, 0.94f), TextAnchor.MiddleLeft);
            CreateText(dash, "SpeedUnit", "KM/H", 16, FontStyle.Normal, new Color(0.62f, 0.75f, 0.88f), new Vector2(0.06f, 0.22f), new Vector2(0.45f, 0.40f), TextAnchor.MiddleLeft);
            Text gearTxt = CreateText(dash, "GearVal", "P", 42, FontStyle.Bold, new Color(0.24f, 0.84f, 1f), new Vector2(0.62f, 0.42f), new Vector2(0.94f, 0.92f), TextAnchor.MiddleCenter);
            Text engTxt = CreateText(dash, "EngineVal", "ENGINE ON", 14, FontStyle.Bold, new Color(0.28f, 0.92f, 0.56f), new Vector2(0.56f, 0.24f), new Vector2(0.95f, 0.42f), TextAnchor.MiddleCenter);
            Slider fBar = CreateSlider(dash, "FuelBar", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.20f), new Color(0.18f, 0.85f, 0.55f));
            fBar.interactable = false;
            Text fuelPct = CreateText(hudRoot.transform, "FuelLabel", "FUEL 100% (60.0L)", 18, FontStyle.Bold, Color.white, new Vector2(0.03f, 0.66f), new Vector2(0.28f, 0.72f), TextAnchor.MiddleLeft);
            Text cashTxt = CreateText(hudRoot.transform, "CashText", "$250.00", 20, FontStyle.Bold, new Color(0.42f, 0.92f, 0.62f), new Vector2(0.30f, 0.88f), new Vector2(0.48f, 0.96f), TextAnchor.MiddleLeft);

            // Low fuel alert banner
            RectTransform bannerRt = CreatePanel(hudRoot.transform, "LowFuelBanner", new Vector2(0.30f, 0.76f), new Vector2(0.70f, 0.84f), Vector2.zero, Vector2.zero, new Color(0.86f, 0.28f, 0.08f, 0.92f));
            Text bannerTxt = CreateText(bannerRt, "LowFuelText", "LOW FUEL — Visit Petrol Station", 20, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            bannerRt.gameObject.SetActive(false);

            Button refuelBtn = CreateButton(hudRoot.transform, "RefuelPromptBtn", "REFUEL AT PUMP", new Color(0.08f, 0.66f, 0.88f, 0.96f), new Vector2(0.38f, 0.16f), new Vector2(0.62f, 0.26f), 22);
            refuelBtn.gameObject.SetActive(false);

            // Refuel Modal & Settings Modal
            RefuelUI refuelUi = BuildRefuelModal(safe);
            GameObject settingsPanel = BuildSettingsPanel(safe);

            var hud = canvas.gameObject.AddComponent<DrivingHUD>();
            Image fFill = fBar.fillRect != null ? fBar.fillRect.GetComponent<Image>() : null;
            hud.WireReferences(hudRoot, speedTxt, gearTxt, engTxt, fuelPct, cashTxt, fBar, fFill, bannerRt.gameObject, bannerTxt, refuelBtn, refuelUi);

            var mobile = canvas.gameObject.AddComponent<MobileControls>();
            mobile.WireWalking(walkPanel, joy, runHold, interactBtn, interactLabel);
            mobile.WireDriving(drivePanel, steerL, steerR, gas, brake, rev, hbrake, horn, camBtn, exitBtn, lightsBtn, todBtn, setBtn, settingsPanel);
        }

        private static RefuelUI BuildRefuelModal(RectTransform safe)
        {
            RectTransform modal = CreatePanel(safe, "RefuelModal", new Vector2(0.24f, 0.16f), new Vector2(0.76f, 0.84f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.10f, 0.17f, 0.96f));
            Text title = CreateText(modal, "Title", "VYBORA CENTRAL FUEL", 30, FontStyle.Bold, new Color(0.26f, 0.84f, 1f), new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.94f), TextAnchor.MiddleCenter);
            Text curr = CreateText(modal, "CurrentFuel", "Current Fuel: 0 / 60 L", 20, FontStyle.Normal, Color.white, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.81f), TextAnchor.MiddleCenter);
            Text sel = CreateText(modal, "SelectedLitres", "0.0 L", 40, FontStyle.Bold, Color.white, new Vector2(0.28f, 0.56f), new Vector2(0.72f, 0.70f), TextAnchor.MiddleCenter);
            Button minus = CreateButton(modal, "MinusBtn", "-5L", new Color(0.28f, 0.34f, 0.44f), new Vector2(0.10f, 0.57f), new Vector2(0.24f, 0.69f), 22);
            Button plus = CreateButton(modal, "PlusBtn", "+5L", new Color(0.28f, 0.34f, 0.44f), new Vector2(0.76f, 0.57f), new Vector2(0.90f, 0.69f), 22);
            Button p25 = CreateButton(modal, "Pct25Btn", "25%", new Color(0.16f, 0.30f, 0.46f), new Vector2(0.08f, 0.42f), new Vector2(0.32f, 0.52f), 20);
            Button p50 = CreateButton(modal, "Pct50Btn", "50%", new Color(0.16f, 0.30f, 0.46f), new Vector2(0.38f, 0.42f), new Vector2(0.62f, 0.52f), 20);
            Button full = CreateButton(modal, "FullBtn", "FULL TANK", new Color(0.16f, 0.42f, 0.62f), new Vector2(0.68f, 0.42f), new Vector2(0.92f, 0.52f), 19);
            Text ppl = CreateText(modal, "PricePerL", "Price: $1.65 / L", 18, FontStyle.Normal, new Color(0.76f, 0.84f, 0.92f), new Vector2(0.08f, 0.32f), new Vector2(0.48f, 0.40f), TextAnchor.MiddleLeft);
            Text tot = CreateText(modal, "TotalPrice", "Total: $0.00", 24, FontStyle.Bold, new Color(0.42f, 0.92f, 0.62f), new Vector2(0.50f, 0.32f), new Vector2(0.92f, 0.40f), TextAnchor.MiddleRight);
            Text fb = CreateText(modal, "Feedback", "", 18, FontStyle.Normal, new Color(0.96f, 0.86f, 0.48f), new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.30f), TextAnchor.MiddleCenter);
            Button close = CreateButton(modal, "CloseBtn", "CLOSE", new Color(0.32f, 0.34f, 0.38f), new Vector2(0.08f, 0.06f), new Vector2(0.44f, 0.18f), 22);
            Button confirm = CreateButton(modal, "ConfirmBtn", "CONFIRM REFUEL", new Color(0.14f, 0.70f, 0.46f), new Vector2(0.50f, 0.06f), new Vector2(0.92f, 0.18f), 22);

            var ui = modal.gameObject.AddComponent<RefuelUI>();
            ui.WireReferences(modal.gameObject, title, curr, sel, ppl, tot, fb, minus, plus, p25, p50, full, confirm, close);
            return ui;
        }

        private static GameObject BuildSettingsPanel(RectTransform safe)
        {
            RectTransform p = CreatePanel(safe, "SettingsPanel", new Vector2(0.24f, 0.10f), new Vector2(0.76f, 0.90f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 0.96f));
            CreateText(p, "Title", "SETTINGS & AUDIO", 30, FontStyle.Bold, Color.white, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.95f), TextAnchor.MiddleCenter);

            Slider master = LabeledSlider(p, "Master Volume", 0.76f);
            Slider engine = LabeledSlider(p, "Engine Volume", 0.66f);
            Slider env = LabeledSlider(p, "Environment Volume", 0.56f);
            Slider music = LabeledSlider(p, "Music Volume", 0.46f);
            Slider ui = LabeledSlider(p, "UI Volume", 0.36f);
            Slider camSens = LabeledSlider(p, "Camera Sensitivity", 0.26f);
            camSens.minValue = 0.25f;
            camSens.maxValue = 3.0f;
            camSens.value = 1.0f;

            CreateText(p, "BackendLbl", "Backend URL (optional AI avatar)", 16, FontStyle.Normal, new Color(0.74f, 0.82f, 0.92f),
                new Vector2(0.08f, 0.18f), new Vector2(0.45f, 0.24f), TextAnchor.MiddleLeft);
            InputField urlInput = CreateInputField(p, "BackendUrlInput", new Vector2(0.45f, 0.17f), new Vector2(0.92f, 0.24f));

            Button saveBtn = CreateButton(p, "SaveBtn", "SAVE", new Color(0.14f, 0.62f, 0.90f), new Vector2(0.08f, 0.05f), new Vector2(0.34f, 0.13f), 20);
            Button menuBtn = CreateButton(p, "MenuBtn", "MAIN MENU", new Color(0.28f, 0.32f, 0.40f), new Vector2(0.37f, 0.05f), new Vector2(0.63f, 0.13f), 19);
            Button closeBtn = CreateButton(p, "CloseBtn", "CLOSE", new Color(0.50f, 0.20f, 0.20f), new Vector2(0.66f, 0.05f), new Vector2(0.92f, 0.13f), 20);

            var sui = p.gameObject.AddComponent<SettingsUI>();
            sui.WireReferences(master, engine, env, music, ui, camSens, urlInput, saveBtn, menuBtn, closeBtn);
            p.gameObject.SetActive(false);
            return p.gameObject;
        }

        private static Slider LabeledSlider(RectTransform parent, string label, float yMin)
        {
            CreateText(parent, $"{label}_Lbl", label, 18, FontStyle.Normal, Color.white,
                new Vector2(0.08f, yMin), new Vector2(0.44f, yMin + 0.07f), TextAnchor.MiddleLeft);
            return CreateSlider(parent, $"{label}_Slider", new Vector2(0.46f, yMin + 0.01f), new Vector2(0.92f, yMin + 0.06f), new Color(0.18f, 0.72f, 0.96f));
        }

        private static Canvas CreateCanvas(string name)
        {
            var obj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = obj.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return c;
        }

        private static RectTransform CreateSafePanel(Transform parent)
        {
            var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static GameObject CreateContainer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color,
            Vector2 aMin, Vector2 aMax, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bg, Vector2 aMin, Vector2 aMax, int fontSize)
        {
            RectTransform rt = CreatePanel(parent, name, aMin, aMax, Vector2.zero, Vector2.zero, bg);
            var btn = rt.gameObject.AddComponent<Button>();
            CreateText(rt, "Label", label, fontSize, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            return btn;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color fillColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            CreatePanel(rt, "Background", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.16f, 0.20f, 0.28f, 0.9f));
            var fillArea = CreateContainer(rt, "FillArea").GetComponent<RectTransform>();
            var fill = CreatePanel(fillArea, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, fillColor);

            var s = go.GetComponent<Slider>();
            s.fillRect = fill;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = 0.8f;
            return s;
        }

        private static InputField CreateInputField(Transform parent, string name, Vector2 aMin, Vector2 aMax)
        {
            RectTransform rt = CreatePanel(parent, name, aMin, aMax, Vector2.zero, Vector2.zero, new Color(0.12f, 0.16f, 0.24f, 1f));
            var txt = CreateText(rt, "Text", "", 16, FontStyle.Normal, Color.white, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f), TextAnchor.MiddleLeft);
            txt.supportRichText = false;
            var input = rt.gameObject.AddComponent<InputField>();
            input.textComponent = txt;
            return input;
        }

        private static GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Material mat, string tagName)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!string.IsNullOrEmpty(tagName)) go.tag = tagName;
            int layer = LayerMask.NameToLayer(tagName);
            if (layer >= 0) go.layer = layer;
            return go;
        }

        private static GameObject AddCarMesh(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Material CreateMaterial(string name, Color color, float smoothness, string textureResource = null, float metallic = 0.08f)
        {
            string matPath = $"Assets/Materials/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null) return existing;

            Directory.CreateDirectory("Assets/Materials");
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (!string.IsNullOrEmpty(textureResource))
            {
                Texture2D tex = Resources.Load<Texture2D>(textureResource);
                if (tex != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    else mat.mainTexture = tex;
                }
            }

            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }
    }
}
#endif
