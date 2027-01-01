using UnityEngine;

namespace Dunes.Game
{
    /// <summary>Turns the big wheel and keeps its cabins hanging upright.</summary>
    public class BigWheel : MonoBehaviour
    {
        public float degreesPerSecond = 4f;
        public Transform[] cabins;

        void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, 0f, 0f, Space.Self);
            foreach (var cabin in cabins) cabin.rotation = Quaternion.identity;
        }
    }
}
