using System.Collections.Generic;
using Dunes.Game;
using UnityEditor;
using UnityEngine;

namespace Dunes.EditorTools
{
    /// <summary>What lives in the pine forest: shepherds on stilts, wild boar and the secret tavern.</summary>
    public static partial class DuneLevelBuilder
    {
        static readonly Vector3 Tavern = new Vector3(112f, 0f, -45f);

        // The hidden way from the sandy path to the tavern door.
        static readonly Vector3[] Trail =
        {
            new Vector3(96f, 0f, -3f), new Vector3(101f, 0f, -12f), new Vector3(108f, 0f, -20f),
            new Vector3(109f, 0f, -29f), new Vector3(112f, 0f, -38f)
        };

        static bool OnTrail(Vector3 p)
        {
            if ((p - Tavern).magnitude < 12f) return true;
            for (int i = 0; i + 1 < Trail.Length; i++)
            {
                var along = Trail[i + 1] - Trail[i];
                float t = Mathf.Clamp01(Vector3.Dot(p - Trail[i], along) / along.sqrMagnitude);
                if ((p - Trail[i] - along * t).magnitude < 3f) return true;
            }
            return false;
        }

        static void ForestLife()
        {
            var parent = Group("Forest life");
            foreach (var spot in Trail)
            {
                // Small and red, so that only someone who was told about them would follow them.
                var at = OnGround(spot + Vector3.right * 1.6f) + Vector3.up * 0.5f;
                Shape(PrimitiveType.Cylinder, "Red lamp", parent, at + Vector3.down * 0.25f, new Vector3(0.12f, 0.25f, 0.12f), Paint("Iron", Rgb(0x23282B)));
                Light(at + Vector3.up * 0.1f, Red, 0.2f, 0.9f, 4f);
            }
            TavernHouse(parent);

            StiltShepherd(parent, new Vector3(74f, 0f, 14f), new Vector3(104f, 0f, 20f), 0f);
            StiltShepherd(parent, new Vector3(82f, 0f, -10f), new Vector3(82f, 0f, -36f), 9f);
            StiltShepherd(parent, new Vector3(126f, 0f, 10f), new Vector3(122f, 0f, -14f), 20f);
        }

