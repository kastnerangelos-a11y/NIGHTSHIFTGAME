using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.Player;
using NightShift.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Generates the player's flat: an old 1-room apartment ("1-Zimmer-Wohnung") in a 1970s block
    /// on Luzernerstrasse, Merlischachen. Menu: Night Shift > Build Apartment Scene.
    ///
    /// Layout (metres, origin = south-west floor corner):
    ///   z 3..7  living/bedroom (bed, desk + PC, TV, armchair, window with roller shutter facing the lake)
    ///   z 0..3  x 0..3.6 entrance (Entrée) + kitchenette, front door on the south wall
    ///           x 3.6..6 bathroom (door on its west wall)
    /// </summary>
    [InitializeOnLoad]
    public static class ApartmentBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Apartment.unity";
        public const float H = 2.45f;     // ceiling height
        public const float T = 0.12f;     // wall thickness
        public const float DoorH = 2.0f;

        static ApartmentBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
                if (!System.IO.File.Exists(ScenePath) && !SessionState.GetBool("NightShift.AutoBuilt", false))
                {
                    SessionState.SetBool("NightShift.AutoBuilt", true);
                    Debug.Log("[Night Shift] Apartment scene not found - generating it.");
                    Build();
                    return;
                }
                // Editor started on an empty untitled scene: open the apartment so Play does something.
                var active = EditorSceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(active.path) && !active.isDirty && System.IO.File.Exists(ScenePath)
                    && !SessionState.GetBool("NightShift.AutoOpened", false))
                {
                    SessionState.SetBool("NightShift.AutoOpened", true);
                    EditorSceneManager.OpenScene(ScenePath);
                }
            };
        }

        [MenuItem("Night Shift/Build Apartment Scene")]
        public static void Build()
        {
            if (System.IO.File.Exists(ScenePath) && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Night Shift", "Regenerate the Apartment scene? Manual changes to it will be lost.", "Regenerate", "Cancel"))
                return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            StoryContent.Build();
            ResetCache();
            PropKit.Seed(42);
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 8);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Parent = Group("Apartment", null);

            ConfigureRenderSettings();
            BuildShell();
            ApartmentProps.Build();
            BuildWindowView();
            BuildPlayerAndManagers();
            MakeStaticRecursive(Parent);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath, 1); // 0 = MainMenu
            AssetDatabase.SaveAssets();
            Debug.Log("[Night Shift] Apartment scene built: " + ScenePath);
        }

        // ------------------------------------------------------------------ settings

        public static void ConfigureRenderSettings()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.05f, 0.06f, 0.07f);
            RenderSettings.ambientEquatorColor = new Color(0.04f, 0.045f, 0.045f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.02f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.035f, 0.04f);
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = RenderingSetup.NightReflection();
            RenderSettings.reflectionIntensity = 0.6f;
        }

        // ------------------------------------------------------------------ shell

        private static void BuildShell()
        {
            var wall = Mat("WallRaufaser", new Color(0.78f, 0.75f, 0.64f), 0.3f, 0.05f, 0.9f);           // yellowed woodchip paint
            var wallKitchen = Mat("KitchenTile", new Color(0.66f, 0.62f, 0.5f), 0.25f, 0.5f, 0.4f);        // 70s beige tiles
            var wallBath = Mat("BathTileGreen", new Color(0.55f, 0.62f, 0.56f), 0.3f, 0.5f, 0.5f);
            var laminate = Mat("FloorLaminateOak", new Color(0.55f, 0.43f, 0.3f), 0.35f, 0.25f, 0.5f);
            var floorTile = Mat("FloorTileBrown", new Color(0.42f, 0.33f, 0.25f), 0.35f, 0.35f, 0.3f);
            var ceiling = Mat("Ceiling", new Color(0.74f, 0.72f, 0.66f), 0.3f, 0.05f, 0.9f);
            var doorMat = Mat("DoorEntranceBrown", new Color(0.35f, 0.25f, 0.17f), 0.35f, 0.3f, 0.3f);
            var doorWhite = Mat("DoorInteriorWhite", new Color(0.82f, 0.8f, 0.74f), 0.3f, 0.3f, 0.4f);
            var frameWhite = Mat("FrameWhite", new Color(0.86f, 0.84f, 0.78f), 0.25f, 0.3f, 0.3f);
            var skirt = Mat("SkirtingOak", new Color(0.48f, 0.36f, 0.24f), 0.3f, 0.3f);
            var glass = MakeTransparent(Mat("WindowGlass", new Color(0.25f, 0.3f, 0.32f), 0.15f, 0.95f), 0.2f);

            var shell = Group("Shell");
            var prev = Parent; Parent = shell;

            Box("Floor_Main", new Vector3(3, -0.05f, 5), new Vector3(6, 0.1f, 4), laminate);
            Box("Floor_Hall", new Vector3(1.8f, -0.05f, 1.5f), new Vector3(3.6f, 0.1f, 3), floorTile);
            Box("Floor_Bath", new Vector3(4.8f, -0.03f, 1.5f), new Vector3(2.4f, 0.1f, 3), floorTile);
            Box("Ceiling", new Vector3(3, H + 0.05f, 3.5f), new Vector3(6.2f, 0.1f, 7.2f), ceiling);
            Box("DoorMat", new Vector3(0.8f, 0.006f, 0.45f), new Vector3(0.8f, 0.012f, 0.5f), Mat("DoorMatCoir", new Color(0.4f, 0.3f, 0.2f), 0.5f, 0.02f), null, true, false);

            WallX("Wall_S", 0f, 0f, 6f, wall, (0.35f, 1.25f, 0f, DoorH));
            WallX("Wall_N", 7f, 0f, 6f, wall, (2.3f, 4.1f, 0.85f, 2.15f));
            WallZ("Wall_W", 0f, 0f, 7f, wall);
            WallZ("Wall_E", 6f, 0f, 7f, wall);
            WallX("Wall_HallMain", 3f, 0f, 6f, wall, (0.6f, 1.45f, 0f, DoorH));
            WallZ("Wall_Bath_W", 3.6f, 0f, 3f, wallBath, (1.55f, 2.3f, 0f, DoorH));

            // Tile cladding: kitchen backsplash, bathroom walls to 1.6 m
            Box("Backsplash", new Vector3(2.65f, 1.2f, 0.065f), new Vector3(1.7f, 0.6f, 0.01f), wallKitchen, null, true, false);
            Box("BathTile_S", new Vector3(4.8f, 0.8f, 0.065f), new Vector3(2.38f, 1.6f, 0.01f), wallBath, null, true, false);
            Box("BathTile_N", new Vector3(4.8f, 0.8f, 2.935f), new Vector3(2.38f, 1.6f, 0.01f), wallBath, null, true, false);
            Box("BathTile_E", new Vector3(5.935f, 0.8f, 1.5f), new Vector3(0.01f, 1.6f, 2.98f), wallBath, null, true, false);

            // Window: white wooden frame, glass, roller-shutter box, sill, radiator underneath
            var pane = Box("Window_Glass", new Vector3(3.2f, 1.5f, 7f), new Vector3(1.8f, 1.3f, 0.02f), glass);
            RainOnGlass(pane.transform.parent, new Vector3(3.2f, 1.5f, 7.016f), new Vector2(1.8f, 1.3f), 0f, true);   // drops running down the outside
            Box("Window_FrameMid", new Vector3(3.2f, 1.5f, 6.98f), new Vector3(0.07f, 1.3f, 0.07f), frameWhite, null, true, false);
            Box("Window_FrameTop", new Vector3(3.2f, 2.12f, 6.98f), new Vector3(1.8f, 0.06f, 0.07f), frameWhite, null, true, false);
            Box("Window_FrameBot", new Vector3(3.2f, 0.88f, 6.98f), new Vector3(1.8f, 0.06f, 0.07f), frameWhite, null, true, false);
            Box("Window_Handle", new Vector3(3.12f, 1.45f, 6.93f), new Vector3(0.02f, 0.12f, 0.03f), PropKit.Chrome, null, false, false);
            Box("Window_Sill", new Vector3(3.2f, 0.84f, 6.88f), new Vector3(1.95f, 0.03f, 0.22f), Mat("SillMarble", new Color(0.7f, 0.68f, 0.64f), 0.2f, 0.6f), null, true);
            Box("Shutter_Box", new Vector3(3.2f, 2.3f, 6.88f), new Vector3(1.95f, 0.3f, 0.22f), frameWhite);
            var shutterPivot = new GameObject("Shutter").transform;
            shutterPivot.SetParent(shell, false); shutterPivot.localPosition = new Vector3(3.2f, 2.15f, 7.08f);
            var slats = Mat("ShutterSlats", new Color(0.5f, 0.52f, 0.5f), 0.4f, 0.3f, 0.3f);
            Box("Slats", new Vector3(0, -0.65f, 0), new Vector3(1.85f, 1.3f, 0.03f), slats, shutterPivot, false, false);
            var shutter = shutterPivot.gameObject.AddComponent<RollerShutter>();
            Set(shutter, "displayName", "roller shutter"); Set(shutter, "panel", shutterPivot);
            var strap = Box("Shutter_Strap", new Vector3(2.15f, 1.35f, 6.95f), new Vector3(0.025f, 1.0f, 0.005f), Mat("StrapGrey", new Color(0.5f, 0.5f, 0.48f)), null, false);
            var strapUse = strap.AddComponent<RedirectInteractable>(); Set(strapUse, "target", shutter);
            PropKit.Radiator(shell, new Vector3(3.2f, 0.08f, 6.86f), 0, 1.4f);

            // Doors
            var frontPanel = Box("FrontDoor", new Vector3(0.8f, DoorH / 2, 0.0f), new Vector3(0.9f, DoorH, 0.06f), doorMat, null, false);
            Prim(PrimitiveType.Cylinder, "Peephole", new Vector3(0.8f, 1.55f, 0.035f), new Vector3(0.03f, 0.01f, 0.03f), PropKit.Chrome, null, new Vector3(90, 0, 0), false);
            Box("DoorHandle", new Vector3(1.12f, 1.0f, 0.06f), new Vector3(0.12f, 0.025f, 0.03f), PropKit.Chrome, null, false, false);
            Box("DoorLock", new Vector3(1.12f, 0.9f, 0.04f), new Vector3(0.04f, 0.07f, 0.01f), PropKit.Chrome, null, false, false);
            Box("SecurityChain", new Vector3(1.05f, 1.45f, 0.04f), new Vector3(0.12f, 0.01f, 0.01f), PropKit.Metal, null, false, false);
            var sd = frontPanel.AddComponent<SceneDoor>();
            Set(sd, "displayName", "front door"); Set(sd, "targetScene", "Village"); Set(sd, "targetSpawn", "HomeEntrance");
            Set(sd, "verb", "Go out"); Set(sd, "lockable", false); Set(sd, "locked", false);
            Set(sd, "requiresBelonging", NightShift.Story.Belongings.Keys);
            Set(sd, "blockedMessage", "You pat your pockets. No keys. You never leave without locking - not since the thing with the door.");
            Set(sd, "leaveMessage", "You lock the door behind you. Twice. You check the handle. Like always.");

            MakeDoor("RoomDoor", new Vector3(0.6f, 0, 3f), 0.85f, doorWhite, 0f, "door", 100f);
            MakeDoor("BathDoor", new Vector3(3.6f, 0, 1.55f), 0.75f, doorWhite, -90f, "bathroom door", -95f);

            PropKit.DoorFrame(shell, new Vector3(0.8f, 0, 0), 0, 0.9f, DoorH, frameWhite);
            PropKit.DoorFrame(shell, new Vector3(1.025f, 0, 3f), 0, 0.85f, DoorH, frameWhite);
            PropKit.DoorFrame(shell, new Vector3(3.6f, 0, 1.925f), 90, 0.75f, DoorH, frameWhite);

            // Skirting boards (main room + hall)
            PropKit.Skirting(shell, new Vector3(0, 0, 3), new Vector3(0, 0, 7), Vector3.right, skirt);
            PropKit.Skirting(shell, new Vector3(6, 0, 3), new Vector3(6, 0, 7), Vector3.left, skirt);
            PropKit.Skirting(shell, new Vector3(0, 0, 7), new Vector3(2.3f, 0, 7), Vector3.back, skirt);
            PropKit.Skirting(shell, new Vector3(4.1f, 0, 7), new Vector3(6, 0, 7), Vector3.back, skirt);
            PropKit.Skirting(shell, new Vector3(1.45f, 0, 3), new Vector3(6, 0, 3), Vector3.forward, skirt);
            PropKit.Skirting(shell, new Vector3(0, 0, 3), new Vector3(0.6f, 0, 3), Vector3.forward, skirt);
            PropKit.Skirting(shell, new Vector3(0, 0, 0.8f), new Vector3(0, 0, 3), Vector3.right, skirt);
            PropKit.Skirting(shell, new Vector3(3.6f, 0, 2.3f), new Vector3(3.6f, 0, 3), Vector3.left, skirt);

            // Sockets
            PropKit.Socket(shell, new Vector3(5.93f, 0.3f, 4.5f), 90);
            PropKit.Socket(shell, new Vector3(0.07f, 0.3f, 4.2f), -90);
            PropKit.Socket(shell, new Vector3(3.9f, 0.3f, 3.07f), 180, 3);
            PropKit.Socket(shell, new Vector3(2.0f, 1.1f, 0.075f), 180);

            Parent = prev;
            BuildLights();
        }

        private static void BuildLights()
        {
            var lights = Group("Lights");
            var tubeMat = Mat("TubeEmissive", new Color(0.9f, 0.95f, 0.85f), 0.05f, 0.5f, 0f, new Color(1.1f, 1.2f, 1.0f));
            var bulbMat = Mat("BulbEmissive", new Color(1f, 0.85f, 0.6f), 0.05f, 0.5f, 0f, new Color(1.4f, 1.0f, 0.55f));
            var shadeMat = MakeTransparent(Mat("GlassShadeFrosted", new Color(0.95f, 0.85f, 0.7f), 0.1f, 0.4f, 0f, new Color(0.5f, 0.38f, 0.22f)), 0.7f);

            // Living room: old frosted glass shade, warm and dim
            Prim(PrimitiveType.Sphere, "Bulb_Main", new Vector3(3, H - 0.42f, 5), Vector3.one * 0.08f, bulbMat, lights, null, false);
            PropKit.CeilingCord(lights, new Vector3(3, H, 5), 0.25f, shadeMat);
            var mainLight = PointLight("Light_Main", new Vector3(3, H - 0.55f, 5), new Color(1f, 0.78f, 0.52f), 1.3f, 7f, lights);

            // Kitchen: fluorescent tube under the cabinets that flickers
            var tube = Box("Tube_Kitchen", new Vector3(2.35f, 1.53f, 0.3f), new Vector3(0.9f, 0.04f, 0.06f), tubeMat, lights, false, false);
            var kitchenLight = PointLight("Light_Kitchen", new Vector3(2.4f, 1.42f, 0.55f), new Color(0.82f, 0.92f, 0.8f), 1.1f, 4.5f, lights);
            var flicker = kitchenLight.gameObject.AddComponent<FlickerLight>();
            var hum = AddAmbient(tube.gameObject, AmbientKind.Hum, 0.07f, 1f, 4f);
            Set(flicker, "buzz", hum.GetComponent<AudioSource>());

            // Hall: bare bulb
            Prim(PrimitiveType.Sphere, "Bulb_Hall", new Vector3(1.4f, H - 0.15f, 1.6f), Vector3.one * 0.09f, bulbMat, lights, null, false);
            Prim(PrimitiveType.Cylinder, "Socket_Hall", new Vector3(1.4f, H - 0.05f, 1.6f), new Vector3(0.05f, 0.05f, 0.05f), PropKit.WhitePlastic, lights, null, false);
            var hallLight = PointLight("Light_Hall", new Vector3(1.4f, H - 0.3f, 1.6f), new Color(1f, 0.78f, 0.5f), 0.8f, 4.5f, lights, LightShadows.Hard);

            // Bathroom: tube over the mirror
            Box("Tube_Bath", new Vector3(4.2f, 1.95f, 2.88f), new Vector3(0.5f, 0.04f, 0.05f), tubeMat, lights, false, false);
            var bathLight = PointLight("Light_Bath", new Vector3(4.6f, 2.0f, 2.3f), new Color(0.8f, 0.95f, 0.85f), 1.0f, 4.5f, lights, LightShadows.Hard);
            var bathFlicker = bathLight.gameObject.AddComponent<FlickerLight>();
            Set(bathFlicker, "calmSeconds", new Vector2(3f, 9f));

            var plate = PropKit.WhitePlastic;
            MakeSwitch("Switch_Main", new Vector3(1.6f, 1.1f, 3f + T * 0.5f + 0.01f), 0, plate, "room light", new[] { mainLight }, null, null);
            MakeSwitch("Switch_Hall", new Vector3(1.4f, 1.1f, T * 0.5f + 0.01f), 0, plate, "hall light", new[] { hallLight }, null, null);
            MakeSwitch("Switch_Kitchen", new Vector3(1.62f, 1.1f, T * 0.5f + 0.01f), 0, plate, "kitchen light", new[] { kitchenLight }, tube.GetComponent<Renderer>(), hum.GetComponent<AudioSource>());
            MakeSwitch("Switch_Bath", new Vector3(3.6f - T * 0.5f - 0.01f, 1.1f, 2.45f), 90, plate, "bathroom light", new[] { bathLight }, null, null);
        }

        // ------------------------------------------------------------------ helpers

        public static void WallX(string name, float z, float x0, float x1, Material m, (float a, float b, float y0, float y1)? gap = null)
        {
            if (gap == null) { Box(name, new Vector3((x0 + x1) / 2, H / 2, z), new Vector3(x1 - x0, H, T), m); return; }
            var g = gap.Value;
            Box(name + "_A", new Vector3((x0 + g.a) / 2, H / 2, z), new Vector3(g.a - x0, H, T), m);
            Box(name + "_B", new Vector3((g.b + x1) / 2, H / 2, z), new Vector3(x1 - g.b, H, T), m);
            Box(name + "_Top", new Vector3((g.a + g.b) / 2, (g.y1 + H) / 2, z), new Vector3(g.b - g.a, H - g.y1, T), m);
            if (g.y0 > 0) Box(name + "_Bottom", new Vector3((g.a + g.b) / 2, g.y0 / 2, z), new Vector3(g.b - g.a, g.y0, T), m);
        }

        public static void WallZ(string name, float x, float z0, float z1, Material m, (float a, float b, float y0, float y1)? gap = null)
        {
            if (gap == null) { Box(name, new Vector3(x, H / 2, (z0 + z1) / 2), new Vector3(T, H, z1 - z0), m); return; }
            var g = gap.Value;
            Box(name + "_A", new Vector3(x, H / 2, (z0 + g.a) / 2), new Vector3(T, H, g.a - z0), m);
            Box(name + "_B", new Vector3(x, H / 2, (g.b + z1) / 2), new Vector3(T, H, z1 - g.b), m);
            Box(name + "_Top", new Vector3(x, (g.y1 + H) / 2, (g.a + g.b) / 2), new Vector3(T, H - g.y1, g.b - g.a), m);
            if (g.y0 > 0) Box(name + "_Bottom", new Vector3(x, g.y0 / 2, (g.a + g.b) / 2), new Vector3(T, g.y0, g.b - g.a), m);
        }

        private static Door MakeDoor(string name, Vector3 hinge, float width, Material m, float yaw, string label, float openAngle)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(Parent, false);
            pivot.transform.localPosition = hinge;
            pivot.transform.localEulerAngles = new Vector3(0, yaw, 0);
            Box("Panel", new Vector3(width / 2, DoorH / 2, 0), new Vector3(width - 0.02f, DoorH - 0.02f, 0.04f), m, pivot.transform, false);
            Box("Handle_A", new Vector3(width - 0.1f, 1.0f, 0.04f), new Vector3(0.12f, 0.02f, 0.025f), PropKit.Chrome, pivot.transform, false, false);
            Box("Handle_B", new Vector3(width - 0.1f, 1.0f, -0.04f), new Vector3(0.12f, 0.02f, 0.025f), PropKit.Chrome, pivot.transform, false, false);
            var d = pivot.AddComponent<Door>();
            Set(d, "displayName", label);
            Set(d, "lockable", false);
            Set(d, "locked", false);
            Set(d, "openAngle", openAngle);
            Set(d, "creak", true);
            return d;
        }

        private static LightSwitch MakeSwitch(string name, Vector3 pos, float yaw, Material plate, string label, Light[] lights, Renderer emissive, AudioSource hum)
        {
            var go = Box(name, pos, new Vector3(0.08f, 0.08f, 0.015f), plate, null, false);
            go.transform.localEulerAngles = new Vector3(0, yaw, 0);
            Box("Rocker", new Vector3(0, 0, -0.6f), new Vector3(0.5f, 0.5f, 0.5f), plate, go.transform, false, false);
            var s = go.AddComponent<LightSwitch>();
            Set(s, "displayName", label);
            Set(s, "lights", lights);
            if (emissive) Set(s, "emissiveRenderers", new Object[] { emissive });
            if (hum) Set(s, "humSource", hum);
            return s;
        }

        public static AmbientLoop AddAmbient(GameObject go, AmbientKind kind, float volume, float spatial, float maxDist)
        {
            if (!go.GetComponent<AudioSource>()) go.AddComponent<AudioSource>();
            var a = go.AddComponent<AmbientLoop>();
            a.kind = kind; a.volume = volume; a.spatialBlend = spatial; a.maxDistance = maxDist;
            return a;
        }

        // ------------------------------------------------------------------ view out of the window

        private static void BuildWindowView()
        {
            var outside = Group("WindowView");
            var prev = Parent; Parent = outside;

            // Neighbouring chalet: white plaster ground floor, dark timber upper floor, wooden balcony with flower boxes
            var plaster = Mat("PlasterWhite", new Color(0.75f, 0.74f, 0.7f), 0.35f, 0.1f, 0.7f);
            var timber = Mat("TimberDark", new Color(0.3f, 0.2f, 0.13f), 0.35f, 0.15f, 0.4f);
            var shutterGreen = Mat("ShutterGreen", new Color(0.18f, 0.32f, 0.2f), 0.35f, 0.2f, 0.3f);
            var roof = Mat("RoofTilesRed", new Color(0.35f, 0.16f, 0.12f), 0.4f, 0.2f, 0.4f);
            Box("Chalet_Ground", new Vector3(-2f, -1.5f, 16), new Vector3(10, 6, 7), plaster);
            Box("Chalet_Upper", new Vector3(-2f, 3.0f, 16), new Vector3(10, 3, 7), timber);
            var r1 = Box("Chalet_Roof_A", new Vector3(-2f, 5.6f, 14.1f), new Vector3(11.5f, 0.2f, 4.6f), roof); r1.transform.localEulerAngles = new Vector3(-28, 0, 0);
            var r2 = Box("Chalet_Roof_B", new Vector3(-2f, 5.6f, 17.9f), new Vector3(11.5f, 0.2f, 4.6f), roof); r2.transform.localEulerAngles = new Vector3(28, 0, 0);
            Box("Balcony", new Vector3(-2f, 1.6f, 12.2f), new Vector3(9, 0.12f, 1.2f), timber);
            for (int i = 0; i < 24; i++) Box("Baluster", new Vector3(-6.3f + i * 0.37f, 2.1f, 11.65f), new Vector3(0.12f, 0.9f, 0.04f), timber, null, true, false);
            var geranium = Mat("GeraniumRed", new Color(0.55f, 0.08f, 0.08f), 0.3f, 0.2f);
            for (int i = 0; i < 4; i++)
            {
                Box("FlowerBox", new Vector3(-5.5f + i * 2.3f, 2.65f, 11.6f), new Vector3(1.0f, 0.2f, 0.25f), timber, null, true, false);
                Box("Geraniums", new Vector3(-5.5f + i * 2.3f, 2.82f, 11.6f), new Vector3(0.95f, 0.18f, 0.28f), geranium, null, true, false);
            }
            var lit = Mat("WindowLitWarm", new Color(0.9f, 0.7f, 0.4f), 0.2f, 0.1f, 0f, new Color(0.9f, 0.6f, 0.3f));
            var dark = Mat("WindowDark", new Color(0.05f, 0.06f, 0.07f), 0.1f, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                float x = -5.5f + i * 2.3f;
                Box("Win_Lower", new Vector3(x, -0.6f, 12.48f), new Vector3(0.9f, 1.2f, 0.05f), i == 2 ? lit : dark, null, true, false);
                Box("Shutter_L", new Vector3(x - 0.7f, -0.6f, 12.46f), new Vector3(0.45f, 1.25f, 0.05f), shutterGreen, null, true, false);
                Box("Shutter_R", new Vector3(x + 0.7f, -0.6f, 12.46f), new Vector3(0.45f, 1.25f, 0.05f), shutterGreen, null, true, false);
                Box("Win_Upper", new Vector3(x, 3.1f, 12.48f), new Vector3(0.9f, 1.1f, 0.05f), dark, null, true, false);
            }

            // The lake beyond: black water, distant lights on the far shore, mountain silhouettes
            var water = Mat("LakeNight", new Color(0.02f, 0.03f, 0.04f), 0.1f, 0.95f);
            Box("Lake", new Vector3(10, -9f, 120), new Vector3(400, 0.1f, 200), water, null, true, false);
            var shoreLight = Mat("ShoreLight", new Color(1f, 0.75f, 0.45f), 0.0f, 0.2f, 0f, new Color(1.6f, 1.1f, 0.6f));
            var rnd = new System.Random(9);
            for (int i = 0; i < 40; i++)
                Prim(PrimitiveType.Sphere, "FarLight", new Vector3(-120 + (float)rnd.NextDouble() * 260, -8f + (float)rnd.NextDouble() * 6f, 215 + (float)rnd.NextDouble() * 10), Vector3.one * 0.6f, shoreLight, null, null, false);
            var mountain = Mat("MountainSilhouette", new Color(0.03f, 0.035f, 0.045f), 0.2f, 0.05f);
            for (int i = 0; i < 6; i++)
            {
                var m = Box("Mountain", new Vector3(-150 + i * 60, 10, 300 + (i % 2) * 30), new Vector3(120, 120, 10), mountain, null, true, false);
                m.transform.localEulerAngles = new Vector3(0, 0, 45 + (i % 3) * 5);
            }

            // Streetlight below + rain
            var spot = new GameObject("Streetlight_Spill").AddComponent<Light>();
            spot.transform.SetParent(outside, false);
            spot.transform.localPosition = new Vector3(4.5f, -1.0f, 9.5f);
            spot.transform.LookAt(new Vector3(3f, 2.2f, 4.5f));
            spot.type = LightType.Spot; spot.spotAngle = 40; spot.range = 14; spot.intensity = 1.4f;
            spot.color = new Color(1f, 0.62f, 0.3f); spot.shadows = LightShadows.Soft;

            RainSystem(outside, new Vector3(3, 6, 9.4f), new Vector3(14, 4, 0.1f), 900);   // starts 0.4 m out from the wall: nothing may fall into the joint between wall and ceiling
            var rainAudio = new GameObject("RainAudio");
            rainAudio.transform.SetParent(outside, false);
            rainAudio.transform.localPosition = new Vector3(3.2f, 1.5f, 7.6f);
            AddAmbient(rainAudio, AmbientKind.Rain, 0.45f, 0.6f, 14f);

            Parent = prev;
        }

        public static ParticleSystem RainSystem(Transform parent, Vector3 pos, Vector3 boxScale, float rate)
        {
            var rainGo = new GameObject("Rain");
            rainGo.transform.SetParent(parent, false);
            rainGo.transform.localPosition = pos;
            rainGo.transform.localEulerAngles = new Vector3(90, 0, 0);
            var ps = rainGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.4f; main.startSpeed = 9f; main.startSize = 0.025f; main.maxParticles = 4000;
            main.startColor = new Color(0.6f, 0.65f, 0.7f, 0.35f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = boxScale; // rotated: local Y = world depth
            var pr = rainGo.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch; pr.lengthScale = 6f; pr.velocityScale = 0.02f;
            pr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
            MakeRainSolid(ps, 0.3f);
            return ps;
        }

        /// <summary>
        /// Drops collide with the world and die where they land: on roofs, canopies, cars, the ground. That is what keeps
        /// every roofed place dry - no per-building switch. Where a drop lands, a small splash is thrown up.
        /// </summary>
        public static void MakeRainSolid(ParticleSystem ps, float splashChance)
        {
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.High;       // exact rays: the cheaper voxel cache leaks through thin roofs
            col.collidesWith = NightShift.Weather.Shelter.SolidMask;
            col.bounce = 0f; col.dampen = 1f; col.lifetimeLoss = 1f;
            col.radiusScale = 0.5f;
            col.enableDynamicColliders = true;                        // sliding doors, cars
            col.maxCollisionShapes = 256;
            col.sendCollisionMessages = false;
            if (splashChance <= 0f) return;

            var go = new GameObject("RainSplash");
            go.transform.SetParent(ps.transform, false);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // the hemisphere opens along local +z: point it at the sky
            var sp = go.AddComponent<ParticleSystem>();
            var main = sp.main;
            main.loop = false;      // (not playOnAwake = false: that flag is shared by the whole hierarchy and would stop the rain itself)
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            main.startColor = new Color(0.75f, 0.8f, 0.85f, 0.32f);
            main.gravityModifier = 1.2f; main.maxParticles = 2500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = sp.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 2, 3) });
            var sh = sp.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.02f;

            var spr = go.GetComponent<ParticleSystemRenderer>();
            spr.renderMode = ParticleSystemRenderMode.Stretch; spr.lengthScale = 2f; spr.velocityScale = 0.03f;
            spr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
            spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var sub = ps.subEmitters; sub.enabled = true;
            sub.AddSubEmitter(sp, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, splashChance);
        }

        /// <summary>
        /// Rain on a window: a thin film just outside the pane with drops running down it (RainGlass.shader), seen from
        /// both sides. 'always' is for scenes whose rain is fixed (no weather component to say how hard it rains).
        /// </summary>
        public static GameObject RainOnGlass(Transform parent, Vector3 localPos, Vector2 size, float yaw = 0f, bool always = false)
        {
            string path = $"Assets/_Project/Art/Materials/M_RainOnGlass{(always ? "Always" : "")}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("NightShift/RainGlass");
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetFloat("_MinRain", always ? 1f : 0f);
            EditorUtility.SetDirty(mat);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "RainOnGlass";
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return q;
        }

        /// <summary>Water running off the edge of a roof: a line of drips along an edge from a to b (local to parent).</summary>
        public static ParticleSystem RoofRunoff(Transform parent, Vector3 a, Vector3 b, float dripsPerMetre = 5f)
        {
            var go = new GameObject("RoofRunoff");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, (b - a).normalized);   // the edge shape lies along local x
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.6f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
            main.startColor = new Color(0.7f, 0.75f, 0.8f, 0.4f);
            main.gravityModifier = 1f; main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            float len = Vector3.Distance(a, b);
            var em = ps.emission; em.rateOverTime = len * dripsPerMetre;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.SingleSidedEdge; sh.radius = len * 0.5f;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch; pr.lengthScale = 3f; pr.velocityScale = 0.04f;
            pr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MakeRainSolid(ps, 0.6f);
            return ps;
        }

        // ------------------------------------------------------------------ player + managers

        public static GameObject BuildPlayerAndManagers(Vector3? position = null, float yaw = 160f, float farClip = 80f)
        {
            var player = new GameObject("Player");
            player.transform.position = position ?? new Vector3(2.0f, 0.05f, 5.4f);
            player.transform.eulerAngles = new Vector3(0, yaw, 0);
            player.tag = "Player";
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.875f, 0); cc.stepOffset = 0.35f; cc.skinWidth = 0.03f; cc.slopeLimit = 50f;

            var camRoot = new GameObject("CameraRoot").transform;
            camRoot.SetParent(player.transform, false);
            camRoot.localPosition = new Vector3(0, 1.63f, 0);
            var camGo = new GameObject("PlayerCamera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camRoot, false);
            var cam = camGo.GetComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = farClip; cam.fieldOfView = 68f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.025f, 0.03f);
            cam.allowHDR = true; cam.useOcclusionCulling = true;
            AddScreenFX(camGo, position != null);

            var fpc = player.AddComponent<FirstPersonController>();
            Set(fpc, "cameraRoot", camRoot);
            Set(fpc, "playerCamera", cam);
            var pi = player.AddComponent<PlayerInteractor>();
            Set(pi, "cam", cam);
            player.AddComponent<NightShift.Horror.Fear>();
            AddAmbient(camGo, AmbientKind.Drone, 0.05f, 0f, 10f);

            var managers = new GameObject("[Managers]");
            managers.AddComponent<GameClock>();
            managers.AddComponent<PlayerNeeds>();
            managers.AddComponent<GameBootstrap>();
            managers.AddComponent<NightShift.Horror.HorrorDirector>();
            managers.AddComponent<NightShift.Phone.MessageDirector>();
            if (position == null) managers.AddComponent<NightShift.Story.ApartmentRoutine>();   // apartment scene only
            managers.AddComponent<NightShift.Story.StoryFlow>();
            if (position == null) managers.AddComponent<NightShift.Story.OpeningSequence>();
            else
            {
                managers.AddComponent<NightShift.Story.ShopStoryDirector>();
                managers.AddComponent<NightShift.Story.EndingDirector>();
            }
            var ui = new GameObject("[UI]");
            ui.AddComponent<HUD>();
            ui.AddComponent<PauseMenu>();
            ui.AddComponent<NightShift.Phone.PhoneUI>();
            // (no JournalUI: the focused version has no quest journal; discoveries are tracked silently)
            ui.AddComponent<DialogueUI>();
            ui.AddComponent<ChapterCard>();
            ui.AddComponent<ControlHints>();

            // Arrival point when coming back in from the village.
            if (position == null)
            {
                var sp = new GameObject("Spawn_FromVillage").AddComponent<SpawnPoint>();
                sp.id = "FromVillage";
                sp.transform.position = new Vector3(0.8f, 0.02f, 0.9f);
                sp.transform.eulerAngles = new Vector3(0, 10, 0);
                // where you wake up every evening (the shift ends with a fade home to here)
                var wake = new GameObject("Spawn_Wake").AddComponent<SpawnPoint>();
                wake.id = "Wake";
                wake.transform.position = new Vector3(1.5f, 0.05f, 5.6f);
                wake.transform.eulerAngles = new Vector3(0, 120, 0);
            }
            return player;
        }

        public const string ScreenFXShaderPath = "Assets/_Project/Art/Shaders/ScreenFX.shader";

        public static ScreenFX AddScreenFX(GameObject camGo, bool village = false)
        {
            RenderingSetup.SetupCamera(camGo.GetComponent<Camera>(), village);
            var fx = camGo.AddComponent<ScreenFX>();
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(ScreenFXShaderPath);
            if (sh == null) Debug.LogWarning("[Night Shift] ScreenFX shader missing at " + ScreenFXShaderPath);
            Set(fx, "shader", sh);
            return fx;
        }

        public static void AddToBuildSettings(string path, int index)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(Mathf.Min(index, scenes.Count), new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
