using System.Collections.Generic;
using Dunes.Game;
using Dunes.World;
using UnityEditor;
using UnityEngine;

namespace Dunes.EditorTools
{
    /// <summary>The walled town, the airfield, the big wheel and the far-off city lights.</summary>
    public static partial class DuneLevelBuilder
    {
        // ---------- The town, after Carcassonne: two rings of walls, slate cones, tiled houses ----------

        static readonly Vector3 Castle = new Vector3(213f, 0f, 37f), Church = new Vector3(258f, 0f, -36f);

        static Material Stone { get { return Paint("Stone", Rgb(0xB8A078)); } }
        static Material Slate { get { return Paint("Slate", Rgb(0x56687A)); } }
        static Material Tiles { get { return Paint("Tiles", Rgb(0xB5623F)); } }

        /// <summary>
        /// Builds the town and gathers everything in it that gives light under one object. The
        /// level switches that off until the player finds the city from the top of the wheel.
        /// </summary>
        static GameObject HiddenCity()
        {
            var lit = Group("City lights");
            var usual = lampLights;
            int first = lamps.Count;
            lampLights = lit;
            var town = Group("Hidden city");
            Town(town, lit);
            lampLights = usual;

            LampMesh("City lamps", lamps.GetRange(first, lamps.Count - first), lit);
            lamps.RemoveRange(first, lamps.Count - first);
            foreach (var part in town.GetComponentsInChildren<MeshRenderer>())
            {
                if (!part.sharedMaterial.IsKeywordEnabled("_EMISSION")) continue;
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                part.transform.SetParent(lit, true);
            }
            return lit.gameObject;
        }

        static void Town(Transform parent, Transform lit)
        {
            Ring(parent, "Outer wall", 1f, 6f, 34, 8.5f, 5f);
            Ring(parent, "Inner wall", 0.8f, 10f, 26, 15f, 6f);
            Gate(parent, -DuneShape.TownWidth, 11f);
            Gate(parent, -DuneShape.TownWidth * 0.8f, 16f);

            // The castle keep, with a round tower at each corner.
            var castle = Group("Castle", parent, OnGround(Castle));
            Shape(PrimitiveType.Cube, "Hall", castle, new Vector3(0f, 7f, 0f), new Vector3(16f, 14f, 14f), Stone, true);
            Solid(roof, "Roof", castle, new Vector3(0f, 14f, 0f), new Vector3(17f, 6f, 15f), Slate);
            foreach (float x in new[] { -9f, 9f })
                foreach (float z in new[] { -8f, 8f })
                    Tower(castle, new Vector3(x, 0f, z), 19f + (x > 0f ? 3f : 0f), 5.5f, Slate);
            Windows(castle, castle.position, new Vector3(0f, 0f, -7.1f), Vector3.right, 5, 2, 9f);

            var church = Group("Church", parent, OnGround(Church));
            Shape(PrimitiveType.Cube, "Nave", church, new Vector3(0f, 6.5f, 0f), new Vector3(10f, 13f, 24f), Stone, true);
            Solid(roof, "Roof", church, new Vector3(0f, 13f, 0f), new Vector3(11f, 6f, 25f), Tiles);
            foreach (float x in new[] { -4.5f, 4.5f })
                Shape(PrimitiveType.Cube, "Bell tower", church, new Vector3(x, 11f, 13f), new Vector3(4.5f, 22f, 4.5f), Stone, true);

            Houses(parent);
            Square(parent);

            // The castle and the church are lit from below too.
            foreach (var spot in new[] { new Vector3(213f, 0f, 24f), new Vector3(227f, 0f, 30f), new Vector3(199f, 0f, 30f), new Vector3(250f, 0f, -28f), new Vector3(258f, 0f, -19f) })
            {
                var up = new GameObject("Floodlight").AddComponent<Light>();
                up.transform.SetParent(lit, false);
                up.transform.position = OnGround(spot) + Vector3.up * 1.2f;
                up.color = Amber;
                up.range = 24f;
                up.intensity = 2.2f;
            }

            // Floodlights at the foot of the walls, as on the real ones at night.
            for (int i = 0; i < 22; i++)
            {
                if (i == 10 || i == 11) continue; // The gate has its own lanterns.
                float a = Mathf.PI * 2f * (i + 0.5f) / 22f;
                var at = OnGround(OnRing(1.07f, a)) + Vector3.up * 0.5f;
                var light = new GameObject("Floodlight").AddComponent<Light>();
                light.transform.SetParent(lit, false);
                light.transform.position = at;
                light.color = Amber;
                light.range = 19f;
                light.intensity = 2.4f;
            }
        }

