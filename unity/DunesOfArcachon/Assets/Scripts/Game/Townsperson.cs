using UnityEngine;

namespace Dunes.Game
{
    /// <summary>A character. The index picks their conversation from DunesLevel.Interactions.</summary>
    public class Townsperson : MonoBehaviour
    {
        public int index;
        public GameObject marker;
        public Transform head;

        Vector3 markerHome;

        void Awake() { markerHome = marker.transform.localPosition; }

        void Update()
        {
            marker.transform.localPosition = markerHome + Vector3.up * (0.15f * Mathf.Sin(Time.time * 3f));
        }

        public void LookAt(Vector3 point)
        {
            var flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
        }
    }
}
