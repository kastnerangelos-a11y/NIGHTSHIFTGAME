using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Builds Merlischachen (Küssnacht am Rigi, SZ) from real OpenStreetMap data and EU-DEM terrain:
    /// every road, footpath, the railway and all building footprints at their real positions.
    /// Menu: Night Shift > Build Village (Merlischachen).
    /// </summary>
    public static partial class VillageBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string ModelDir = "Assets/_Project/Art/Models/Village";

        private static OsmMap map;
        private static Terrain terrain;
        private static Transform root;
        private static System.Random rnd;
        private static readonly List<(Vector2 a, Vector2 b, string kind)> roadSegments = new List<(Vector2, Vector2, string)>();

        public static float LakeY => OsmMap.LakeLevel - OsmMap.BaseElevation;

        [MenuItem("Night Shift/Build Village (Merlischachen)")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ResetCache(); FacadeTextures.ResetCache(); roadSegments.Clear(); filletScale = 1f; vehicularDegree = null; rawVehicular = null; gasSiteFound = false; buildingCentresCache = null; bakedRoute = null; homeDoorXZ = null; roundRoadCorners = true; railLines = null;
            rnd = new System.Random(6402); // postcode of Merlischachen
            PropKit.Seed(6402);
            EnsureFolder(ModelDir);
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 8);

            map = OsmMap.Load();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = new GameObject("Merlischachen").transform;
            Parent = root;

            ConfigureRenderSettings();
            BuildTerrain();
            BuildLakeAndHorizon();
            BuildSpace();                // road surface model + building footprints (placement rules)
            CollectRoadSegments();
            FlattenGasSite();            // level the forecourt first ...
            BuildRoadNet();              // (again: the station driveway opening in the sidewalk is known now)
            SolveRoadProfiles();         // ... one smooth height profile per road, tied together at junctions ...
            ConformTerrainToRoads();     // ... shape the ground to the road height field ...
            BuildRoads();                // ... and build the road surface from the same field
            SettleTerrainUnderRoads();   // last word: no terrain vertex may stick up through a finished road surface
            BuildRailway();
            SwissBuildings.InitMaterials();
            SwissBuildings.Windows.Clear();
            var home = BuildBuildings();
            if (home != null) homeDoorXZ = new Vector2(home.doorPos.x, home.doorPos.z);
            BuildStreetLamps();
            BuildPointFeatures();
            BuildSigns();
            BuildTrees();
            BuildGrassDetails();
            BuildGasStation();
            BakePhoneMap(home);          // also computes the walking route used below
            BuildRouteDetails(home);
            BuildNeighbourhoodLife(home);
            BuildGardenEdges();          // hedges, fences and low walls along the house fronts
            BuildPlayerWeatherAudio(home);
            // validate the generated world and repair what the rules catch (objects on roads, floating, overlaps ...)
            var check = ValidateWorld(true, "build");
            Debug.Log("[Night Shift] " + check);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ApartmentBuilder.AddToBuildSettings(ScenePath, 2);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Night Shift] Village built: {map.Ways.Count} ways, {map.TaggedNodes.Count} tagged nodes -> {ScenePath}");
            RebakeNavMesh();             // last: from the saved scene, so every collider is what the game will load
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static void ConfigureRenderSettings()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.11f, 0.12f, 0.15f);
            RenderSettings.ambientEquatorColor = new Color(0.075f, 0.08f, 0.09f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.03f);
            // Overcast sky glow: town lights of Küssnacht/Luzern reflecting off low clouds. Enough to read silhouettes.
            var glow = new GameObject("SkyGlow").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.type = LightType.Directional;
            glow.color = new Color(0.55f, 0.6f, 0.75f);
            glow.intensity = 0.16f;
            glow.shadows = LightShadows.None;
            glow.transform.rotation = Quaternion.Euler(55f, 150f, 0f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.05f, 0.06f);
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = RenderingSetup.NightReflection();
            RenderSettings.reflectionIntensity = 1f;
        }

        /// <summary>World Y of the ground at XZ (terrain surface).</summary>
        public static float GroundY(Vector2 xz) => terrain.SampleHeight(new Vector3(xz.x, 0, xz.y)) + terrain.transform.position.y;
        public static Vector3 Ground(Vector2 xz, float lift = 0f) => new Vector3(xz.x, GroundY(xz) + lift, xz.y);
        public static Vector3 GroundNormal(Vector2 xz)
        {
            var d = terrain.terrainData; var o = terrain.transform.position;
            return d.GetInterpolatedNormal(Mathf.Clamp01((xz.x - o.x) / d.size.x), Mathf.Clamp01((xz.y - o.z) / d.size.z));
        }

        // ------------------------------------------------------------------ terrain

        private static void BuildTerrain()
        {
            var r = map.DemRect;
            const int res = 1025;                // 1.7 m grid: fine enough for flat road beds on the hillside
            const float heightRange = 240f;
            var data = new TerrainData { heightmapResolution = res };
            data.size = new Vector3(r.width, heightRange, r.height);
            var h = new float[res, res];
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                var xz = new Vector2(r.xMin + r.width * x / (res - 1), r.yMin + r.height * z / (res - 1));
                float e = map.ElevationAt(xz);
                if (e < OsmMap.LakeLevel + 0.35f) e = OsmMap.LakeLevel - 5f;          // lake bed below the water plane
                h[z, x] = Mathf.Clamp01((e - OsmMap.BaseElevation) / heightRange);
            }
            data.SetHeights(0, 0, h);

            // Layers: wet grass, darker meadow, lakeshore gravel
            var grass = Layer("Grass", "Grass", new Color(1f, 1f, 1f), 2.5f);
            var meadow = Layer("Meadow", "Grass", new Color(0.78f, 0.8f, 0.7f), 3.5f);
            var gravel = Layer("ShoreGravel", "Gravel", new Color(0.9f, 0.9f, 0.9f), 1.5f);
            data.terrainLayers = new[] { grass, meadow, gravel };
            data.alphamapResolution = 256;
            var alpha = new float[256, 256, 3];
            for (int z = 0; z < 256; z++)
            for (int x = 0; x < 256; x++)
            {
                float hz = data.GetInterpolatedHeight(x / 255f, z / 255f) + OsmMap.BaseElevation;
                float shore = Mathf.Clamp01(1f - (hz - OsmMap.LakeLevel - 0.3f) / 2.5f);
                float n = Mathf.PerlinNoise(x * 0.07f, z * 0.07f);
                float m = Mathf.Clamp01((n - 0.4f) * 2.5f) * (1 - shore);
                alpha[z, x, 0] = (1 - shore) * (1 - m);
                alpha[z, x, 1] = m;
                alpha[z, x, 2] = shore;
            }
            data.SetAlphamaps(0, 0, alpha);
            AssetDatabase.CreateAsset(data, ModelDir + "/VillageTerrain.asset");

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(r.xMin, 0, r.yMin);
            terrain = go.GetComponent<Terrain>();
            terrain.heightmapPixelError = 1;   // tight LOD: distant ground must not rise through the road meshes
            terrain.basemapDistance = 300;
            terrain.treeDistance = 420;   // beyond this the fog has swallowed them anyway
            terrain.treeBillboardDistance = 2000; // no billboards: our generated trees use Standard materials, which bake to white billboards
            terrain.drawInstanced = true;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
        }

        private static TerrainLayer Layer(string name, string surface, Color tint, float tile)
        {
            string path = $"{ModelDir}/TL_{name}.terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
            var (albedo, normal) = PBRKit.Textures(surface);
            l.diffuseTexture = albedo;
            l.normalMapTexture = normal;
            l.normalScale = 0.8f;
            l.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f);
            l.diffuseRemapMin = Vector4.zero;
            l.tileSize = new Vector2(tile, tile);
            l.smoothness = 0.3f; // wet
            l.metallic = 0f;
            EditorUtility.SetDirty(l);
            return l;
        }

        // ------------------------------------------------------------------ lake + horizon

        private static void BuildLakeAndHorizon()
        {
            var water = Mat("LakeNightWater", new Color(0.02f, 0.03f, 0.04f), 0.08f, 0.93f);
            var lake = Prim(PrimitiveType.Plane, "Vierwaldstaettersee", new Vector3(0, LakeY, 0), new Vector3(400, 1, 400), water, root, null, false);
            GameObjectUtility.SetStaticEditorFlags(lake, StaticEditorFlags.BatchingStatic);
            // invisible wall so the player can't walk into the lake
            var shoreBlock = new GameObject("LakeBlocker").AddComponent<BoxCollider>();
            shoreBlock.transform.SetParent(root, false);
            shoreBlock.center = new Vector3(0, LakeY - 1.1f, 0); shoreBlock.size = new Vector3(4000, 0.2f, 4000);

            // Mountain ring: azimuth-based profile with Rigi (ESE), Pilatus (SW), Bürgenstock (S) at their real bearings.
            var shader = Shader.Find("NightShift/Silhouette");
            var silMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_MountainSilhouette.mat");
            if (silMat == null) { silMat = new Material(shader); AssetDatabase.CreateAsset(silMat, MatDir + "/M_MountainSilhouette.mat"); }
            silMat.shader = shader; silMat.SetColor("_Color", new Color(0.022f, 0.026f, 0.034f));

            const float R = 1450f; const int segs = 360;
            float Bump(float az, float center, float width, float deg) { float d = Mathf.DeltaAngle(az, center); return deg * Mathf.Exp(-(d * d) / (2 * width * width)); }
            float Profile(float az) // azimuth in degrees, 0 = north, 90 = east; returns elevation angle in degrees
            {
                float a = 2.2f + 1.2f * Mathf.PerlinNoise(az * 0.05f, 0.3f) + 0.6f * Mathf.PerlinNoise(az * 0.3f, 1.7f);
                a = Mathf.Max(a, Bump(az, 118f, 9f, 11.5f) + 0.8f * Mathf.PerlinNoise(az * 0.4f, 4f));   // Rigi
                a = Mathf.Max(a, Bump(az, 222f, 4f, 6.8f) + 1.2f * Mathf.PerlinNoise(az * 0.9f, 7f));    // Pilatus (jagged)
                a = Mathf.Max(a, Bump(az, 175f, 10f, 4.5f));                                              // Bürgenstock
                return a;
            }
            var mb = new MeshBuilder();
            for (int i = 0; i < segs; i++)
            {
                float az0 = i * 360f / segs, az1 = (i + 1) * 360f / segs;
                Vector3 Dir(float az) => new Vector3(Mathf.Sin(az * Mathf.Deg2Rad), 0, Mathf.Cos(az * Mathf.Deg2Rad));
                float h0 = Mathf.Tan(Profile(az0) * Mathf.Deg2Rad) * R, h1 = Mathf.Tan(Profile(az1) * Mathf.Deg2Rad) * R;
                Vector3 b0 = Dir(az0) * R + Vector3.up * (LakeY - 30), b1 = Dir(az1) * R + Vector3.up * (LakeY - 30);
                Vector3 t0 = Dir(az0) * R + Vector3.up * (LakeY + h0), t1 = Dir(az1) * R + Vector3.up * (LakeY + h1);
                mb.Quad(silMat, b0, t0, t1, b1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); // faces the centre
            }
            var mesh = mb.ToMesh("MountainRing", out var mats);
            AssetDatabase.CreateAsset(mesh, ModelDir + "/MountainRing.asset");
            var ring = new GameObject("MountainRing");
            ring.transform.SetParent(root, false);
            ring.AddComponent<MeshFilter>().sharedMesh = mesh;
            ring.AddComponent<MeshRenderer>().sharedMaterials = mats;

            // Lights of the villages across the lake (Greppen, Weggis side) and on the Rigi slopes.
            var lightMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_FarShoreLight.mat");
            if (lightMat == null) { lightMat = new Material(shader); AssetDatabase.CreateAsset(lightMat, MatDir + "/M_FarShoreLight.mat"); }
            lightMat.shader = shader; lightMat.SetColor("_Color", new Color(1f, 0.78f, 0.48f));
            var lights = new GameObject("FarShoreLights").transform; lights.SetParent(root, false);
            for (int i = 0; i < 140; i++)
            {
                float az = 95f + (float)rnd.NextDouble() * 120f;
                float elev = (float)rnd.NextDouble() < 0.7f ? (float)rnd.NextDouble() * 0.6f : (float)rnd.NextDouble() * Profile(az) * 0.6f;
                var p = new Vector3(Mathf.Sin(az * Mathf.Deg2Rad), 0, Mathf.Cos(az * Mathf.Deg2Rad)) * (R - 5f) + Vector3.up * (LakeY + 1f + Mathf.Tan(elev * Mathf.Deg2Rad) * R);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "FarLight"; q.transform.SetParent(lights, false);
                q.transform.position = p; q.transform.LookAt(new Vector3(0, p.y, 0)); q.transform.Rotate(0, 180, 0);
                q.transform.localScale = Vector3.one * (1.2f + (float)rnd.NextDouble() * 1.5f);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.GetComponent<Renderer>().sharedMaterial = lightMat;
            }
        }
    }
}