        static Vector3 OnRing(float ring, float angle)
        {
            return new Vector3(DuneShape.TownX + Mathf.Cos(angle) * DuneShape.TownWidth * ring, 0f, Mathf.Sin(angle) * DuneShape.TownLength * ring);
        }

        static void Ring(Transform parent, string name, float ring, float height, int towers, float towerHeight, float towerWidth)
        {
            var wall = Group(name, parent);
            for (int i = 0; i < towers; i++)
            {
                // Half a step round, so that the gate at the west end falls between two towers.
                float a = Mathf.PI * (2f * i + 1f) / towers, b = Mathf.PI * (2f * i + 3f) / towers;
                Vector3 from = OnRing(ring, a), to = OnRing(ring, b), middle = (from + to) / 2f;
                Tower(wall, OnGround(from), towerHeight + Range(-0.8f, 1.2f), towerWidth, i % 4 == 1 ? Tiles : Slate);

                bool gate = Mathf.Abs(middle.z) < 2f && middle.x < DuneShape.TownX;
                if (gate)
                {
                    // Two short walls leave a six-metre opening.
                    WallBetween(wall, from, new Vector3(middle.x, 0f, Mathf.Sign(from.z) * 3f), height);
                    WallBetween(wall, to, new Vector3(middle.x, 0f, Mathf.Sign(to.z) * 3f), height);
                }
                else WallBetween(wall, from, to, height);
            }
        }

        static void WallBetween(Transform parent, Vector3 from, Vector3 to, float height)
        {
            float length = Vector3.Distance(from, to);
            if (length < 0.5f) return;
            var wall = Group("Wall", parent, OnGround((from + to) / 2f));
            wall.rotation = Quaternion.LookRotation(to - from);
            Shape(PrimitiveType.Cube, "Stone", wall, new Vector3(0f, height / 2f - 1f, 0f), new Vector3(1.8f, height + 2f, length), Stone, true);
            for (float z = -length / 2f + 0.8f; z < length / 2f; z += 2.2f)
                Shape(PrimitiveType.Cube, "Merlon", wall, new Vector3(-0.6f, height + 0.5f, z), new Vector3(0.6f, 1f, 1.2f), Stone);
        }

        static void Tower(Transform parent, Vector3 at, float height, float width, Material top)
        {
            Shape(PrimitiveType.Cylinder, "Tower", parent, at + Vector3.up * (height / 2f - 1f), new Vector3(width, height / 2f + 1f, width), Stone, true);
            Shape(PrimitiveType.Cylinder, "Ledge", parent, at + Vector3.up * (height + 0.1f), new Vector3(width + 0.8f, 0.4f, width + 0.8f), Stone);
            Solid(cone, "Cone", parent, at + Vector3.up * (height + 0.5f), new Vector3(width + 1.2f, width * 1.35f, width + 1.2f), top);
        }

        static void Gate(Transform parent, float offset, float height)
        {
            var gate = Group("Gate", parent, OnGround(new Vector3(DuneShape.TownX + offset, 0f, 0f)));
            Shape(PrimitiveType.Cube, "Arch", gate, new Vector3(0f, height * 0.65f, 0f), new Vector3(3f, height * 0.4f, 6f), Stone);
            foreach (float z in new[] { -2.6f, 2.6f })
            {
                var at = new Vector3(-2.3f, 3.2f, z);
                Shape(PrimitiveType.Sphere, "Lantern", gate, at, new Vector3(0.3f, 0.45f, 0.3f), Glow("LampGlow", Amber, 2f));
                Light(gate.position + at, Amber, 0.4f, 0.9f, 7f);
            }
        }

