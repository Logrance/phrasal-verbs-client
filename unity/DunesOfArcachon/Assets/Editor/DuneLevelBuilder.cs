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
    /// things have been moved by hand, edit the scene and leave this alone.
    /// </summary>
    public static class DuneLevelBuilder
    {
        const string ScenePath = "Assets/Scenes/Dunes.unity";
        const string Generated = "Assets/Generated";

        static readonly Vector3[] PeopleSpots =
        {
            new Vector3(97f, 0f, 4f), new Vector3(76f, 0f, -6.9f), new Vector3(59f, 0f, 5f),
            new Vector3(-3f, 0f, 5f), new Vector3(-106f, 0f, 8f)
        };
        // Which way each person faces while they wait: towards the path the player arrives on.
        static readonly float[] Facing = { 110f, 40f, 130f, 130f, 110f };
        static readonly Color[] Shirts =
        {
            Rgb(0x2F6690), Rgb(0x2A9D8F), Rgb(0x8E5BA6), Rgb(0xF2B134), Rgb(0xD62839)
        };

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
            AssetDatabase.DeleteAsset(Generated);
            Directory.CreateDirectory(Generated);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();
            Ground();
            Sea();
            Forest();
            CarPark();
            SnackBar();
            HireStand();
            Steps();
            Crest();
            Beach();
            Edges();

            var player = Player();
            var people = new Townsperson[PeopleSpots.Length];
            for (int i = 0; i < people.Length; i++) people[i] = Person(i);
            var level = new GameObject("Level").AddComponent<LevelController>();
            level.player = player;
            level.people = people;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Dunes: built " + ScenePath);
        }

        /// <summary>Builds the scene the first time the project is opened.</summary>
        [InitializeOnLoadMethod]
        static void BuildOnFirstOpen()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) return;
            EditorApplication.delayCall += () => { if (!File.Exists(ScenePath)) Build(); };
        }

        /// <summary>Saves pictures of each stop to Previews/. Needs graphics, so don't pass -nographics.</summary>
        [MenuItem("Dunes/Save preview pictures")]
        public static void SavePreviews()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Previews");
            Shot("0-arrival", new Vector3(101f, 0f, -14f), new Vector3(122f, 1f, 6f), 1.7f);
            Shot("1-car-park", new Vector3(116f, 0f, -3f), new Vector3(90f, 4f, 3f), 1.7f);
            Shot("2-snack-bar", new Vector3(87f, 0f, 2f), new Vector3(74f, 4f, -7f), 1.7f);
            Shot("3-steps", new Vector3(69f, 0f, -1f), new Vector3(40f, 12f, 1f), 1.7f);
            Shot("4-top-steps", new Vector3(14f, 0f, -4f), new Vector3(3f, 29f, 1f), 1.7f);
            Shot("4-crest", new Vector3(3f, 0f, -4f), new Vector3(-50f, 20f, 30f), 1.7f);
            Shot("5-beach", new Vector3(-92f, 0f, -2f), new Vector3(-116f, 2f, 9f), 1.7f);
            Shot("6-overview", new Vector3(-150f, 0f, -120f), new Vector3(0f, 12f, 20f), 60f);
        }

        /// <summary>Command line: builds a Mac app into Build/.</summary>
        [MenuItem("Dunes/Build Mac app")]
        public static void BuildMac()
        {
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/DunesOfArcachon.app", BuildTarget.StandaloneOSX, BuildOptions.None);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new Exception("Mac build failed: " + report.summary.result);
        }

        static void Shot(string name, Vector3 from, Vector3 at, float eye)
        {
            var camera = new GameObject("Preview").AddComponent<Camera>();
            camera.CopyFrom(GameObject.Find("Player").GetComponent<PlayerWalker>().view);
            camera.transform.position = OnGround(from) + Vector3.up * eye;
            camera.transform.LookAt(at);
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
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

        static void Light()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Rgb(0xFFE3B8);
            sun.intensity = 0.8f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;
            // Afternoon sun over the sea, in the south-west. Any lower and the car park side goes dark.
            sun.transform.rotation = Quaternion.Euler(50f, 60f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Rgb(0x68797F);
            RenderSettings.ambientEquatorColor = Rgb(0x80755F);
            RenderSettings.ambientGroundColor = Rgb(0x5E5443);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Rgb(0xBFDDE6);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 700f;
            QualitySettings.shadowDistance = 120f;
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
            Color sand = Rgb(0xE3C48C), pale = Rgb(0xEDD3A2), wet = Rgb(0xB79A6C), floor = Rgb(0x8C784E), moss = Rgb(0x6F7A48);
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
                    float offPath = Mathf.SmoothStep(0f, 1f, Mathf.Max((Mathf.Abs(z) - 2.8f + edge * 0.5f) / 3f, (x - 122f) / 6f));
                    pixels[j * w + i] = Color.Lerp(colour, woods, intoWoods * offPath);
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
            Shape(PrimitiveType.Cube, "Water", parent, new Vector3(-1120f, -0.5f, 0f), new Vector3(2000f, 1f, 3000f), Paint("Water", Rgb(0x2E93A6), 0.2f));
            Shape(PrimitiveType.Cube, "Shallows", parent, new Vector3(-142f, -0.46f, 0f), new Vector3(44f, 1f, 3000f), Paint("Shallows", Rgb(0x6DB9B6), 0.2f));
            Shape(PrimitiveType.Sphere, "Sandbank", parent, new Vector3(-430f, 0f, 60f), new Vector3(120f, 5f, 420f), Paint("Sand", Rgb(0xEBCF9A)));
            for (int i = 0; i < 4; i++)
            {
                var boat = Group("Boat " + (i + 1), parent, new Vector3(-210f - 32f * i, 0f, -70f + 55f * i));
                boat.rotation = Quaternion.Euler(0f, 30f + 50f * i, 0f);
                Shape(PrimitiveType.Cube, "Hull", boat, new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1.2f, 7f), Paint("White", Rgb(0xF5F1E8)));
                Shape(PrimitiveType.Cube, "Mast", boat, new Vector3(0f, 5f, 0f), new Vector3(0.15f, 9f, 0.15f), Paint("Wood", Rgb(0x9A7148)));
                Shape(PrimitiveType.Cube, "Sail", boat, new Vector3(0f, 5.4f, -1.5f), new Vector3(0.08f, 6.5f, 2.8f), i % 2 == 0 ? Paint("White", Rgb(0xF5F1E8)) : Paint("Rust", Rgb(0xC8553D)));
            }
        }

        static void Forest()
        {
            var parent = Group("Pine forest");
            var spots = new List<Vector3>();
            for (int tries = 0; tries < 12000 && spots.Count < 620; tries++)
            {
                var p = new Vector3(Range(62f, 260f), 0f, Range(-230f, 230f));
                bool path = Mathf.Abs(p.z) < 9f && p.x < 135f;
                bool carPark = p.x > 92f && p.x < 132f && Mathf.Abs(p.z) < 24f;
                bool hut = p.x > 66f && p.x < 84f && p.z > -18f && p.z < 0f;
                if (path || carPark || hut || spots.Exists(s => (s - p).sqrMagnitude < 20f)) continue;
                spots.Add(p);
            }
            foreach (var spot in spots) Pine(parent, OnGround(spot), Range(0.8f, 1.35f));

            // Distant treetops, so that no bare horizon shows between the trunks.
            for (float z = -480f; z <= 480f; z += 32f)
                Shape(PrimitiveType.Sphere, "Far trees", parent, new Vector3(285f + Range(-8f, 8f), 4f, z), new Vector3(40f, Range(26f, 36f), 58f), Paint("PineDark", Rgb(0x3F6B4A)));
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

        // ---------- The five stops ----------

        static void CarPark()
        {
            var parent = Group("Car park");
            Block("Tarmac", parent, new Vector3(112f, -0.02f, 0f), new Vector3(34f, 0.1f, 40f), "Tarmac", 0x6E6C6A);
            for (int i = 0; i < 6; i++)
            {
                Block("Line", parent, new Vector3(120f, 0.04f, -17f + 6f * i), new Vector3(7f, 0.02f, 0.15f), "White", 0xF5F1E8);
                if (i == 3) continue;
                int[] colours = { 0xC8553D, 0xF5F1E8, 0x2F6690, 0x2F6690, 0xE9B44C, 0x5B8E7D };
                Car(parent, new Vector3(120f, 0f, -14f + 6f * i), colours[i]);
            }
            for (int i = 0; i < 9; i++)
                if (i != 4) Block("Bollard", parent, new Vector3(94f, 0.4f, -16f + 4f * i), new Vector3(0.3f, 0.8f, 0.3f), "Wood", 0x9A7148);
            Hut(parent, new Vector3(97f, 0f, 8f), new Vector3(3f, 2.6f, 3f), "Blue", 0x2F6690);
        }

        static void Car(Transform parent, Vector3 at, int colour)
        {
            var car = Group("Car", parent, OnGround(at));
            var paint = Paint("Car" + colour.ToString("X6"), Rgb(colour), 0.5f);
            Shape(PrimitiveType.Cube, "Body", car, new Vector3(0f, 0.75f, 0f), new Vector3(4.2f, 0.8f, 1.8f), paint, true);
            Shape(PrimitiveType.Cube, "Cabin", car, new Vector3(0.2f, 1.45f, 0f), new Vector3(2.2f, 0.7f, 1.6f), Paint("Glass", Rgb(0x37474F), 0.8f));
            foreach (float x in new[] { -1.3f, 1.3f })
                foreach (float z in new[] { -0.9f, 0.9f })
                    Shape(PrimitiveType.Cylinder, "Wheel", car, new Vector3(x, 0.35f, z), new Vector3(0.7f, 0.12f, 0.7f), Paint("Rubber", Rgb(0x2B2B2B)))
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        static void SnackBar()
        {
            var parent = Group("Snack bar");
            Hut(parent, new Vector3(76f, 0f, -10f), new Vector3(6f, 3f, 4f), "Terracotta", 0xE07A5F);
            Block("Counter", parent, new Vector3(76f, 0.45f, -5.5f), new Vector3(5f, 0.9f, 0.7f), "Wood", 0x9A7148, true);
            for (int i = 0; i < 3; i++)
            {
                var at = OnGround(new Vector3(82f - 1.5f * i, 0f, 6.5f + 3f * (i % 2)));
                Shape(PrimitiveType.Cylinder, "Table", parent, at + Vector3.up * 0.8f, new Vector3(1.4f, 0.05f, 1.4f), Paint("White", Rgb(0xF5F1E8)));
                Shape(PrimitiveType.Cylinder, "Leg", parent, at + Vector3.up * 0.4f, new Vector3(0.1f, 0.4f, 0.1f), Paint("Wood", Rgb(0x9A7148)));
            }
        }

        static void HireStand()
        {
            var parent = Group("Sandal hire");
            Block("Table", parent, new Vector3(59f, 0.45f, 7f), new Vector3(4f, 0.9f, 1f), "Wood", 0x9A7148, true);
            Block("Bench", parent, new Vector3(63f, 0.25f, 7f), new Vector3(2f, 0.5f, 0.7f), "Wood", 0x9A7148, true);
            int[] colours = { 0xD62839, 0xF2B134, 0x2F6690, 0x5B8E7D };
            for (int i = 0; i < 6; i++)
                foreach (float side in new[] { -0.09f, 0.09f })
                    Block("Sandal", parent, new Vector3((i < 4 ? 57.6f + 0.9f * i : 58.9f + 0.9f * i) + side, i < 4 ? 0.93f : 0.53f, 7f), new Vector3(0.13f, 0.06f, 0.34f), "Sandal" + i % 4, colours[i % 4]);
            Parasol(parent, new Vector3(59f, 0f, 8f), "Purple", 0x8E5BA6);
        }

        static void Steps()
        {
            var parent = Group("Wooden steps");
            // Close enough together to walk up; the slope under them does the real work.
            for (float x = 54f; x > 3f; x -= 0.7f)
                Block("Step", parent, new Vector3(x, -0.12f, 0f), new Vector3(0.5f, 0.44f, 2.4f), "Wood", 0x9A7148);
            for (float x = 54f; x > 3f; x -= 4.2f)
                foreach (float z in new[] { -1.4f, 1.4f })
                    Block("Post", parent, new Vector3(x, 0.55f, z), new Vector3(0.12f, 1.1f, 0.12f), "Wood", 0x9A7148);
        }

        static void Crest()
        {
            var parent = Group("Paragliding");
            // A wing held up by the wind, tied to a harness on the sand. It lies along the crest, which is level.
            var ready = Wing(parent, OnGround(new Vector3(-6f, 0f, 20f)) + Vector3.up * 4.5f, "Yellow", 0xF2B134);
            ready.rotation = Quaternion.Euler(0f, 90f, 0f);
            Shape(PrimitiveType.Cube, "Harness", ready, new Vector3(0f, -4.3f, 0f), new Vector3(0.7f, 0.5f, 0.6f), Paint("Rubber", Rgb(0x2B2B2B)));
            Cords(ready, new Vector3(0f, -4.1f, 0f));
            Pole(parent, new Vector3(-2f, 0f, 9f), 0xF2B134);
            int[] colours = { 0xD62839, 0xF2B134, 0x8E5BA6 };
            for (int i = 0; i < 3; i++)
            {
                var glider = Wing(parent, Vector3.zero, "Wing" + i, colours[i]);
                Shape(PrimitiveType.Capsule, "Pilot", glider, new Vector3(0f, -6f, 0f), new Vector3(0.5f, 0.8f, 0.5f), Paint("Rubber", Rgb(0x2B2B2B)));
                Cords(glider, new Vector3(0f, -5.4f, 0f));
                // Their shadows would smear across the dune from this height.
                foreach (var part in glider.GetComponentsInChildren<MeshRenderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
                var flight = glider.gameObject.AddComponent<Glider>();
                flight.centre = new Vector3(-75f, 48f + 9f * i, -50f + 60f * i);
                flight.startAngle = 120f * i;
                glider.position = flight.centre + Vector3.right * flight.radius;
            }
        }

        static Transform Wing(Transform parent, Vector3 at, string name, int colour)
        {
            var wing = Group("Paraglider " + name, parent, at);
            for (int i = -4; i <= 4; i++)
            {
                var panel = Shape(PrimitiveType.Cube, "Panel", wing, new Vector3(i * 1.05f, -0.09f * i * i, 0f), new Vector3(1.12f, 0.22f, 2.2f),
                    i % 2 == 0 ? Paint(name, Rgb(colour)) : Paint("White", Rgb(0xF5F1E8)));
                panel.transform.localRotation = Quaternion.Euler(0f, 0f, -10f * i);
            }
            return wing;
        }

        static void Cords(Transform wing, Vector3 to)
        {
            for (int i = -4; i <= 4; i += 2)
            {
                var from = new Vector3(i * 1.05f, -0.09f * i * i, 0f);
                var cord = Shape(PrimitiveType.Cube, "Cord", wing, (from + to) / 2f, new Vector3(0.03f, (to - from).magnitude, 0.03f), Paint("Rubber", Rgb(0x2B2B2B)));
                cord.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            }
        }

        static void Beach()
        {
            var parent = Group("Beach");
            var tower = Group("Lifeguard tower", parent, OnGround(new Vector3(-110f, 0f, 12f)));
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    Shape(PrimitiveType.Cube, "Leg", tower, new Vector3(x, 1.2f, z), new Vector3(0.2f, 2.8f, 0.2f), Paint("Wood", Rgb(0x9A7148)), true);
            Shape(PrimitiveType.Cube, "Cabin", tower, new Vector3(0f, 3.5f, 0f), new Vector3(2.8f, 1.8f, 2.8f), Paint("White", Rgb(0xF5F1E8)));
            Shape(PrimitiveType.Cube, "Roof", tower, new Vector3(0f, 4.5f, 0f), new Vector3(3.4f, 0.25f, 3.4f), Paint("Red", Rgb(0xD62839)));
            Shape(PrimitiveType.Cube, "Blue bag", parent, OnGround(new Vector3(-112.5f, 0f, 14f)) + Vector3.up * 0.3f, new Vector3(0.5f, 0.65f, 0.35f), Paint("Blue", Rgb(0x2F6690)));
            Pole(parent, new Vector3(-106f, 0f, 14f), 0x5B8E7D);
            Parasol(parent, new Vector3(-104f, 0f, -14f), "Yellow", 0xF2B134);
            Parasol(parent, new Vector3(-109f, 0f, -24f), "Red", 0xD62839);
            Parasol(parent, new Vector3(-101f, 0f, 30f), "Blue", 0x2F6690);
            Block("Towel", parent, new Vector3(-104f, -0.02f, -12f), new Vector3(2f, 0.2f, 1f), "Terracotta", 0xE07A5F);
            Block("Towel", parent, new Vector3(-109f, -0.02f, -22f), new Vector3(2f, 0.2f, 1f), "Flag5B8E7D", 0x5B8E7D);
            Block("Towel", parent, new Vector3(-101f, -0.02f, 28f), new Vector3(2f, 0.2f, 1f), "White", 0xF5F1E8);
        }

        static void Edges()
        {
            var parent = Group("Invisible walls");
            Wall(parent, new Vector3(-138f, 20f, 0f), new Vector3(1f, 80f, 260f));
            Wall(parent, new Vector3(131f, 20f, 0f), new Vector3(1f, 80f, 260f));
            Wall(parent, new Vector3(0f, 20f, 120f), new Vector3(300f, 80f, 1f));
            Wall(parent, new Vector3(0f, 20f, -120f), new Vector3(300f, 80f, 1f));
        }

        // ---------- People ----------

        static PlayerWalker Player()
        {
            var body = new GameObject("Player");
            body.transform.position = OnGround(new Vector3(112f, 0f, 1f)) + Vector3.up * 0.2f;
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
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Rgb(0xBFDDE6);
            view.fieldOfView = 65f;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 1200f;

            var walker = body.AddComponent<PlayerWalker>();
            walker.view = view;
            return walker;
        }

        static Townsperson Person(int index)
        {
            var interaction = Dunes.Language.DunesLevel.Interactions[index];
            var body = Group(interaction.Name, null, OnGround(PeopleSpots[index]));
            body.rotation = Quaternion.Euler(0f, Facing[index], 0f);
            var shirt = Paint("Shirt" + index, Shirts[index]);
            int[] skins = { 0xE8B998, 0x9C6644, 0xD9A074, 0x7F5539, 0xF0C8A8 };
            int[] hairs = { 0x4A3228, 0x1F1A17, 0x7B3F22, 0x1F1A17, 0xC99A4B };
            var skin = Paint("Skin" + index, Rgb(skins[index]));
            var hair = Paint("Hair" + index, Rgb(hairs[index]));

            foreach (float x in new[] { -0.16f, 0.16f })
            {
                Shape(PrimitiveType.Capsule, "Leg", body, new Vector3(x, 0.42f, 0f), new Vector3(0.24f, 0.42f, 0.24f), Paint("Trousers", Rgb(0x4A5568)));
                Shape(PrimitiveType.Capsule, "Arm", body, new Vector3(x * 2.3f, 1.12f, 0f), new Vector3(0.17f, 0.34f, 0.17f), shirt)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, x > 0f ? 10f : -10f);
                Shape(PrimitiveType.Sphere, "Eye", body, new Vector3(x * 0.55f, 1.69f, 0.19f), Vector3.one * 0.05f, Paint("Rubber", Rgb(0x2B2B2B)));
            }
            Shape(PrimitiveType.Capsule, "Body", body, new Vector3(0f, 1.1f, 0f), new Vector3(0.58f, 0.42f, 0.4f), shirt);
            Shape(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.66f, 0f), Vector3.one * 0.42f, skin);
            Shape(PrimitiveType.Sphere, "Hair", body, new Vector3(0f, 1.74f, -0.05f), new Vector3(0.46f, 0.38f, 0.44f), hair);

            var solid = body.gameObject.AddComponent<CapsuleCollider>();
            solid.height = 1.9f;
            solid.radius = 0.4f;
            solid.center = Vector3.up * 0.95f;

            var person = body.gameObject.AddComponent<Townsperson>();
            person.index = index;
            person.marker = Shape(PrimitiveType.Sphere, "Marker", body, new Vector3(0f, 2.7f, 0f), new Vector3(0.35f, 0.5f, 0.35f), Paint("Marker", Rgb(0xFFC928)));
            return person;
        }

        // ---------- Building blocks ----------

        static void Hut(Transform parent, Vector3 at, Vector3 size, string name, int colour)
        {
            var hut = Group("Hut", parent, OnGround(at));
            Shape(PrimitiveType.Cube, "Walls", hut, new Vector3(0f, size.y / 2f, 0f), size, Paint(name, Rgb(colour)), true);
            Shape(PrimitiveType.Cube, "Roof", hut, new Vector3(0f, size.y + 0.12f, 0f), new Vector3(size.x + 0.9f, 0.25f, size.z + 0.9f), Paint("Wood", Rgb(0x9A7148)));
        }

        static void Parasol(Transform parent, Vector3 at, string name, int colour)
        {
            var parasol = Group("Parasol", parent, OnGround(at));
            Shape(PrimitiveType.Cylinder, "Pole", parasol, new Vector3(0f, 1.3f, 0f), new Vector3(0.07f, 1.3f, 0.07f), Paint("White", Rgb(0xF5F1E8)));
            Shape(PrimitiveType.Sphere, "Shade", parasol, new Vector3(0f, 2.5f, 0f), new Vector3(3f, 0.6f, 3f), Paint(name, Rgb(colour)));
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
