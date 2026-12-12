using NightShift.Apartment;
using NightShift.Audio;
using NightShift.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Title screen scene: a wet street corner on Luzernerstrasse at night. One street lamp, a bus stop
    /// ("Merlischachen, Dorf"), a chalet with one lit window, the green Rigiblick pylon far down the road, rain.
    /// Menu: Night Shift > Build Main Menu Scene.
    /// </summary>
    public static class MainMenuBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        [MenuItem("Night Shift/Build Main Menu Scene")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ResetCache();
            PropKit.Seed(7);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Parent = Group("MenuStreet", null);

            ApartmentBuilder.ConfigureRenderSettings();
            RenderSettings.fogDensity = 0.03f;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.032f);
            RenderSettings.ambientSkyColor = new Color(0.035f, 0.045f, 0.06f);

            var asphalt = Mat("MenuAsphaltWet", new Color(0.07f, 0.07f, 0.075f), 0.5f, 0.78f, 0.6f);
            var puddle = Mat("MenuPuddle", new Color(0.02f, 0.022f, 0.025f), 0.05f, 0.97f);
            var curbM = Mat("MenuCurb", new Color(0.4f, 0.4f, 0.38f), 0.5f, 0.35f, 0.5f);
            var walk = Mat("MenuSidewalk", new Color(0.2f, 0.2f, 0.2f), 0.5f, 0.6f, 0.5f);
            var grass = Mat("MenuGrassNight", new Color(0.05f, 0.08f, 0.04f), 0.4f, 0.2f, 0.4f);
            var white = Mat("MenuLine", new Color(0.75f, 0.75f, 0.72f), 0.4f, 0.6f);
            var pole = Mat("LampPoleGrey", new Color(0.38f, 0.4f, 0.4f), 0.35f, 0.45f, 0.3f);
            var ledHead = Mat("MenuLampHead", new Color(1f, 0.85f, 0.6f), 0.05f, 0.5f, 0f, new Color(2.2f, 1.7f, 1.1f));

            // road, sidewalks, curbs, field
            Box("Road", new Vector3(0, -0.05f, 3.5f), new Vector3(140, 0.1f, 7), asphalt);
            for (float x = -66; x < 66; x += 6) Box("Dash", new Vector3(x, 0.003f, 3.5f), new Vector3(3, 0.006f, 0.12f), white, null, true, false);
            Box("SidewalkFar", new Vector3(0, 0.06f, 8.25f), new Vector3(140, 0.12f, 2.5f), walk);
            Box("SidewalkNear", new Vector3(0, 0.06f, -1.5f), new Vector3(140, 0.12f, 3f), walk);
            Box("CurbFar", new Vector3(0, 0.07f, 7.05f), new Vector3(140, 0.14f, 0.15f), curbM);
            Box("CurbNear", new Vector3(0, 0.07f, -0.05f), new Vector3(140, 0.14f, 0.15f), curbM);
            Box("Field", new Vector3(0, -0.02f, 40f), new Vector3(160, 0.1f, 60), grass);
            Box("FieldNear", new Vector3(0, -0.02f, -20f), new Vector3(160, 0.1f, 34), grass);
            var rnd = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector3((float)rnd.NextDouble() * 30f - 15f, 0.004f, 0.8f + (float)rnd.NextDouble() * 5.4f);
                Prim(PrimitiveType.Cylinder, "Puddle", p, new Vector3(0.8f + (float)rnd.NextDouble() * 2.2f, 0.002f, 0.5f + (float)rnd.NextDouble() * 1.2f), puddle, null, new Vector3(0, (float)rnd.NextDouble() * 180f, 0), false);
            }
            // wooden fence along the field
            var wood = Mat("MenuFenceWood", new Color(0.25f, 0.18f, 0.12f), 0.45f, 0.2f, 0.4f);
            for (float x = -40; x <= 40; x += 2.4f) Box("FencePost", new Vector3(x, 0.55f, 9.7f), new Vector3(0.1f, 1.1f, 0.1f), wood);
            Box("FenceRail", new Vector3(0, 0.95f, 9.7f), new Vector3(80, 0.08f, 0.05f), wood, null, true, false);
            Box("FenceRail2", new Vector3(0, 0.5f, 9.7f), new Vector3(80, 0.08f, 0.05f), wood, null, true, false);

            // the street lamp
            var lampRoot = Group("StreetLamp");
            Prim(PrimitiveType.Cylinder, "Pole", new Vector3(-1.5f, 3.1f, 8.4f), new Vector3(0.14f, 3.1f, 0.14f), pole, lampRoot);
            Box("Arm", new Vector3(-1.5f, 6.1f, 7.7f), new Vector3(0.08f, 0.08f, 1.4f), pole, lampRoot, true, false);
            var head = Box("Head", new Vector3(-1.5f, 6.05f, 7.05f), new Vector3(0.35f, 0.08f, 0.6f), ledHead, lampRoot, true, false);
            var lamp = PointLight("LampLight", new Vector3(-1.5f, 5.7f, 7.05f), new Color(1f, 0.82f, 0.6f), 2.6f, 19f, lampRoot, LightShadows.Soft);
            lamp.gameObject.AddComponent<FlickerLight>().Instability = 0.5f;
            ApartmentBuilder.AddAmbient(lamp.gameObject, AmbientKind.Hum, 0.08f, 1f, 9f);
            // far lamps
            foreach (var x in new[] { -34f, 32f })
            {
                Prim(PrimitiveType.Cylinder, "PoleFar", new Vector3(x, 3.1f, 8.4f), new Vector3(0.14f, 3.1f, 0.14f), pole);
                Box("HeadFar", new Vector3(x, 6.05f, 7.05f), new Vector3(0.35f, 0.08f, 0.6f), ledHead, null, true, false);
                PointLight("LampFar", new Vector3(x, 5.7f, 7.05f), new Color(1f, 0.8f, 0.55f), 1.6f, 15f, null, LightShadows.None);
            }

            // bus stop "Merlischachen, Dorf" with a bench
            var yellow = Mat("BusStopYellow", new Color(0.95f, 0.8f, 0.1f), 0.2f, 0.4f);
            Prim(PrimitiveType.Cylinder, "BusStopPole", new Vector3(4.6f, 1.35f, 8.6f), new Vector3(0.06f, 1.35f, 0.06f), pole);
            Box("BusStopSign", new Vector3(4.6f, 2.45f, 8.55f), new Vector3(0.62f, 0.42f, 0.03f), yellow, null, true, false);
            Village.VillageBuilder.AddText(Parent, "Merlischachen\nDorf", new Vector3(4.6f, 2.42f, 8.53f), Quaternion.identity, 0.085f, new Color(0.08f, 0.08f, 0.06f));
            Box("Timetable", new Vector3(4.6f, 1.6f, 8.57f), new Vector3(0.3f, 0.4f, 0.02f), Mat("TimetablePaper", new Color(0.85f, 0.85f, 0.8f), 0.3f, 0.2f), null, true, false);
            var bench = Mat("BenchWood", new Color(0.42f, 0.3f, 0.2f), 0.35f, 0.3f, 0.4f);
            Box("BenchSeat", new Vector3(6.4f, 0.55f, 8.9f), new Vector3(1.8f, 0.06f, 0.45f), bench);
            Box("BenchBack", new Vector3(6.4f, 0.85f, 9.12f), new Vector3(1.8f, 0.4f, 0.05f), bench, null, true, false);
            foreach (var bx in new[] { 5.6f, 7.2f }) Box("BenchLeg", new Vector3(bx, 0.3f, 8.9f), new Vector3(0.06f, 0.5f, 0.4f), pole);

            // chalet across the field, one window lit
            var plaster = Mat("PlasterWhite", new Color(0.62f, 0.61f, 0.58f), 0.35f, 0.1f, 0.7f);
            var timber = Mat("TimberDark", new Color(0.24f, 0.16f, 0.1f), 0.35f, 0.15f, 0.4f);
            var roof = Mat("RoofTiles", new Color(0.18f, 0.1f, 0.08f), 0.4f, 0.2f, 0.4f);
            Box("ChaletGround", new Vector3(13.5f, 1.6f, 31f), new Vector3(11f, 3.2f, 8f), plaster);
            Box("ChaletUpper", new Vector3(13.5f, 4.6f, 31f), new Vector3(11f, 2.8f, 8f), timber);
            var r1 = Box("RoofL", new Vector3(10.8f, 7.0f, 31f), new Vector3(6.6f, 0.25f, 9.2f), roof); r1.transform.eulerAngles = new Vector3(0, 0, 32f);
            var r2 = Box("RoofR", new Vector3(16.2f, 7.0f, 31f), new Vector3(6.6f, 0.25f, 9.2f), roof); r2.transform.eulerAngles = new Vector3(0, 0, -32f);
            var dark = Mat("WindowDark", new Color(0.03f, 0.035f, 0.04f), 0.1f, 0.9f);
            var lit = Mat("WindowLitWarm", new Color(0.9f, 0.7f, 0.4f), 0.1f, 0.5f, 0f, new Color(1.4f, 0.9f, 0.45f));
            for (int i = 0; i < 4; i++)
            {
                Box("Window", new Vector3(9.7f + i * 2.5f, 1.7f, 26.98f), new Vector3(1.0f, 1.2f, 0.05f), dark, null, true, false);
                Box("Window", new Vector3(9.7f + i * 2.5f, 4.6f, 26.98f), new Vector3(1.0f, 1.1f, 0.05f), i == 2 ? lit : dark, null, true, false);
            }
            PointLight("WindowSpill", new Vector3(14.7f, 4.6f, 26.3f), new Color(1f, 0.75f, 0.45f), 0.6f, 5f, null, LightShadows.None);

            // the Rigiblick pylon far down the road (the green glow you walk toward every night)
            var green = Mat("RigiblickGreen", new Color(0.08f, 0.35f, 0.22f), 0.2f, 0.5f, 0f, new Color(0.05f, 0.45f, 0.22f));
            Box("Pylon", new Vector3(4f, 3.5f, 23f), new Vector3(1.6f, 7f, 0.4f), green);
            Village.VillageBuilder.AddText(Parent, "RIGIBLICK", new Vector3(4f, 6.4f, 22.78f), Quaternion.identity, 0.32f, Color.white);
            Village.VillageBuilder.AddText(Parent, "24h", new Vector3(4f, 5.6f, 22.78f), Quaternion.identity, 0.4f, Color.white);
            PointLight("PylonGlow", new Vector3(4f, 4f, 22f), new Color(0.3f, 1f, 0.55f), 0.8f, 7f, null, LightShadows.None);

            // rain + sound
            var fx = Group("Weather");
            ApartmentBuilder.RainSystem(fx, new Vector3(0, 12f, 4f), new Vector3(36f, 18f, 1f), 3500f);
            var rainSnd = new GameObject("RainSound"); rainSnd.transform.SetParent(fx, false);
            ApartmentBuilder.AddAmbient(rainSnd, AmbientKind.Rain, 0.55f, 0f, 10f);
            var drone = new GameObject("Drone"); drone.transform.SetParent(fx, false);
            ApartmentBuilder.AddAmbient(drone, AmbientKind.Drone, 0.07f, 0f, 10f);

            // where she stands, at the edge of the lamp's light, facing the street
            var ghost = new GameObject("GhostPoint").transform; ghost.SetParent(Parent, false);
            ghost.position = new Vector3(-5.4f, 0.12f, 8.7f); ghost.rotation = Quaternion.Euler(0, 180f, 0);

            // camera on the near sidewalk
            var camGo = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(3.2f, 1.62f, -4.2f);
            camGo.transform.rotation = Quaternion.LookRotation(new Vector3(-2.0f, 2.0f, 8.0f) - camGo.transform.position);
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 52f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 220f; cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.015f, 0.02f, 0.028f);
            ApartmentBuilder.AddScreenFX(camGo);

            var menu = new GameObject("[Menu]");
            menu.AddComponent<MainMenu>();
            var amb = menu.AddComponent<MenuAmbience>();
            Set(amb, "cam", camGo.transform); Set(amb, "lamp", lamp); Set(amb, "lampHead", head.GetComponent<Renderer>()); Set(amb, "ghostPoint", ghost);

            MakeStaticRecursive(Parent);
            EditorSceneManager.SaveScene(scene, ScenePath);
            ApartmentBuilder.AddToBuildSettings(ScenePath, 0);
            AssetDatabase.SaveAssets();
            Debug.Log("[Night Shift] Main menu scene built: " + ScenePath);
        }
    }
}