        static void Houses(Transform parent)
        {
            var houses = Group("Houses", parent);
            for (float x = 188f; x <= 284f; x += 10.5f)
                for (float z = -66f; z <= 66f; z += 10.5f)
                {
                    var at = new Vector3(x + Range(-1f, 1f), 0f, z + Range(-1f, 1f));
                    bool street = Mathf.Abs(at.z) < 9.5f && at.x < 232f;
                    bool square = (at - new Vector3(234f, 0f, 0f)).magnitude < 20f;
                    bool castle = Mathf.Abs(at.x - Castle.x) < 18f && Mathf.Abs(at.z - Castle.z) < 17f;
                    bool church = Mathf.Abs(at.x - Church.x) < 11f && Mathf.Abs(at.z - Church.z) < 21f;
                    if (street || square || castle || church || DuneShape.FromTown(at.x, at.z) > 0.69f) continue;

                    float width = Range(6.5f, 8.2f), depth = Range(6.5f, 8.2f), height = Range(4.5f, 8f);
                    var house = Group("House", houses, OnGround(at));
                    house.rotation = Quaternion.Euler(0f, random.Next(2) * 90f + Range(-4f, 4f), 0f);
                    int[] walls = { 0xD8C3A0, 0xC9AE86, 0xCDB79A, 0xBFA27C };
                    int wall = random.Next(walls.Length);
                    Shape(PrimitiveType.Cube, "Walls", house, new Vector3(0f, height / 2f, 0f), new Vector3(width, height, depth), Paint("House" + wall, Rgb(walls[wall])), true);
                    Solid(roof, "Roof", house, new Vector3(0f, height, 0f), new Vector3(width + 0.7f, Range(1.8f, 2.8f), depth + 0.5f), Tiles);
                    for (int i = 0; i < 8; i++)
                    {
                        if (random.Next(5) < 2) continue;
                        // Two windows on each of the four sides.
                        bool end = i < 4;
                        float side = i % 2 == 0 ? 1f : -1f, along = i % 4 < 2 ? 1.6f : -1.6f;
                        var face = end ? Vector3.forward * side : Vector3.right * side;
                        var window = face * ((end ? depth : width) / 2f + 0.02f) + (end ? Vector3.right : Vector3.forward) * along + Vector3.up * height * 0.6f;
                        Shape(PrimitiveType.Cube, "Window", house, window, end ? new Vector3(0.9f, 1.2f, 0.06f) : new Vector3(0.06f, 1.2f, 0.9f), Glow("WindowGlow", Amber, 0.7f));
                        if (i % 3 == 0) Light(house.TransformPoint(window + face * 0.3f), Amber, 0.3f, 0.4f);
                    }
                }
        }

        static void Windows(Transform building, Vector3 origin, Vector3 face, Vector3 along, int across, int floors, float spread)
        {
            var parent = Group("Lit windows", building, -building.position);
            for (int i = 0; i < across; i++)
                for (int f = 0; f < floors; f++)
                {
                    var at = origin + face + along * ((i + 0.5f) / across - 0.5f) * spread + Vector3.up * (5f + 4f * f);
                    Shape(PrimitiveType.Cube, "Window", parent, at, new Vector3(0.7f, 1.5f, 0.1f), Glow("WindowGlow", Amber, 0.7f));
                    Light(at + face.normalized * 0.4f, Amber, 0.3f, 0.5f);
                }
        }

        static void Square(Transform parent)
        {
            var square = Group("Square", parent);
            // Marcel's bread stall. He stands between the back wall and the counter.
            Hut(square, new Vector3(228f, 0f, -14.5f), new Vector3(6f, 3f, 4f), "Terracotta", 0xC9653F);
            Block("Counter", square, new Vector3(228f, 0.45f, -8.4f), new Vector3(5f, 0.9f, 0.7f), "Wood", 0x9A7148, true);
            Awning(square, new Vector3(228f, 0f, -9.8f), 6f, 3.4f, 0xC9653F);

            // Ines's jacket stall, inside the gate.
            Block("Rail", square, new Vector3(193f, 1.75f, 6.4f), new Vector3(3.4f, 0.06f, 0.06f), "Iron", 0x23282B);
            foreach (float x in new[] { -1.7f, 1.7f })
                Block("Rail end", square, new Vector3(193f + x, 0.88f, 6.4f), new Vector3(0.06f, 1.76f, 0.06f), "Iron", 0x23282B);
            int[] jackets = { 0xB23A48, 0x2F6690, 0xD9A441, 0x4E7D5B, 0x6D597A, 0xC8553D };
            for (int i = 0; i < jackets.Length; i++)
                Block("Jacket", square, new Vector3(191.7f + 0.52f * i, 1.2f, 6.4f), new Vector3(0.22f, 0.95f, 0.6f), "Jacket" + i, jackets[i]);
            Awning(square, new Vector3(193f, 0f, 5.6f), 4.4f, 2.6f, 0x6D597A);

            // Strings of lamps across the square and down the street.
            String(square, new Vector3(222f, 17.5f, -12f), new Vector3(246f, 17.5f, 11f));
            String(square, new Vector3(222f, 17.5f, 12f), new Vector3(247f, 17.5f, -9f));
            for (int i = 0; i < 3; i++)
                String(square, new Vector3(199f + 9f * i, 17f, -9f), new Vector3(201f + 9f * i, 17f, 9f));
            LampPost(square, new Vector3(243f, 0f, -8f));
            LampPost(square, new Vector3(240f, 0f, 11f));
            LampPost(square, new Vector3(212f, 0f, -5.5f));
            LampPost(square, new Vector3(177f, 0f, 4.5f));
            LampPost(square, new Vector3(228f, 0f, 24f));
            LampPost(square, new Vector3(252f, 0f, -18f));
            LampPost(square, new Vector3(262f, 0f, 12f));

            for (int i = 0; i < 3; i++)
                Block("Flour", square, new Vector3(189.5f, 0.35f + (i == 2 ? 0.7f : 0f), -5f + (i == 1 ? 0.8f : 0f)), Vector3.one * 0.68f, "Flour", 0xD8CBB0, true);
            for (int i = 0; i < 40; i++)
                Block("Litter", square, new Vector3(Range(224f, 248f), 0.03f, Range(-5f, 13f)), new Vector3(0.22f, 0.03f, 0.3f), i % 3 == 0 ? "White" : "Flour", 0xD8CBB0);
            Block("Blue bag", square, new Vector3(232.4f, 0.32f, 6.2f), new Vector3(0.5f, 0.65f, 0.35f), "BagBlue", 0x3B82C4);

            var well = Group("Well", square, OnGround(new Vector3(234f, 0f, 7f)));
            Shape(PrimitiveType.Cylinder, "Wall", well, new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.45f, 2.4f), Stone, true);
        }