        static void TavernHouse(Transform parent)
        {
            var house = Group("Secret tavern", parent, OnGround(Tavern));
            var timber = Paint("Timber", Rgb(0x5B4130));
            var plaster = Paint("Plaster", Rgb(0xC9B594));
            Shape(PrimitiveType.Cube, "Floor", house, new Vector3(0f, 0.02f, 0f), new Vector3(12f, 0.12f, 9f), timber);
            Shape(PrimitiveType.Cube, "Ceiling", house, new Vector3(0f, 3.3f, 0f), new Vector3(12.4f, 0.2f, 9.4f), timber);
            Shape(PrimitiveType.Cube, "Back wall", house, new Vector3(0f, 1.6f, -4.5f), new Vector3(12f, 3.2f, 0.3f), plaster, true);
            foreach (float side in new[] { -1f, 1f })
            {
                Shape(PrimitiveType.Cube, "Side wall", house, new Vector3(6f * side, 1.6f, 0f), new Vector3(0.3f, 3.2f, 9.3f), plaster, true);
                Shape(PrimitiveType.Cube, "Front wall", house, new Vector3(3.6f * side, 1.6f, 4.5f), new Vector3(4.8f, 3.2f, 0.3f), plaster, true);
                Shape(PrimitiveType.Cube, "Door post", house, new Vector3(1.2f * side, 1.6f, 4.5f), new Vector3(0.22f, 3.2f, 0.4f), timber);
                Shape(PrimitiveType.Cube, "Window", house, new Vector3(3.8f * side, 1.7f, 4.67f), new Vector3(1.3f, 1f, 0.06f), Glow("TavernGlow", Amber, 0.35f));
                Shape(PrimitiveType.Cube, "Window bar", house, new Vector3(3.8f * side, 1.7f, 4.71f), new Vector3(0.07f, 1.1f, 0.06f), timber);
                Shape(PrimitiveType.Cube, "Window bar", house, new Vector3(3.8f * side, 1.7f, 4.71f), new Vector3(1.4f, 0.07f, 0.06f), timber);
            }
            Shape(PrimitiveType.Cube, "Lintel", house, new Vector3(0f, 2.85f, 4.5f), new Vector3(2.4f, 0.7f, 0.3f), timber);
            var top = Solid(roof, "Roof", house, new Vector3(0f, 3.4f, 0f), new Vector3(10.6f, 3.2f, 13.2f), Paint("Thatch", Rgb(0x6E5A3C)));
            top.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Light(house.position + new Vector3(0f, 2.5f, 5.1f), Red, 0.25f, 1f, 6f);

            Shape(PrimitiveType.Cube, "Bar", house, new Vector3(0f, 0.5f, -1.8f), new Vector3(7f, 1f, 0.8f), timber, true);
            Shape(PrimitiveType.Cube, "Cellar door", house, new Vector3(4.6f, 1.1f, -4.3f), new Vector3(1.3f, 2.2f, 0.12f), Paint("Wood", Rgb(0x9A7148)));
            Shape(PrimitiveType.Sphere, "Door knob", house, new Vector3(4.15f, 1.05f, -4.18f), Vector3.one * 0.12f, Paint("Brass", Rgb(0xC9A04A), 0.7f));
            Light(house.position + new Vector3(4.6f, 2.5f, -4.1f), Red, 0.15f, 0.9f, 3.5f);
            int[] glass = { 0x4E7D5B, 0xB23A48, 0xD9A441, 0x2F6690 };
            for (int shelf = 0; shelf < 2; shelf++)
            {
                float y = 1.5f + 0.7f * shelf;
                Shape(PrimitiveType.Cube, "Shelf", house, new Vector3(-1f, y, -4.2f), new Vector3(7f, 0.06f, 0.35f), timber);
                for (int i = 0; i < 16; i++)
                    Shape(PrimitiveType.Cylinder, "Bottle", house, new Vector3(-4.2f + 0.43f * i, y + 0.2f + 0.05f * (i % 3), -4.2f), new Vector3(0.12f, 0.17f + 0.05f * (i % 3), 0.12f),
                        Paint("Glass" + i % 4, Rgb(glass[i % 4]), 0.8f));
                for (int i = 0; i < 8; i++)
                    Light(house.position + new Vector3(-4f + 0.86f * i, y + 0.5f, -4f), i % 3 == 0 ? Red : Amber, 0.1f, 0.6f);
            }
            // Clear of the way from the door to the bar.
            var tables = new[] { new Vector3(-4.2f, 0f, 2.4f), new Vector3(-4.4f, 0f, -0.1f), new Vector3(4.2f, 0f, 1.6f) };
            for (int i = 0; i < 3; i++)
            {
                var at = tables[i];
                Shape(PrimitiveType.Cylinder, "Barrel", house, at + Vector3.up * 0.45f, new Vector3(0.9f, 0.45f, 0.9f), timber, true);
                Shape(PrimitiveType.Sphere, "Candle", house, at + Vector3.up * 1f, Vector3.one * 0.12f, Glow("LampGlow", Amber, 2f));
                Light(house.position + at + Vector3.up * 1f, Amber, 0.18f, 0.8f, 3.5f);
            }
            Light(house.position + new Vector3(-1.5f, 2.9f, -1.5f), Amber, 0.3f, 0.9f, 7f);
            Light(house.position + new Vector3(2f, 2.9f, 1f), Amber, 0.3f, 0.7f, 6f);
        }

