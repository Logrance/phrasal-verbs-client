using UnityEngine;

namespace Dunes.Game
{
    /// <summary>Flies an airliner in low over the airfield, then out over the sea, again and again.</summary>
    public class LowPass : MonoBehaviour
    {
        public Vector3 from, low, to;
        public float seconds = 34f, pause = 10f, startAt;

        void Update()
        {
            float t = Mathf.Min((Time.time + startAt) % (seconds + pause) / seconds, 1f);
            transform.position = At(t);
            transform.rotation = Quaternion.LookRotation(At(t + 0.01f) - At(t));
        }

        /// <summary>A curve that passes through "low" halfway.</summary>
        public Vector3 At(float t)
        {
            var bend = 2f * low - 0.5f * (from + to);
            return (1f - t) * (1f - t) * from + 2f * t * (1f - t) * bend + t * t * to;
        }
    }
}