        static void Awning(Transform parent, Vector3 at, float width, float depth, int colour)
        {
            var awning = Group("Awning", parent, OnGround(at));
            for (int i = 0; i < 6; i++)
                Shape(PrimitiveType.Cube, "Stripe", awning, new Vector3((i - 2.5f) * width / 6f, 2.9f, 0f), new Vector3(width / 6f, 0.08f, depth),
                    i % 2 == 0 ? Paint("Awning" + colour.ToString("X6"), Rgb(colour)) : Paint("White", Rgb(0xF5F1E8)));
            foreach (float x in new[] { -0.48f, 0.48f })
                foreach (float z in new[] { -0.48f, 0.48f })
                    Shape(PrimitiveType.Cylinder, "Pole", awning, new Vector3(x * width, 1.45f, z * depth), new Vector3(0.07f, 1.45f, 0.07f), Paint("Iron", Rgb(0x23282B)));
            Light(awning.position + Vector3.up * 2.6f, Amber, 0.3f, 1f, 7f);
        }

        static void String(Transform parent, Vector3 from, Vector3 to)
        {
            const int bulbs = 13;
            for (int i = 0; i <= bulbs; i++)
            {
                float t = (float)i / bulbs;
                var at = Vector3.Lerp(from, to, t) + Vector3.down * 2f * 4f * t * (1f - t) * 0.5f;
                Shape(PrimitiveType.Sphere, "Bulb", parent, at, Vector3.one * 0.14f, Glow("LampGlow", Amber, 2f));
                Light(at, i % 3 == 0 ? White : Amber, 0.22f, 0.8f, i == bulbs / 2 ? 12f : 0f);
            }
        }

        // ---------- The airfield, after the last scene of Heat ----------

