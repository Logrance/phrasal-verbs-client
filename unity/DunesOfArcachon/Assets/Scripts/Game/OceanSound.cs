using System;
using UnityEngine;

namespace Dunes.Game
{
    /// <summary>
    /// The sound of waves, made from filtered noise, so no recording is needed. It sits on the audio
    /// listener and gets quieter as the player walks inland.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public class OceanSound : MonoBehaviour
    {
        public float shoreline = -124f, reach = 260f, loudness = 0.5f;

        volatile float gain;
        uint noise = 2463534242;
        double time;
        float low, lower;
        int rate = 48000;

        void Awake() { rate = AudioSettings.outputSampleRate; }

        void Update()
        {
            float near = Mathf.Clamp01(1f - (transform.position.x - shoreline) / reach);
            gain = loudness * near * near;
        }

        // Runs on the audio thread.
        void OnAudioFilterRead(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i += channels)
            {
                noise ^= noise << 13;
                noise ^= noise >> 17;
                noise ^= noise << 5;
                float white = noise / 2147483648f - 1f;
                time += 1.0 / rate;

                // Two slow swells that drift in and out of step, each rising fast and falling slowly.
                float swell = 0.25f + 0.5f * Wave(time / 8.3) + 0.35f * Wave(time / 12.7 + 0.4);
                low += (white - low) * (0.03f + 0.10f * swell);
                lower += (white - lower) * 0.008f;
                float sample = (low * swell + lower * 0.9f) * gain;
                for (int c = 0; c < channels; c++) data[i + c] += sample;
            }
        }

        static float Wave(double turns)
        {
            float t = (float)(turns - Math.Floor(turns));
            return t < 0.3f ? t / 0.3f : (1f - t) * (1f - t) / 0.49f;
        }
    }
}
