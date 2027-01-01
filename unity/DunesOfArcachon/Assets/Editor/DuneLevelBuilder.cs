using System;
using System.Collections.Generic;
using System.IO;
using Dunes.Game;
using Dunes.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Dunes.EditorTools
{
    /// <summary>
    /// Builds the level as an ordinary, editable scene. Rebuilding replaces the scene, so once
    /// things have been moved by hand, edit the scene and leave this alone. This file holds the
    /// land, sky and people; the town, airfield and big wheel are in DuneLevelBuilder.Places.cs.
    /// </summary>
    public static partial class DuneLevelBuilder
    {
        const string ScenePath = "Assets/Scenes/Dunes.unity";
        const string Generated = "Assets/Generated";

        // In the order of DunesLevel.Interactions. Facing is towards the way the player arrives.
        static readonly Cast[] People =
        {
            new Cast(-7f, 4f, 100f, 0xE0A458, 0xE8B998, 0x4A3228),      // Amelie, on the crest
            new Cast(66f, 3.6f, 250f, 0xCDBB98, 0xD9A074, 0x2E2620),    // Bastien, on stilts
            new Cast(112f, -48.2f, 0f, 0x8C3B3B, 0xD9A074, 0x1F1A17),   // Hugo, behind the tavern bar
            new Cast(-92f, 58f, 160f, 0xD62839, 0xF0C8A8, 0xC99A4B),    // Lea, at the big wheel
            new Cast(193f, 4f, 250f, 0x8E5BA6, 0xD9A074, 0x1F1A17),     // Ines, inside the city gate
            new Cast(228f, -10f, 330f, 0xF0ECE0, 0xE8B998, 0x7B3F22),   // Marcel, at his stall
            new Cast(238f, 7f, 230f, 0x4E7D5B, 0x7F5539, 0x1F1A17),     // Rosa, in the square
            new Cast(-86f, -58f, 60f, 0x2A4D8F, 0x9C6644, 0x1F1A17),    // Nadia, at check-in
            new Cast(-90f, -69.5f, 25f, 0x2F6690, 0xE8B998, 0x7B3F22),  // Camille, by the first hut
            new Cast(-98.5f, -78f, 40f, 0xF5F1E8, 0x7F5539, 0x1F1A17)     // Malik, by the plane
        };

        struct Cast
        {
            public readonly Vector3 At;
            public readonly float Facing;
            public readonly int Shirt, Skin, Hair;

            public Cast(float x, float z, float facing, int shirt, int skin, int hair)
            {
                At = new Vector3(x, 0f, z);
                Facing = facing;
                Shirt = shirt;
                Skin = skin;
                Hair = hair;
            }
        }

        static Dictionary<string, Material> materials;
        static System.Random random;

        [MenuItem("Dunes/Build scene")]
        public static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild the level?",
                    "This replaces the Dunes scene, including anything you have moved by hand.", "Rebuild", "Cancel")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Also the command line entry point: -executeMethod Dunes.EditorTools.DuneLevelBuilder.Build</summary>
        public static void Build()
        {
            materials = new Dictionary<string, Material>();
            random = new System.Random(7);
            lamps = new List<Lamp>();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.DeleteAsset(Generated);
            Directory.CreateDirectory(Generated);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeShapes();
            Night();
            Ground();
            Sea();
            Forest();
            ForestLife();
            var cityLights = HiddenCity();
            Steps();
            Crest();
            Airfield();
            Wheel();
            CityLights();
            Edges();

            var player = Player();
            var people = new Townsperson[People.Length];
            for (int i = 0; i < people.Length; i++) people[i] = Person(i);
            var level = new GameObject("Level").AddComponent<LevelController>();
            level.player = player;
            level.gameObject.AddComponent<Autoplay>();
            level.people = people;
            level.lens = player.view.GetComponent<NightLens>();
            level.lantern = player.view.transform.Find("Lantern of the player").gameObject;
            level.cityLights = cityLights;
            level.wheel = GameObject.Find("Turning part").GetComponent<BigWheel>();
            level.plane = GameObject.Find("Night flight").transform;
            level.beachArrival = OnGround(new Vector3(-84f, 0f, 42f)) + Vector3.up * 0.1f;
            var none = new Vector3[0];
            var overTheDune = new[] { new Vector3(-3f, 0f, -3f), new Vector3(56f, 0f, 0f), new Vector3(165f, 0f, 0f), new Vector3(187f, 0f, 0f) };
            var routes = new[]
            {
                none, new[] { new Vector3(3f, 0f, 0f), new Vector3(56f, 0f, 0f) }, Trail, none, overTheDune,
                new[] { new Vector3(222f, 0f, -3f) }, none, none, new[] { new Vector3(-88f, 0f, -53f), new Vector3(-93f, 0f, -62f) }, none
            };
            level.routes = Array.ConvertAll(routes, points => new LevelController.Route { points = points });
            level.wheelExit = OnGround(new Vector3(-86f, 0f, 62f)) + Vector3.up * 0.1f;
            level.airportArrival = OnGround(new Vector3(-78f, 0f, -50f)) + Vector3.up * 0.1f;
            Boars(level);
            LampMesh("Lamps", lamps, null);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Dunes: built " + ScenePath);
        }

        /// <summary>
        /// Unity starts a project it hasn't opened before with an empty scene, where Play shows
        /// nothing. This opens the level instead, and builds it if it isn't there yet.
        /// </summary>
        [InitializeOnLoadMethod]
        static void OpenLevelAtStart()
        {
            if (Application.isBatchMode || SessionState.GetBool("DunesOpened", false)) return;
            EditorApplication.delayCall += () =>
            {
                SessionState.SetBool("DunesOpened", true);
                var open = EditorSceneManager.GetActiveScene();
                if (EditorApplication.isPlayingOrWillChangePlaymode || open.path != "" || open.isDirty) return;
                if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
                else Build();
            };
        }

        /// <summary>Saves pictures of each stop to Previews/. Needs graphics, so don't pass -nographics.</summary>
        [MenuItem("Dunes/Save preview pictures")]
        public static void SavePreviews()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Previews");
            lantern = GameObject.Find("Lantern of the player");
            Shot("01-start-on-the-dune", new Vector3(4f, 0f, 0f), new Vector3(-60f, 22f, 22f), 1.7f);
            Shot("02-big-wheel-from-dune", new Vector3(-6f, 0f, 8f), new Vector3(-100f, 24f, 74f), 1.7f);
            Shot("03-airfield-from-dune", new Vector3(-6f, 0f, -6f), new Vector3(-100f, 6f, -130f), 1.7f);
            Shot("04-steps-to-forest", new Vector3(5f, 0f, 0.5f), new Vector3(70f, 8f, 0f), 1.7f);
            Shot("05-man-on-stilts", new Vector3(60f, 0f, 0f), new Vector3(68f, 4.5f, 4f), 1.7f);
            Shot("06-boar", new Vector3(76f, 0f, 3f), new Vector3(80f, 2.6f, 8f), 1.3f);
            Shot("07-tavern-outside", new Vector3(108f, 0f, -28f), new Vector3(112f, 4f, -41f), 1.7f);
            Shot("08-tavern-inside", new Vector3(111f, 0f, -41.5f), new Vector3(112f, 3.4f, -49f), 1.7f);
            Shot("09-big-wheel", new Vector3(-70f, 0f, 22f), new Vector3(-98f, 20f, 72f), 1.7f);
            Shot("10-hidden-city-from-wheel", new Vector3(-99f, 0f, 74f), new Vector3(235f, 14f, 0f), 50f);
            Shot("11-city-gate", new Vector3(150f, 0f, 0f), new Vector3(176f, 17f, 0f), 1.7f);
            Shot("12-city-street", new Vector3(206f, 0f, 0f), new Vector3(184f, 15f, 2f), 1.7f);
            Shot("13-city-square", new Vector3(246f, 0f, 3f), new Vector3(224f, 15f, -5f), 1.7f);
            Shot("14-castle", new Vector3(238f, 0f, -4f), new Vector3(212f, 22f, 34f), 1.7f);
            Shot("15-airfield", new Vector3(-80f, 0f, -50f), new Vector3(-93f, 4f, -84f), 1.7f);
            Shot("16-runway", new Vector3(-104f, 0f, -58f), new Vector3(-104f, 6f, -200f), 1.7f);
            Shot("17-talking-camille", new Vector3(-88.3f, 0f, -66f), new Vector3(-90f, 2.6f, -69.5f), 1.65f, true);
            Shot("18-talking-hugo", new Vector3(112f, 0f, -44.6f), new Vector3(112f, 3.5f, -48.2f), 1.65f, true);
            Shot("19-overview", new Vector3(-150f, 0f, 150f), new Vector3(60f, 5f, -40f), 80f);
        }

        /// <summary>Command line: builds a Mac app into Build/.</summary>
        [MenuItem("Dunes/Build Mac app")]
        public static void BuildMac()
        {
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/DunesOfArcachon.app", BuildTarget.StandaloneOSX, BuildOptions.None);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new Exception("Mac build failed: " + report.summary.result);
        }

        static GameObject lantern;

        static void Shot(string name, Vector3 from, Vector3 at, float eye, bool talking = false)
        {
            var camera = new GameObject("Preview").AddComponent<Camera>();
            var eyes = GameObject.Find("Player").GetComponent<PlayerWalker>().view;
            camera.CopyFrom(eyes);
            // The player carries the lantern from the forest onwards.
            lantern.SetActive(string.CompareOrdinal(name, "06") > 0 && eye < 5f);
            var lens = camera.gameObject.AddComponent<NightLens>();
            lens.shader = eyes.GetComponent<NightLens>().shader;
            camera.gameObject.AddComponent<NightGrade>().shader = lens.shader;
            camera.transform.position = OnGround(from) + Vector3.up * eye;
            camera.transform.LookAt(at);
            lantern.transform.position = camera.transform.TransformPoint(0.4f, -0.5f, 0.3f);
            if (talking)
            {
                lens.focus = Vector3.Distance(camera.transform.position, at);
                lens.blur = lens.talkingBlur;
                lens.near = 1f;
                lantern.GetComponent<Light>().intensity = 0.25f;
                camera.fieldOfView = lens.talkingView;
            }
            var target = new RenderTexture(1600, 900, 24);
            camera.targetTexture = target;
            camera.aspect = 16f / 9f;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes("Previews/" + name + ".png", picture.EncodeToPNG());
            RenderTexture.active = null;
            Object.DestroyImmediate(camera.gameObject);
        }

        // ---------- Land, sea and sky ----------

        static void Night()
        {
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Rgb(0xB8C4E0);
            moon.intensity = 0.22f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.6f;
            moon.transform.rotation = Quaternion.Euler(42f, 60f, 0f);

            var sky = new Material(ShaderAt("NightSky"));
            AssetDatabase.CreateAsset(sky, Generated + "/NightSky.mat");
            RenderSettings.sun = moon;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Rgb(0x2C384E);
            RenderSettings.ambientEquatorColor = Rgb(0x383640);
            RenderSettings.ambientGroundColor = Rgb(0x231F20);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; // No bright sky in the sea.
            RenderSettings.fog = false; // The lens adds the haze.
            QualitySettings.shadowDistance = 90f;
        }

        static void Ground()
        {
            const float step = DuneShape.GridStep, west = -200f, south = -500f, width = 700f, depth = 1000f;
            const int columns = (int)(width / step), rows = (int)(depth / step);
            var points = new Vector3[(columns + 1) * (rows + 1)];
            var uvs = new Vector2[points.Length];
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++)
                {
                    float x = west + c * step, z = south + r * step;
                    points[r * (columns + 1) + c] = new Vector3(x, DuneShape.Height(x, z), z);
                    uvs[r * (columns + 1) + c] = new Vector2((float)c / columns, (float)r / rows);
                }

            var triangles = new List<int>();
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    // MeshHeight depends on the cells being cut along this diagonal.
                    int a = r * (columns + 1) + c, b = a + 1, d = a + columns + 1, e = d + 1;
                    triangles.AddRange(new[] { a, d, b, b, d, e });
                }

            var mesh = new Mesh { name = "Ground", vertices = points, uv = uvs, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Generated + "/Ground.asset");

            var paint = Paint("Ground", Color.white);
            paint.mainTexture = GroundTexture(west, south, width, depth);
            EditorUtility.SetDirty(paint);

            var ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<MeshRenderer>().sharedMaterial = paint;
        }

        /// <summary>One picture for the whole ground, so that sand, path and forest floor blend.</summary>
        static Texture2D GroundTexture(float west, float south, float width, float depth)
        {
            const int w = 1400, h = 2000;
            Color sand = Rgb(0xE3C48C), pale = Rgb(0xEDD3A2), wet = Rgb(0xB79A6C), floor = Rgb(0x8C784E), moss = Rgb(0x6F7A48),
                grass = Rgb(0x66704A), cobble = Rgb(0x9A8B74), mortar = Rgb(0x6E6353);
            var pixels = new Color[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = west + width * (i + 0.5f) / w, z = south + depth * (j + 0.5f) / h;
                    float broad = Mathf.PerlinNoise(x * 0.045f + 50f, z * 0.045f + 50f);
                    float fine = Mathf.PerlinNoise(x * 0.35f + 90f, z * 0.35f + 90f);

                    // Wind ripples run along the dune and wander with the broad noise.
                    float ripple = 0.5f + 0.5f * Mathf.Sin(x * 1.1f + broad * 14f);
                    var colour = Color.Lerp(sand, pale, 0.6f * broad + 0.4f * ripple * fine);
                    colour = Color.Lerp(colour, wet, Mathf.SmoothStep(0f, 1f, (-110f - x + 6f * (broad - 0.5f)) / 9f));

                    var woods = Color.Lerp(floor, moss, Mathf.SmoothStep(0f, 1f, broad * 1.6f - 0.45f + 0.5f * (fine - 0.5f)));
                    float edge = 5f * (broad - 0.5f) + 2.5f * (fine - 0.5f);
                    float intoWoods = Mathf.SmoothStep(0f, 1f, (x - 58f + edge) / 7f);
                    float offPath = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(z) - 2.8f + edge * 0.5f) / 3f);
                    colour = Color.Lerp(colour, woods, intoWoods * offPath);

                    float field = DuneShape.OnShelf(Mathf.Min(z, 0f)) * Mathf.SmoothStep(0f, 1f, (-62f - x + edge) / 8f) * Mathf.SmoothStep(0f, 1f, (x + 119f + edge) / 4f);
                    colour = Color.Lerp(colour, Color.Lerp(grass, floor, fine), field);

                    float town = Mathf.SmoothStep(0f, 1f, (1.06f - DuneShape.FromTown(x, z)) / 0.05f);
                    colour = Color.Lerp(colour, Color.Lerp(mortar, cobble, 0.3f * broad + 0.7f * Mathf.PerlinNoise(x * 1.9f, z * 1.9f)), town);
                    pixels[j * w + i] = colour;
                }
            var texture = new Texture2D(w, h, TextureFormat.RGB24, true) { name = "Ground", wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            texture.SetPixels(pixels);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, Generated + "/GroundTexture.asset");
            return texture;
        }

        static void Sea()
        {
            var parent = Group("Sea");
            Shape(PrimitiveType.Cube, "Water", parent, new Vector3(-1120f, -0.5f, 0f), new Vector3(2000f, 1f, 3000f), Paint("Water", Rgb(0x15414C), 0.8f));
            Shape(PrimitiveType.Cube, "Shallows", parent, new Vector3(-142f, -0.46f, 0f), new Vector3(44f, 1f, 3000f), Paint("Shallows", Rgb(0x1B4B55), 0.8f));
            Shape(PrimitiveType.Sphere, "Sandbank", parent, new Vector3(-430f, 0f, 60f), new Vector3(120f, 5f, 420f), Paint("Sand", Rgb(0xEBCF9A)));
            // Dark land beyond the edge of the modelled ground, for the city lights to stand on.
            var land = Paint("FarLand", Rgb(0x2C2E2A));
            Shape(PrimitiveType.Cube, "Far land", parent, new Vector3(1440f, -3f, 0f), new Vector3(1900f, 9f, 5000f), land);
            foreach (float z in new[] { -1490f, 1490f })
                Shape(PrimitiveType.Cube, "Far land", parent, new Vector3(180f, -4f, z), new Vector3(640f, 9f, 2000f), land);
            Shape(PrimitiveType.Cube, "Far land", parent, new Vector3(-350f, -4f, -1560f), new Vector3(440f, 9f, 2000f), land);
            Shape(PrimitiveType.Cube, "Far land", parent, new Vector3(-1400f, -3f, 0f), new Vector3(740f, 9f, 2600f), land);
            for (int i = 0; i < 4; i++)
            {
                var boat = Group("Boat " + (i + 1), parent, new Vector3(-210f - 32f * i, 0f, -70f + 55f * i));
                boat.rotation = Quaternion.Euler(0f, 30f + 50f * i, 0f);
                Shape(PrimitiveType.Cube, "Hull", boat, new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1.2f, 7f), Paint("White", Rgb(0xF5F1E8)));
                Shape(PrimitiveType.Cube, "Mast", boat, new Vector3(0f, 5f, 0f), new Vector3(0.15f, 9f, 0.15f), Paint("Wood", Rgb(0x9A7148)));
                Light(boat.position + Vector3.up * 9.7f, White, 0.25f, 1f);
                Light(boat.position + Vector3.up * 1.6f, Amber, 0.2f, 0.7f);
                Shape(PrimitiveType.Cube, "Sail", boat, new Vector3(0f, 5.4f, -1.5f), new Vector3(0.08f, 6.5f, 2.8f), i % 2 == 0 ? Paint("White", Rgb(0xF5F1E8)) : Paint("Rust", Rgb(0xC8553D)));
            }
        }

        static void Forest()
        {
            var parent = Group("Pine forest");
            var spots = new List<Vector3>();
            for (int tries = 0; tries < 16000 && spots.Count < 620; tries++)
            {
                var p = new Vector3(Range(62f, 270f), 0f, Range(-230f, 230f));
                bool path = Mathf.Abs(p.z) < 7f;
                bool town = DuneShape.FromTown(p.x, p.z) < 1.48f;
                if (path || town || OnTrail(p) || spots.Exists(s => (s - p).sqrMagnitude < 20f)) continue;
                spots.Add(p);
            }
            foreach (var spot in spots) Pine(parent, OnGround(spot), Range(0.8f, 1.35f));

            // Lamps along the sandy path, left and right in turn.
            for (int i = 0; i < 9; i++)
                LampPost(parent, new Vector3(60f + 13f * i, 0f, i % 2 == 0 ? 4.6f : -4.6f));
        }

        // Maritime pines: a tall bare trunk with a flat, wide crown.
        static void Pine(Transform parent, Vector3 at, float size)
        {
            var tree = Group("Pine", parent, at);
            tree.rotation = Quaternion.Euler(Range(-4f, 4f), Range(0f, 360f), Range(-4f, 4f));
            tree.localScale = Vector3.one * size;
            Shape(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0f, 4.5f, 0f), new Vector3(0.5f, 4.5f, 0.5f), Paint("Bark", Rgb(0x7A4F3A)), true);
            var leaves = random.Next(2) == 0 ? Paint("PineDark", Rgb(0x3F6B4A)) : Paint("PineLight", Rgb(0x577F4C));
            Shape(PrimitiveType.Sphere, "Crown", tree, new Vector3(0f, 9.2f, 0f), new Vector3(5.6f, 2.6f, 5.6f), leaves);
            Shape(PrimitiveType.Sphere, "Crown", tree, new Vector3(1.2f, 10.5f, 0.6f), new Vector3(3.6f, 2f, 3.6f), leaves);
        }

        // ---------- The dune ----------

        static void Steps()
        {
            var parent = Group("Wooden steps");
            // Close enough together to walk up; the slope under them does the real work.
            for (float x = 54f; x > 3f; x -= 0.7f)
                Block("Step", parent, new Vector3(x, -0.12f, 0f), new Vector3(0.5f, 0.44f, 2.4f), "Wood", 0x9A7148);
            for (float x = 54f; x > 3f; x -= 4.2f)
                foreach (float z in new[] { -1.4f, 1.4f })
                    Block("Post", parent, new Vector3(x, 0.55f, z), new Vector3(0.12f, 1.1f, 0.12f), "Wood", 0x9A7148);
            for (int i = 0; i < 6; i++) // Not at the very top, where the player starts.
            {
                var at = OnGround(new Vector3(54f - 8.4f * i, 0f, i % 2 == 0 ? 1.4f : -1.4f)) + Vector3.up * 1.2f;
                Shape(PrimitiveType.Sphere, "Lantern", parent, at, new Vector3(0.2f, 0.25f, 0.2f), Glow("LampGlow", Amber, 2f));
                Light(at, Amber, 0.3f, 1f, 7f);
            }
        }

        static void Crest()
        {
            var parent = Group("Dune lanterns");
            // Lanterns on the sand show the two ways down: one to the airfield, one to the wheel.
            for (int i = 1; i <= 6; i++)
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = OnGround(new Vector3(-6f - 12f * i, 0f, side * (8f + 7f * i))) + Vector3.up * 0.2f;
                    Shape(PrimitiveType.Sphere, "Lantern", parent, p, new Vector3(0.25f, 0.4f, 0.25f), Glow("LampGlow", Amber, 2f));
                    Light(p, Amber, 0.3f, 0.9f, 6f);
                }
        }

        static void Edges()
        {
            var parent = Group("Invisible walls");
            Wall(parent, new Vector3(-138f, 20f, -15f), new Vector3(1f, 80f, 280f));
            Wall(parent, new Vector3(305f, 20f, -15f), new Vector3(1f, 80f, 280f));
            Wall(parent, new Vector3(83f, 20f, 120f), new Vector3(450f, 80f, 1f));
            Wall(parent, new Vector3(83f, 20f, -150f), new Vector3(450f, 80f, 1f));
        }

        // ---------- People ----------

        static PlayerWalker Player()
        {
            var body = new GameObject("Player");
            body.transform.position = OnGround(new Vector3(3f, 0f, 0f)) + Vector3.up * 0.2f;
            body.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var controller = body.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.center = Vector3.up * 0.9f;
            controller.radius = 0.35f;
            controller.slopeLimit = 55f;
            controller.stepOffset = 0.4f;

            var eyes = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            eyes.transform.SetParent(body.transform, false);
            eyes.transform.localPosition = Vector3.up * 1.65f;
            var view = eyes.GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.Skybox;
            view.fieldOfView = 62f;
            view.allowHDR = true;
            view.renderingPath = RenderingPath.DeferredShading; // Many small lamps light the ground.
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 2500f;
            eyes.AddComponent<NightLens>().shader = ShaderAt("NightLens");
            eyes.AddComponent<NightGrade>().shader = ShaderAt("NightLens");

            eyes.AddComponent<OceanSound>();

            var lantern = new GameObject("Lantern of the player").AddComponent<Light>();
            lantern.transform.SetParent(eyes.transform, false);
            lantern.transform.localPosition = new Vector3(0.4f, -0.5f, 0.3f);
            lantern.color = Amber;
            lantern.range = 15f;
            lantern.intensity = 1.5f;

            var walker = body.AddComponent<PlayerWalker>();
            walker.view = view;
            return walker;
        }

        static Townsperson Person(int index)
        {
            var cast = People[index];
            bool onStilts = index == 1;
            var body = Group(Dunes.Language.DunesLevel.Interactions[index].Name, null, OnGround(cast.At));
            body.rotation = Quaternion.Euler(0f, cast.Facing, 0f);
            float lift = onStilts ? 1.5f : 0f;
            var head = Body(body, Vector3.up * lift, Paint("Shirt" + index, Rgb(cast.Shirt)), cast.Skin, cast.Hair);
            if (onStilts)
            {
                Stilt(body, -0.16f);
                Stilt(body, 0.16f);
            }

            var solid = body.gameObject.AddComponent<CapsuleCollider>();
            solid.height = 1.9f + lift;
            solid.radius = 0.4f;
            solid.center = Vector3.up * (1.9f + lift) / 2f;

            var person = body.gameObject.AddComponent<Townsperson>();
            person.index = index;
            person.head = head;
            person.marker = Shape(PrimitiveType.Sphere, "Marker", body, new Vector3(0f, 2.7f + lift, 0f), new Vector3(0.35f, 0.5f, 0.35f), Glow("Marker", Rgb(0xFFC928), 0.5f));
            foreach (var part in body.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);

            // A soft light from the side the player comes from, so that faces can be read.
            var near = new GameObject("Face light").AddComponent<Light>();
            near.transform.SetParent(body, false);
            near.transform.localPosition = new Vector3(0.9f, 2.3f + lift, 1.8f);
            near.color = Rgb(0xFFD9A8);
            near.range = 5f;
            near.intensity = 1.1f;
            near.shadows = LightShadows.Soft; // Plants the person on the ground.
            return person;
        }

        /// <summary>A simple figure. Returns the head, which the camera focuses on.</summary>
        static Transform Body(Transform parent, Vector3 at, Material shirt, int skinColour, int hairColour)
        {
            var body = Group("Figure", parent, at);
            var skin = Paint("Skin" + skinColour.ToString("X6"), Rgb(skinColour));
            var hair = Paint("Hair" + hairColour.ToString("X6"), Rgb(hairColour));
            foreach (float x in new[] { -0.16f, 0.16f })
            {
                Shape(PrimitiveType.Capsule, "Leg", body, new Vector3(x, 0.42f, 0f), new Vector3(0.24f, 0.42f, 0.24f), Paint("Trousers", Rgb(0x4A5568)));
                Shape(PrimitiveType.Capsule, "Arm", body, new Vector3(x * 2.3f, 1.12f, 0f), new Vector3(0.17f, 0.34f, 0.17f), shirt)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, x > 0f ? 10f : -10f);
                Shape(PrimitiveType.Sphere, "Eye", body, new Vector3(x * 0.55f, 1.69f, 0.19f), Vector3.one * 0.05f, Paint("Rubber", Rgb(0x2B2B2B)));
            }
            Shape(PrimitiveType.Capsule, "Body", body, new Vector3(0f, 1.1f, 0f), new Vector3(0.58f, 0.42f, 0.4f), shirt);
            Shape(PrimitiveType.Sphere, "Hair", body, new Vector3(0f, 1.74f, -0.05f), new Vector3(0.46f, 0.38f, 0.44f), hair);
            return Shape(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.66f, 0f), Vector3.one * 0.42f, skin).transform;
        }

        // ---------- Building blocks ----------

        static void Hut(Transform parent, Vector3 at, Vector3 size, string name, int colour)
        {
            var hut = Group("Hut", parent, OnGround(at));
            Shape(PrimitiveType.Cube, "Walls", hut, new Vector3(0f, size.y / 2f, 0f), size, Paint(name, Rgb(colour)), true);
            Shape(PrimitiveType.Cube, "Roof", hut, new Vector3(0f, size.y + 0.12f, 0f), new Vector3(size.x + 0.9f, 0.25f, size.z + 0.9f), Paint("Wood", Rgb(0x9A7148)));
        }

        static void Pole(Transform parent, Vector3 at, int colour)
        {
            var pole = Group("Flag", parent, OnGround(at));
            Shape(PrimitiveType.Cylinder, "Pole", pole, new Vector3(0f, 2.5f, 0f), new Vector3(0.09f, 2.5f, 0.09f), Paint("White", Rgb(0xF5F1E8)));
            Shape(PrimitiveType.Cube, "Cloth", pole, new Vector3(0.75f, 4.5f, 0f), new Vector3(1.4f, 0.9f, 0.04f), Paint("Flag" + colour.ToString("X6"), Rgb(colour)));
        }

        /// <summary>A cube whose height is measured from the ground below it.</summary>
        static void Block(string name, Transform parent, Vector3 at, Vector3 size, string paint, int colour, bool solid = false)
        {
            Shape(PrimitiveType.Cube, name, parent, OnGround(at) + Vector3.up * at.y, size, Paint(paint, Rgb(colour)), solid);
        }

        static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 at, Vector3 size, Material paint, bool solid = false)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = at;
            shape.transform.localScale = size;
            shape.GetComponent<MeshRenderer>().sharedMaterial = paint;
            if (!solid) Object.DestroyImmediate(shape.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(shape, StaticEditorFlags.BatchingStatic);
            return shape;
        }

        static void Wall(Transform parent, Vector3 at, Vector3 size)
        {
            var wall = Group("Wall", parent, at);
            wall.gameObject.AddComponent<BoxCollider>().size = size;
        }

        static Transform Group(string name, Transform parent = null, Vector3 at = default(Vector3))
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = at;
            return group;
        }

        static Material Paint(string name, Color colour, float shine = 0f)
        {
            Material paint;
            if (materials.TryGetValue(name, out paint)) return paint;
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            paint = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard")) { color = colour, enableInstancing = true };
            paint.SetFloat(urp ? "_Smoothness" : "_Glossiness", shine);
            AssetDatabase.CreateAsset(paint, Generated + "/" + name + ".mat");
            materials[name] = paint;
            return paint;
        }

        static Vector3 OnGround(Vector3 at) { return new Vector3(at.x, DuneShape.MeshHeight(at.x, at.z), at.z); }
        static float Range(float from, float to) { return from + (float)random.NextDouble() * (to - from); }
        static Color Rgb(int hex) { return new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255); }
    }
}
