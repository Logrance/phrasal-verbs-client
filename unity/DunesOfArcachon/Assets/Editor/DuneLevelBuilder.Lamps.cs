using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Dunes.EditorTools
{
    /// <summary>Lamps, glowing surfaces and the few shapes Unity doesn't come with.</summary>
    public static partial class DuneLevelBuilder
    {
        struct Lamp
        {
            public Vector3 At;
            public Color Colour;
            public float Size, Brightness, Flashes;
        }

        static readonly Color Amber = Rgb(0xFFB35C), White = Rgb(0xFFF3DC), Cool = Rgb(0xCFE4FF),
            Red = Rgb(0xFF3A22), Green = Rgb(0x4DFF9A), Blue = Rgb(0x5C8CFF);

        static List<Lamp> lamps;
        static Transform lampLights;
        static Mesh cone, roof;

        /// <summary>A lamp the player sees as a disc of light. With a range it also lights what is near it.</summary>
        static void Light(Vector3 at, Color colour, float size, float brightness, float range = 0f, float flashes = 0f)
        {
            lamps.Add(new Lamp { At = at, Colour = colour, Size = size, Brightness = brightness, Flashes = flashes });
            if (range <= 0f) return;
            var light = new GameObject("Lamp light").AddComponent<Light>();
            light.transform.SetParent(lampLights, false);
            light.transform.position = at;
            light.color = colour;
            light.range = range;
            light.intensity = 1.6f * brightness;
        }

        /// <summary>Puts a list of lamps in one mesh, so that hundreds of them cost one draw.</summary>
        static void LampMesh(string name, List<Lamp> list, Transform parent)
        {
            var points = new List<Vector3>();
            var corners = new List<Vector2>();
            var shape = new List<Vector2>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            foreach (var lamp in list)
            {
                int first = points.Count;
                foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) })
                {
                    points.Add(lamp.At);
                    corners.Add(corner);
                    shape.Add(new Vector2(lamp.Size, lamp.Flashes));
                    var colour = lamp.Colour.linear;
                    colour.a = lamp.Brightness / 2.5f; // Kept under 1; the shader multiplies it back up.
                    colours.Add(colour);
                }
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, shape);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f); // The discs are larger than the points.
            AssetDatabase.CreateAsset(mesh, Generated + "/" + name + ".asset");

            Material paint;
            if (!materials.TryGetValue("Bokeh", out paint))
            {
                materials["Bokeh"] = paint = new Material(ShaderAt("BokehLights"));
                AssetDatabase.CreateAsset(paint, Generated + "/Bokeh.mat");
            }
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.transform.SetParent(parent, false);
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            thing.GetComponent<MeshRenderer>().sharedMaterial = paint;
        }

        static void LampPost(Transform parent, Vector3 at)
        {
            var post = Group("Lamp post", parent, OnGround(at));
            Shape(PrimitiveType.Cylinder, "Post", post, new Vector3(0f, 1.6f, 0f), new Vector3(0.1f, 1.6f, 0.1f), Paint("Iron", Rgb(0x23282B)), true);
            Shape(PrimitiveType.Sphere, "Globe", post, new Vector3(0f, 3.3f, 0f), Vector3.one * 0.34f, Glow("LampGlow", Amber, 2f));
            Light(post.position + Vector3.up * 3.3f, Amber, 0.45f, 1.1f, 11f);
        }

        static Material Glow(string name, Color colour, float strength)
        {
            bool made = materials.ContainsKey(name);
            var paint = Paint(name, colour);
            if (made) return paint;
            paint.EnableKeyword("_EMISSION");
            paint.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            paint.SetColor("_EmissionColor", colour.linear * strength);
            EditorUtility.SetDirty(paint);
            return paint;
        }

        static Shader ShaderAt(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/" + name + ".shader");
        }

        // ---------- Shapes ----------

        static void MakeShapes()
        {
            lampLights = Group("Lamp lights");
            // A cone one unit wide and one unit high, standing on its base.
            const int sides = 14;
            var points = new List<Vector3>();
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides;
                points.Add(new Vector3(Mathf.Cos(b) * 0.5f, 0f, Mathf.Sin(b) * 0.5f));
                points.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
                points.Add(Vector3.up);
                points.AddRange(new[] { Vector3.zero, points[points.Count - 2], points[points.Count - 3] });
            }
            cone = Faceted("Cone", points);

            // A gable roof one unit in each direction, with its ridge along z.
            Vector3 a0 = new Vector3(-0.5f, 0f, -0.5f), b0 = new Vector3(0.5f, 0f, -0.5f), r0 = new Vector3(0f, 1f, -0.5f);
            Vector3 a1 = new Vector3(-0.5f, 0f, 0.5f), b1 = new Vector3(0.5f, 0f, 0.5f), r1 = new Vector3(0f, 1f, 0.5f);
            roof = Faceted("Roof", new List<Vector3> { a0, r0, b0, b1, r1, a1, a0, a1, r1, a0, r1, r0, b0, r0, r1, b0, r1, b1, a0, b0, b1, a0, b1, a1 });
        }

        static Mesh Faceted(string name, List<Vector3> points)
        {
            var order = new int[points.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            var mesh = new Mesh { name = name, vertices = points.ToArray(), uv = new Vector2[points.Count], triangles = order };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Generated + "/" + name + ".asset");
            return mesh;
        }

        static GameObject Solid(Mesh mesh, string name, Transform parent, Vector3 at, Vector3 size, Material paint)
        {
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.transform.SetParent(parent, false);
            thing.transform.localPosition = at;
            thing.transform.localScale = size;
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            thing.GetComponent<MeshRenderer>().sharedMaterial = paint;
            GameObjectUtility.SetStaticEditorFlags(thing, StaticEditorFlags.BatchingStatic);
            return thing;
        }
    }
}