        static void Airfield()
        {
            const float runway = -106f;
            var parent = Group("Airfield");
            Shape(PrimitiveType.Cube, "Runway", parent, new Vector3(runway, DuneShape.ShelfHeight, -255f), new Vector3(15f, 0.1f, 380f), Paint("Tarmac", Rgb(0x4A4D50), 0.35f));
            for (float z = -75f; z > -440f; z -= 14f)
                Shape(PrimitiveType.Cube, "Centre line", parent, new Vector3(runway, DuneShape.ShelfHeight + 0.06f, z), new Vector3(0.4f, 0.02f, 6f), Paint("White", Rgb(0xF5F1E8)));
            // Further apart in the distance, where they would otherwise run together.
            for (float z = -66f; z > -445f; z -= z > -190f ? 11f : 26f)
                foreach (float side in new[] { -8.2f, 8.2f })
                {
                    var at = new Vector3(runway + side, DuneShape.ShelfHeight + 0.45f, z);
                    Shape(PrimitiveType.Cylinder, "Runway light", parent, at + Vector3.down * 0.2f, new Vector3(0.14f, 0.22f, 0.14f), Paint("White", Rgb(0xF5F1E8)));
                    Light(at + Vector3.up * 0.1f, z < -330f ? Amber : White, 0.2f, z > -190f ? 0.8f : 0.5f, z > -140f ? 5f : 0f);
                }
            for (int i = 0; i < 9; i++)
            {
                Light(new Vector3(runway - 7f + 1.75f * i, DuneShape.ShelfHeight + 0.3f, -64f), Green, 0.2f, 1f);
                Light(new Vector3(runway - 7f + 1.75f * i, DuneShape.ShelfHeight + 0.3f, -447f), Red, 0.25f, 1.2f);
            }

            CheckeredHut(parent, new Vector3(-88f, 0f, -76f), 3, 2, 3);
            CheckeredHut(parent, new Vector3(-86f, 0f, -112f), 2, 2, 3);
            CheckeredHut(parent, new Vector3(-91f, 0f, -150f), 3, 2, 2);
            Block("Ticket desk", parent, new Vector3(-88.3f, 0.45f, -70f), new Vector3(1.4f, 0.9f, 0.8f), "Wood", 0x9A7148, true);
            Block("Check-in desk", parent, new Vector3(-84.6f, 0.5f, -58.6f), new Vector3(0.8f, 1f, 2.4f), "Blue", 0x2F6690, true);
            Shape(PrimitiveType.Cube, "Check-in sign", parent, OnGround(new Vector3(-88f, 0f, -59.5f)) + Vector3.up * 2.6f, new Vector3(0.12f, 0.9f, 3f), Glow("CoolGlow", Cool, 0.5f));
            // A little aeroplane on the sign: body, wings and tail.
            var ink = Paint("Rubber", Rgb(0x2B2B2B));
            var sign = OnGround(new Vector3(-88f, 0f, -59.5f)) + new Vector3(0.07f, 2.6f, 0f);
            Shape(PrimitiveType.Cube, "Body", parent, sign, new Vector3(0.03f, 0.1f, 1.1f), ink);
            Shape(PrimitiveType.Cube, "Wings", parent, sign + Vector3.forward * 0.05f, new Vector3(0.03f, 0.66f, 0.18f), ink);
            Shape(PrimitiveType.Cube, "Tail", parent, sign + Vector3.back * 0.48f, new Vector3(0.03f, 0.3f, 0.1f), ink);
            foreach (float z in new[] { -1.4f, 1.4f })
                Shape(PrimitiveType.Cylinder, "Post", parent, sign + new Vector3(-0.07f, -1.5f, z), new Vector3(0.08f, 1.1f, 0.08f), Paint("Iron", Rgb(0x23282B)));
            Light(OnGround(new Vector3(-87f, 0f, -58f)) + Vector3.up * 2.9f, Cool, 0.25f, 0.9f, 8f);

            // The terminal and its tower, far enough away to be mostly lights.
            var terminal = Group("Terminal", parent, OnGround(new Vector3(-84f, 0f, -215f)));
            Shape(PrimitiveType.Cube, "Building", terminal, new Vector3(0f, 3.5f, 0f), new Vector3(12f, 7f, 50f), Paint("Concrete", Rgb(0x8D9496)), true);
            Shape(PrimitiveType.Cylinder, "Tower", terminal, new Vector3(2f, 10f, 20f), new Vector3(4f, 10f, 4f), Paint("Concrete", Rgb(0x8D9496)));
            Shape(PrimitiveType.Cylinder, "Control room", terminal, new Vector3(2f, 21f, 20f), new Vector3(7f, 1.4f, 7f), Glow("CoolGlow", Cool, 0.7f));
            Light(terminal.position + new Vector3(2f, 24f, 20f), Red, 0.5f, 1.4f, 0f, 0.5f);
            for (int i = 0; i < 16; i++)
            {
                var at = new Vector3(-6.1f, 2.4f + 2.6f * (i % 2), -23f + 3f * i);
                Shape(PrimitiveType.Cube, "Window", terminal, at, new Vector3(0.1f, 1.3f, 2.2f), Glow("WindowGlow", Amber, 0.7f));
                Light(terminal.position + at + Vector3.left * 0.4f, i % 5 == 0 ? Cool : White, 0.4f, 0.8f);
            }

            var parked = Plane("Night flight", parent, 0.55f, 0xE8E4D8);
            parked.position = new Vector3(-104f, DuneShape.ShelfHeight + 1.45f, -83f);
            parked.rotation = Quaternion.Euler(0f, 235f, 0f);
            foreach (var spot in new[] { new Vector3(-97f, 5.5f, -76f), new Vector3(-100f, 5.5f, -91f) })
                Light(spot, White, 0.3f, 1f, 15f);

            var airliner = Plane("Airliner", parent, 3f, 0x6F7C86);
            var flight = airliner.gameObject.AddComponent<LowPass>();
            flight.from = new Vector3(150f, 150f, -1400f);
            flight.low = new Vector3(-112f, 34f, -150f);
            flight.to = new Vector3(-900f, 210f, 700f);
            flight.startAt = 8f;
            airliner.position = flight.At(0.5f);
            airliner.rotation = Quaternion.LookRotation(flight.At(0.51f) - flight.At(0.5f));

            Grass(parent);
        }

