// rts/src/Game/Assets/Scripts/Bootstrap/AutoBootstrap.cs
// Makes pressing Play in ANY scene show the simulation: after every scene load (the first, and each reload MatchLauncher causes) it adds a
// SimulationHost with its LocalCommands (the one local command path), GateView, FogView, EventView, CoreView and ResourceFieldView, a camera with its RtsCameraController, a directional
// light, a TerrainView, a SelectionController and the HUD canvas if the scene does not already have them. The flat grey ground plane of Phase 0 is no longer added (TerrainView draws the
// real terrain at the same height as layer 0 and the two would overlap); EnsureGround stays available as a fallback.
// While the host is idle (no match: the setup screen's turn, player_interface_2.md UI-12) it adds only the camera, light, EventSystem
// and the menu canvas with the setup screen, none of the match views.
// Part of Rts.Game (Unity side, presentation only). Delete this file once a real entry scene exists; the
// Ensure* helpers are also used by the editor menu item RTS > Create Bootstrap Scene.
//
// Camera: a fixed three-quarter top-down view. The camera object starts at (32, 40, -10) looking at the map centre
// (32, 0, 32), but RtsCameraController takes over on the first frame (55 degree pitch, focus on the map centre, pan and zoom).
// Simulation tile (x, y) is Unity world (x, layer height, y), one tile = one world unit.
using Rts.Game.CameraRig;
using Rts.Game.Hud;
using Rts.Game.Presentation;
using Rts.Game.TerrainDisplay;
using Rts.Game.UnitSelection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Rts.Game.Bootstrap
{
    /// <summary>Runtime bootstrap. Every Ensure* method is idempotent: it does nothing if the thing already exists.</summary>
    public static class AutoBootstrap
    {
        /// <summary>Camera position. Unit: world units. Range: any; chosen so the whole 64x64 map is in view at 60 degrees field of view.</summary>
        public static readonly Vector3 CameraPosition = new Vector3(32f, 40f, -10f);

        /// <summary>Point the camera looks at: the map centre on the ground. Unit: world units.</summary>
        public static readonly Vector3 MapCentre = new Vector3(32f, 0f, 32f);

        /// <summary>Map edge length. Unit: tiles. Range: 1 upward; 64 is the greybox map size.</summary>
        public const float MapSizeTiles = 64f;

        /// <summary>Name of the ground plane object, used to avoid creating it twice.</summary>
        private const string GroundName = "Greybox Ground";

        /// <summary>Runs once after the first scene has loaded in Play mode: sets it up and subscribes to every later scene load.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Run()
        {
            // Removed first so a Play session with domain reload off does not subscribe twice.
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureAll();
        }

        /// <summary>Sets up each scene loaded after the first (the reloads MatchLauncher.Load causes).</summary>
        /// <param name="scene">The loaded scene.</param>
        /// <param name="mode">How it was loaded.</param>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureAll();
        }

        /// <summary>Adds what the scene lacks: the menu set while the host is idle, else the full match set.</summary>
        private static void EnsureAll()
        {
            SimulationHost host = EnsureHost();
            if (host.IsIdle)
            {
                EnsureCamera();
                EnsureCameraController();
                EnsureLight();
                EnsureEventSystem();
                EnsureMenu();
                return;
            }
            EnsureLocalCommands();
            EnsureComponent<GateView>(EnsureHost().gameObject);
            EnsureComponent<FogView>(EnsureHost().gameObject);
            EnsureComponent<EventView>(EnsureHost().gameObject);
            EnsureComponent<CoreView>(EnsureHost().gameObject);
            EnsureComponent<ResourceFieldView>(EnsureHost().gameObject);
            EnsureCamera();
            EnsureCameraController();
            EnsureLight();
            EnsureTerrainView();
            EnsureSelection();
            EnsureHud();
        }

        /// <summary>Adds LocalCommands, the one local command path, to the SimulationHost object unless it already has one.</summary>
        /// <returns>The existing or new component.</returns>
        public static LocalCommands EnsureLocalCommands()
        {
            // The host object (created first if there is none).
            SimulationHost host = EnsureHost();
            LocalCommands existing = host.GetComponent<LocalCommands>();
            if (existing != null)
            {
                return existing;
            }
            return host.gameObject.AddComponent<LocalCommands>();
        }

        /// <summary>
        /// Makes sure the "HUD" object exists with every panel (adding missing ones to an existing HUD): one screen-space Canvas scaled from a 1920 x 1080 landscape
        /// reference (match 0.5, player_interface.md rule 7) carrying the HUD panels: resource bar, timeline bar, Core widget, selected-unit panel, minimap, command card, build placement, ability targeting, game menu and end screen, replay playback bar, mission objectives and messages (missions only), message line; plus an EventSystem with the Input System UI module. Built from code so no scene or prefab is edited by text.
        /// </summary>
        /// <returns>The existing or new message line, the first HUD panel.</returns>
        public static MessageLine EnsureHud()
        {
            // The HUD object: the one holding a MessageLine (a saved scene may have an older HUD missing newer panels), else a new canvas.
            MessageLine existing = Object.FindAnyObjectByType<MessageLine>();
            GameObject hud = existing != null ? existing.gameObject : CreateHudCanvas("HUD");
            EnsureComponent<ResourceBar>(hud);
            EnsureComponent<TimelineBar>(hud);
            EnsureComponent<CoreWidget>(hud);
            EnsureComponent<SelectionPanel>(hud);
            EnsureComponent<Minimap>(hud);
            EnsureComponent<CommandCard>(hud);
            EnsureComponent<BuildPlacement>(hud);
            EnsureComponent<AbilityTargeting>(hud);
            EnsureComponent<GameMenu>(hud);
            EnsureComponent<PlaybackBar>(hud);
            SimulationHost host = Object.FindAnyObjectByType<SimulationHost>();
            if (host != null && host.Mission != null)
            {
                // Objectives, mission messages and highlight rings, only while a campaign mission runs (player_interface_3.md section 5).
                EnsureComponent<MissionHud>(hud);
            }
            EnsureEventSystem();
            return EnsureComponent<MessageLine>(hud);
        }

        /// <summary>Adds an EventSystem with the Input System UI module unless one exists.</summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                // Routes Input System pointer events (real and Funplay's synthetic ones) to the HUD and menu buttons.
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
        }

        /// <summary>Creates the "Menu" canvas with the main menu, the replay list and the skirmish setup screen unless they exist.</summary>
        /// <returns>The existing or new setup screen.</returns>
        public static SkirmishSetup EnsureMenu()
        {
            SkirmishSetup existing = Object.FindAnyObjectByType<SkirmishSetup>();
            GameObject menu = existing != null ? existing.gameObject : CreateHudCanvas("Menu");
            EnsureComponent<MainMenu>(menu);
            EnsureComponent<ReplayList>(menu);
            return EnsureComponent<SkirmishSetup>(menu);
        }

        /// <summary>Creates a canvas object (the HUD or the menu): a screen-space overlay Canvas scaled from 1920 x 1080 (match 0.5) with a GraphicRaycaster.</summary>
        /// <param name="name">Object name in the Hierarchy ("HUD" or "Menu").</param>
        private static GameObject CreateHudCanvas(string name)
        {
            GameObject hud = new GameObject(name, typeof(RectTransform));
            Canvas canvas = hud.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = hud.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            hud.AddComponent<GraphicRaycaster>();
            return hud;
        }

        /// <summary>Returns the component of type T on the object, adding it first if missing.</summary>
        /// <param name="target">The object to look on.</param>
        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T existing = target.GetComponent<T>();
            return existing != null ? existing : target.AddComponent<T>();
        }

        /// <summary>Adds the RTS camera controller (pan, zoom, bounds) to the scene's camera unless it already has one.</summary>
        /// <returns>The existing or new controller.</returns>
        public static RtsCameraController EnsureCameraController()
        {
            // The scene's camera (created first if there is none).
            Camera camera = EnsureCamera();
            RtsCameraController existing = camera.GetComponent<RtsCameraController>();
            if (existing != null)
            {
                return existing;
            }
            return camera.gameObject.AddComponent<RtsCameraController>();
        }

        /// <summary>Creates the "Terrain View" object with a TerrainView component unless one is already in a loaded scene.</summary>
        /// <returns>The existing or new terrain view.</returns>
        public static TerrainView EnsureTerrainView()
        {
            TerrainView existing = Object.FindAnyObjectByType<TerrainView>();
            if (existing != null)
            {
                return existing;
            }
            GameObject terrainObject = new GameObject("Terrain View");
            return terrainObject.AddComponent<TerrainView>();
        }

        /// <summary>Creates the "Selection Controller" object with a SelectionController component unless one is already in a loaded scene.</summary>
        /// <returns>The existing or new selection controller.</returns>
        public static SelectionController EnsureSelection()
        {
            SelectionController existing = Object.FindAnyObjectByType<SelectionController>();
            if (existing != null)
            {
                return existing;
            }
            GameObject selectionObject = new GameObject("Selection Controller");
            return selectionObject.AddComponent<SelectionController>();
        }

        /// <summary>Creates the "SimulationHost" object with a SimulationHost component unless one is already in a loaded scene.</summary>
        /// <returns>The existing or new host.</returns>
        public static SimulationHost EnsureHost()
        {
            // An existing host, for example from the saved Bootstrap scene.
            SimulationHost existing = Object.FindAnyObjectByType<SimulationHost>();
            if (existing != null)
            {
                return existing;
            }
            GameObject hostObject = new GameObject("SimulationHost");
            return hostObject.AddComponent<SimulationHost>();
        }

        /// <summary>Creates the three-quarter top-down camera (tagged MainCamera, with an audio listener) unless the scene has any camera.</summary>
        /// <returns>The existing first camera or the new one.</returns>
        public static Camera EnsureCamera()
        {
            Camera existing = Object.FindAnyObjectByType<Camera>();
            if (existing != null)
            {
                return existing;
            }
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.11f, 0.13f, 1f);
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 200f;
            cameraObject.transform.position = CameraPosition;
            cameraObject.transform.LookAt(MapCentre);
            return camera;
        }

        /// <summary>Creates a directional light unless the scene already has one.</summary>
        /// <returns>The existing or new directional light.</returns>
        public static Light EnsureLight()
        {
            // Every light in the loaded scenes; order does not matter.
            Light[] lights = Object.FindObjectsByType<Light>();
            foreach (Light existing in lights)
            {
                if (existing.type == LightType.Directional)
                {
                    return existing;
                }
            }
            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.color = Color.white;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return light;
        }

        /// <summary>
        /// Creates a dark ground plane covering the 64x64 map at y = 0 so the cubes have something to sit on.
        /// Fallback only since Phase 1 (TerrainView draws the terrain); Run no longer calls it. It uses an instanced
        /// material, so the editor scene creator does not call it either.
        /// </summary>
        public static void EnsureGround()
        {
            if (GameObject.Find(GroundName) != null)
            {
                return;
            }
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = GroundName;
            // A Unity plane is 10x10 units at scale 1, so scale by MapSizeTiles / 10 on X and Z.
            float scale = MapSizeTiles / 10f;
            ground.transform.localScale = new Vector3(scale, 1f, scale);
            ground.transform.position = new Vector3(MapSizeTiles / 2f, 0f, MapSizeTiles / 2f);
            Collider groundCollider = ground.GetComponent<Collider>();
            if (groundCollider != null)
            {
                Object.Destroy(groundCollider);
            }
            ground.GetComponent<Renderer>().material.color = new Color(0.22f, 0.24f, 0.22f, 1f);
        }
    }
}
