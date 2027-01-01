using System;

namespace Dunes.World
{
    /// <summary>
    /// The ground, as a formula. East (+x) is the car park and pine forest, x = 0 is the crest,
    /// west (-x) is the long slope to the beach and the sea at y = 0. The real dune is about three
    /// times as high; it is scaled down so that the walk takes a few minutes.
    /// </summary>
    public static class DuneShape
    {
        public const float CrestHeight = 30f, ForestFloor = 2f, StepsBottomX = 55f, GridStep = 4f;

        public static float Height(float x, float z)
        {
            float crest = CrestHeight + 2.5f * Sin(z * 0.021f) + 1.2f * Sin(z * 0.053f + 1f);
            if (x >= StepsBottomX)
                return ForestFloor + 0.5f * Sin(x * 0.11f) * Sin(z * 0.09f) * Smooth((x - StepsBottomX) / 10f) * Smooth((95f - x) / 10f);
            if (x >= 0f)
                return Mix(crest, ForestFloor, Smooth(x / StepsBottomX));
            if (x >= -120f)
            {
                float down = Smooth((-x - 6f) / 114f);
                float ripples = 0.35f * Sin(x * 0.16f + 1.5f * Sin(z * 0.03f)) * 4f * down * (1f - down);
                return Mix(crest, 0.5f, down) + ripples;
            }
            return Mix(0.5f, -4f, Smooth((-x - 120f) / 50f));
        }

        /// <summary>
        /// The height of the ground mesh, which is flat between grid points. Use this to stand
        /// things on the ground; Height alone can be 10 cm off on the curved parts.
        /// </summary>
        public static float MeshHeight(float x, float z)
        {
            float west = (float)Math.Floor(x / GridStep) * GridStep, south = (float)Math.Floor(z / GridStep) * GridStep;
            float u = (x - west) / GridStep, v = (z - south) / GridStep;
            float a = Height(west, south), b = Height(west + GridStep, south);
            float d = Height(west, south + GridStep), e = Height(west + GridStep, south + GridStep);
            return u + v <= 1f ? a + u * (b - a) + v * (d - a) : e + (1f - u) * (d - e) + (1f - v) * (b - e);
        }

        static float Mix(float a, float b, float t) { return a + (b - a) * t; }
        static float Sin(float a) { return (float)Math.Sin(a); }

        static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }
    }
}