        /// <summary>A red and cream chequered hut, built from two-metre panels, with a red beacon on a pole.</summary>
        static void CheckeredHut(Transform parent, Vector3 at, int across, int up, int deep)
        {
            var hut = Group("Chequered hut", parent, OnGround(at));
            hut.rotation = Quaternion.Euler(0f, Range(-12f, 12f), 0f);
            for (int x = 0; x < across; x++)
                for (int y = 0; y < up; y++)
                    for (int z = 0; z < deep; z++)
                        Shape(PrimitiveType.Cube, "Panel", hut, new Vector3((x - (across - 1) / 2f) * 2f, y * 2f + 0.95f, (z - (deep - 1) / 2f) * 2f), Vector3.one * 2f,
                            (x + y + z) % 2 == 0 ? Paint("SignalRed", Rgb(0xC4523F)) : Paint("SignalCream", Rgb(0xE6DCC0)), true);
            Shape(PrimitiveType.Sphere, "Dome", hut, new Vector3(0f, up * 2f, 0f), new Vector3(2.2f, 1f, 2.2f), Paint("White", Rgb(0xF5F1E8)));
            var pole = new Vector3(across - 0.3f, up * 2f + 1.5f, deep - 0.3f);
            Shape(PrimitiveType.Cylinder, "Pole", hut, pole, new Vector3(0.09f, 1.6f, 0.09f), Paint("White", Rgb(0xF5F1E8)));
            var beacon = pole + Vector3.up * 1.75f;
            Shape(PrimitiveType.Sphere, "Beacon", hut, beacon, new Vector3(0.6f, 0.35f, 0.6f), Glow("RedGlow", Red, 3f));
            Light(hut.TransformPoint(beacon), Red, 0.7f, 1.5f, 9f);
            // A work lamp washes the side that faces the path.
            Light(hut.TransformPoint(new Vector3(-across - 1.2f, 3.6f, deep + 1.5f)), White, 0.25f, 1f, 11f);
        }

        static Transform Plane(string name, Transform parent, float size, int colour)
        {
            var plane = Group(name, parent);
            var skin = Paint("Skin" + name, Rgb(colour), 0.4f);
            var parts = new List<GameObject>
            {
                Shape(PrimitiveType.Capsule, "Body", plane, Vector3.zero, new Vector3(2.4f, 7f, 2.4f), skin),
                Shape(PrimitiveType.Cube, "Wings", plane, new Vector3(0f, -0.3f, 0.3f), new Vector3(15f, 0.22f, 2.4f), skin),
                Shape(PrimitiveType.Cube, "Tail wings", plane, new Vector3(0f, 0.6f, -6f), new Vector3(5.6f, 0.18f, 1.4f), skin),
                Shape(PrimitiveType.Cube, "Fin", plane, new Vector3(0f, 2f, -6f), new Vector3(0.2f, 3f, 1.8f), skin),
                Shape(PrimitiveType.Capsule, "Engine", plane, new Vector3(-3f, -1f, 0.9f), new Vector3(0.9f, 1.2f, 0.9f), skin),
                Shape(PrimitiveType.Capsule, "Engine", plane, new Vector3(3f, -1f, 0.9f), new Vector3(0.9f, 1.2f, 0.9f), skin)
            };
            foreach (int i in new[] { 0, 4, 5 }) parts[i].transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = -5; i <= 4; i++)
                foreach (float side in new[] { -1.19f, 1.19f })
                    parts.Add(Shape(PrimitiveType.Cube, "Window", plane, new Vector3(side, 0.3f, i * 0.95f), new Vector3(0.05f, 0.32f, 0.3f), Glow("WindowGlow", Amber, 0.7f)));
            foreach (var part in parts) GameObjectUtility.SetStaticEditorFlags(part, 0);
            plane.localScale = Vector3.one * size;

