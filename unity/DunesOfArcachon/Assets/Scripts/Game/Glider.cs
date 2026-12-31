using UnityEngine;

namespace Dunes.Game
{
    /// <summary>Flies a paraglider in a slow circle.</summary>
    public class Glider : MonoBehaviour
    {
        public Vector3 centre;
        public float radius = 60f, degreesPerSecond = 6f, startAngle;

        void Update()
        {
            float a = (startAngle + Time.time * degreesPerSecond) * Mathf.Deg2Rad;
            transform.position = centre + new Vector3(Mathf.Cos(a) * radius, 3f * Mathf.Sin(a * 2f), Mathf.Sin(a) * radius);
            transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)));
        }
    }
}