        static void StiltShepherd(Transform parent, Vector3 from, Vector3 to, float startAt)
        {
            var man = Group("Man on stilts", parent, OnGround(from));
            Body(man, Vector3.up * 1.5f, Paint("Sheepskin", Rgb(0xCDBB98)), 0xD9A074, 0x2E2620);
            var walker = man.gameObject.AddComponent<StiltWalker>();
            walker.from = from;
            walker.to = to;
            walker.startAt = startAt;
            walker.leftLeg = Stilt(man, -0.16f);
            walker.rightLeg = Stilt(man, 0.16f);
            var lamp = new GameObject("Lantern light").AddComponent<Light>();
            lamp.transform.SetParent(man, false);
            lamp.transform.localPosition = new Vector3(0.6f, 2.4f, 0.5f);
            lamp.color = Amber;
            lamp.range = 8f;
            lamp.intensity = 1.3f;
            LampMesh("Stilt lamp " + startAt, new List<Lamp> { new Lamp { At = new Vector3(0.55f, 2.2f, 0.35f), Colour = Amber, Size = 0.3f, Brightness = 0.9f } }, man);
            foreach (var part in man.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
        }

        static Transform Stilt(Transform man, float x)
        {
            var hip = Group("Stilt", man, new Vector3(x, 2.1f, 0f));
            Shape(PrimitiveType.Cylinder, "Pole", hip, new Vector3(Mathf.Sign(x) * 0.1f, -1.05f, 0f), new Vector3(0.09f, 1.05f, 0.09f), Paint("Wood", Rgb(0x9A7148)));
            Shape(PrimitiveType.Cube, "Foot rest", hip, new Vector3(0f, -0.6f, 0f), new Vector3(0.24f, 0.06f, 0.34f), Paint("Wood", Rgb(0x9A7148)));
            return hip;
        }

        static void Boars(LevelController level)
        {
            var parent = Group("Wild boar");
            foreach (var spot in new[] { new Vector3(80f, 0f, 8f), new Vector3(90f, 0f, -12f), new Vector3(93f, 0f, 9f), new Vector3(118f, 0f, -24f), new Vector3(140f, 0f, 9f) })
            {
                var boar = Group("Boar", parent, OnGround(spot));
                boar.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
                float size = Range(0.85f, 1.15f);
                boar.localScale = Vector3.one * size;
                var hide = Paint("BoarHide", Rgb(0x4A3A2E));
                Shape(PrimitiveType.Sphere, "Body", boar, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 0.66f, 1.25f), hide);
                Shape(PrimitiveType.Sphere, "Shoulders", boar, new Vector3(0f, 0.66f, 0.25f), new Vector3(0.52f, 0.66f, 0.7f), hide);
                Shape(PrimitiveType.Sphere, "Head", boar, new Vector3(0f, 0.52f, 0.72f), new Vector3(0.36f, 0.38f, 0.6f), hide);
                Shape(PrimitiveType.Cylinder, "Snout", boar, new Vector3(0f, 0.47f, 0.98f), new Vector3(0.17f, 0.09f, 0.17f), Paint("Snout", Rgb(0x5E483C))).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (float x in new[] { -0.17f, 0.17f })
                {
                    foreach (float z in new[] { -0.38f, 0.38f })
                        Shape(PrimitiveType.Cylinder, "Leg", boar, new Vector3(x, 0.17f, z), new Vector3(0.11f, 0.17f, 0.11f), hide);
                    Solid(cone, "Ear", boar, new Vector3(x * 0.8f, 0.66f, 0.62f), new Vector3(0.12f, 0.2f, 0.1f), hide);
                    Solid(cone, "Tusk", boar, new Vector3(x * 0.65f, 0.44f, 0.95f), new Vector3(0.04f, 0.14f, 0.04f), Paint("White", Rgb(0xF5F1E8)));
                }
                // Eyes that catch the light.
                LampMesh("Boar eyes " + spot.x, new List<Lamp>
                {
                    new Lamp { At = new Vector3(-0.12f, 0.6f, 0.98f), Colour = Amber, Size = 0.05f, Brightness = 0.35f },
                    new Lamp { At = new Vector3(0.12f, 0.6f, 0.98f), Colour = Amber, Size = 0.05f, Brightness = 0.35f }
                }, boar);
                foreach (var part in boar.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                boar.gameObject.AddComponent<Boar>().level = level;
            }
        }
    }
}