            // The list is in the plane's own space, but lamp sizes are in metres.
            LampMesh(name + " lamps", new List<Lamp>
            {
                new Lamp { At = new Vector3(-1.4f, -0.6f, 8f), Colour = White, Size = 0.5f * size, Brightness = 2.2f },
                new Lamp { At = new Vector3(1.4f, -0.6f, 8f), Colour = White, Size = 0.5f * size, Brightness = 2.2f },
                new Lamp { At = new Vector3(-7.8f, -0.2f, 0.4f), Colour = Red, Size = 0.25f * size, Brightness = 1.2f },
                new Lamp { At = new Vector3(7.8f, -0.2f, 0.4f), Colour = Green, Size = 0.25f * size, Brightness = 1.2f },
                new Lamp { At = new Vector3(0f, -1.7f, 0f), Colour = Red, Size = 0.35f * size, Brightness = 1.6f, Flashes = 1f },
                new Lamp { At = new Vector3(0f, 3.8f, -6.4f), Colour = White, Size = 0.25f * size, Brightness = 1.2f }
            }, plane);
            return plane;
        }

        static void Grass(Transform parent)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < 16000; i++)
            {
                var at = new Vector3(Range(-97f, -66f), 0f, Range(-185f, -56f));
                bool desk = (at - People[8].At).magnitude < 4.5f || (at - People[7].At).magnitude < 5f;
                bool plane = (at - new Vector3(-101f, 0f, -81f)).magnitude < 9f;
                if (desk || plane || Mathf.PerlinNoise(at.x * 0.12f + 9f, at.z * 0.12f + 400f) < 0.38f) continue;
                at = OnGround(at);
                float turn = Range(0f, Mathf.PI), height = Range(0.35f, 1.05f);
                var side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.045f;
                var tip = at + new Vector3(Range(-0.3f, 0.3f), height, Range(-0.3f, 0.3f));
                points.AddRange(new[] { at - side, tip, at + side, at + side, tip, at - side });
            }
            var mesh = new Mesh { name = "Grass", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            var order = new int[points.Count];
            var up = new Vector3[points.Count];
            for (int i = 0; i < order.Length; i++) { order[i] = i; up[i] = Vector3.up; }
            mesh.triangles = order;
            mesh.normals = up;
            mesh.uv = new Vector2[points.Count];
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Generated + "/Grass.asset");
            Solid(mesh, "Long grass", parent, Vector3.zero, Vector3.one, Paint("Grass", Rgb(0x7E8654)));
        }

        // ---------- The big wheel ----------

        static void Wheel()
        {
            const float radius = 24f;
            const int cabins = 24;
            var parent = Group("Big wheel", null, OnGround(new Vector3(-101f, 0f, 74f)));
            var hub = new Vector3(0f, radius + 4.5f, 0f);
            var white = Paint("White", Rgb(0xF5F1E8));
            var blue = Paint("WheelBlue", Rgb(0x3F5E9A));

            Shape(PrimitiveType.Cube, "Platform", parent, new Vector3(0f, -0.75f, 0f), new Vector3(13f, 2.5f, 26f), Paint("Wood", Rgb(0x9A7148)), true);
            foreach (float x in new[] { -2.6f, 2.6f })
                foreach (float z in new[] { -9f, 9f })
                {
                    // Striped legs, like the ones in the photograph.
                    Vector3 foot = new Vector3(x * 1.7f, 0.4f, z), top = hub + Vector3.right * x;
                    const int stripes = 12;
                    for (int i = 0; i < stripes; i++)
                        Bar(parent, "Leg", Vector3.Lerp(foot, top, (float)i / stripes), Vector3.Lerp(foot, top, (i + 1f) / stripes), 0.8f, i % 2 == 0 ? white : blue, true);
                }

            var turning = Group("Turning part", parent, hub);
            Shape(PrimitiveType.Cylinder, "Hub", turning, Vector3.zero, new Vector3(2.4f, 3f, 2.4f), white).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var hung = new List<Transform>();
            var list = new List<Lamp>();
            for (int i = 0; i < cabins; i++)
            {
                Vector3 here = Spoke(i, cabins), next = Spoke(i + 1, cabins);
                foreach (float x in new[] { -1.3f, 1.3f })
                {
                    var side = Vector3.right * x;
                    Bar(turning, "Rim", here * radius + side, next * radius + side, 0.28f, white);
                    Bar(turning, "Inner rim", here * (radius - 2.2f) + side, next * (radius - 2.2f) + side, 0.16f, white);
                    Bar(turning, "Spoke", side, here * radius + side, 0.12f, white);
                    for (int k = 0; k < 2; k++)
                        list.Add(new Lamp { At = Vector3.Lerp(here, next, k / 2f).normalized * (radius + 0.2f) + side * 1.15f, Colour = k % 2 == 0 ? White : Cool, Size = 0.28f, Brightness = 0.7f });
                    for (float r = 7f; r < radius - 3f; r += 6.5f)
                        list.Add(new Lamp { At = here * r + side * 1.15f, Colour = i % 2 == 0 ? Blue : White, Size = 0.22f, Brightness = 0.55f });
                }
                Bar(turning, "Axle", here * radius + Vector3.left * 1.3f, here * radius + Vector3.right * 1.3f, 0.16f, white);

                var cabin = Group("Cabin", turning, here * radius);
                Shape(PrimitiveType.Cylinder, "Seat", cabin, new Vector3(0f, -1.5f, 0f), new Vector3(1.9f, 0.5f, 1.9f), i % 2 == 0 ? blue : white);
                Shape(PrimitiveType.Sphere, "Top", cabin, new Vector3(0f, -0.3f, 0f), new Vector3(2f, 0.7f, 2f), white);
                hung.Add(cabin);
            }
            foreach (var part in turning.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            LampMesh("Wheel lamps", list, turning);
            turning.gameObject.AddComponent<BigWheel>().cabins = hung.ToArray();

            // Its glow on the sand.
            foreach (float z in new[] { -12f, 0f, 12f })
            {
                var glow = new GameObject("Wheel glow").AddComponent<Light>();
                glow.transform.SetParent(parent, false);
                glow.transform.localPosition = new Vector3(7f, 7f, z);
                glow.color = Cool;
                glow.range = 26f;
                glow.intensity = 1.5f;
            }

            Hut(parent.parent, new Vector3(-93f, 0f, 54.5f), new Vector3(2.6f, 2.6f, 2.6f), "Blue", 0x2F6690);
            LampPost(null, new Vector3(-88f, 0f, 53f));

            // The little domed carousel beside the wheel in the photograph.
            var carousel = Group("Carousel", null, OnGround(new Vector3(-90f, 0f, 100f)));
            Shape(PrimitiveType.Cylinder, "Floor", carousel, new Vector3(0f, 0.25f, 0f), new Vector3(10f, 0.25f, 10f), Paint("Wood", Rgb(0x9A7148)), true);
            Solid(cone, "Roof", carousel, new Vector3(0f, 4.4f, 0f), new Vector3(11.5f, 3f, 11.5f), Paint("SignalRed", Rgb(0xC4523F)));
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * i / 6f;
                var at = new Vector3(Mathf.Cos(a) * 4.8f, 0f, Mathf.Sin(a) * 4.8f);
                Shape(PrimitiveType.Cylinder, "Post", carousel, at + Vector3.up * 2.4f, new Vector3(0.18f, 2f, 0.18f), Paint("White", Rgb(0xF5F1E8)));
                Light(carousel.position + at * 1.14f + Vector3.up * 4.3f, i % 2 == 0 ? Amber : White, 0.28f, 1f);
            }
            Light(carousel.position + Vector3.up * 3.6f, Amber, 0.5f, 1.2f, 13f);
        }

        static Vector3 Spoke(int i, int count)
        {
            float a = Mathf.PI * 2f * i / count;
            return new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
        }

        static void Bar(Transform parent, string name, Vector3 from, Vector3 to, float width, Material paint, bool solid = false)
        {
            var bar = Shape(PrimitiveType.Cube, name, parent, (from + to) / 2f, new Vector3(width, (to - from).magnitude, width), paint, solid);
            bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }

        // ---------- The city on the horizon ----------

        static Transform farCity;

        static void CityLights()
        {
            farCity = Group("Far city");
            // Behind the airfield, thick and close; across the bay, thinner.
            for (int i = 0; i < 300; i++)
                City(new Vector3(Range(-540f, 420f), Range(1f, 1f + 26f * Mathf.Pow(Range(0f, 1f), 3f)), Range(-1000f, -580f)), 1.1f);
            for (int i = 0; i < 260; i++)
                City(new Vector3(Range(-1500f, -1050f), Range(2f, 2f + 22f * Mathf.Pow(Range(0f, 1f), 3f)), Range(-1100f, 1100f)), 1.6f);
            for (int i = 0; i < 120; i++)
                City(new Vector3(Range(-120f, 460f), Range(1f, 14f), Range(620f, 1000f)), 1.1f);
        }

        static void City(Vector3 at, float size)
        {
            int kind = random.Next(20);
            var colour = kind < 10 ? Amber : kind < 16 ? White : kind < 18 ? Cool : kind == 18 ? Red : Green;
            if (at.y > 5f)
            {
                // A dark building behind each high light, so that none of them hangs in the air.
                var away = new Vector3(at.x, 0f, at.z).normalized;
                float height = at.y + Range(1f, 5f), width = Range(12f, 24f);
                var block = Shape(PrimitiveType.Cube, "Far building", farCity, at + away * (width * 0.75f + 2f), new Vector3(width, height, width), Paint("FarLand", Rgb(0x2C2E2A)));
                block.transform.localPosition = new Vector3(block.transform.localPosition.x, height / 2f, block.transform.localPosition.z);
            }
            Light(at, colour, size * Range(0.6f, 1.2f), Range(0.2f, 0.8f));
        }
    }
}
