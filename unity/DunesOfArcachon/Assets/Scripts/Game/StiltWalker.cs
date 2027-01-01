using Dunes.World;
using UnityEngine;

namespace Dunes.Game
{
    /// <summary>A shepherd of the Landes, striding to and fro on stilts.</summary>
    public class StiltWalker : MonoBehaviour
    {
        public Vector3 from, to;
        public float speed = 1.6f, startAt;
        public Transform leftLeg, rightLeg;

        void Update()
        {
            float length = Vector3.Distance(from, to);
            float walked = startAt + Time.time * speed;
            bool back = Mathf.FloorToInt(walked / length) % 2 == 1;
            float t = walked % length / length;
            var at = Vector3.Lerp(from, to, back ? 1f - t : t);
            at.y = DuneShape.MeshHeight(at.x, at.z);
            transform.position = at;
            transform.rotation = Quaternion.LookRotation(back ? from - to : to - from);

            float swing = 14f * Mathf.Sin(walked * 2.2f);
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        }
    }
}
