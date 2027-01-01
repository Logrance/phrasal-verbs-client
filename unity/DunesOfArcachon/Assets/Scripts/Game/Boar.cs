using Dunes.World;
using UnityEngine;

namespace Dunes.Game
{
    /// <summary>A wild boar. It wanders near its home, and runs from a player who carries the lantern.</summary>
    public class Boar : MonoBehaviour
    {
        public LevelController level;
        public float wander = 9f, walkSpeed = 1.1f, runSpeed = 7f, sight = 12f;

        Vector3 home, goal;
        float wait;

        void Start()
        {
            home = goal = transform.position;
            wait = Random.Range(0f, 4f);
        }

        void Update()
        {
            var away = transform.position - level.player.transform.position;
            away.y = 0f;
            bool scared = level.HasLantern && away.magnitude < sight;
            if (scared) goal = transform.position + away.normalized * 6f;
            else if ((goal - transform.position).sqrMagnitude < 0.3f || (goal - home).magnitude > wander)
            {
                wait -= Time.deltaTime;
                if (wait > 0f) return;
                wait = Random.Range(1f, 5f);
                var spot = Random.insideUnitCircle * wander;
                goal = home + new Vector3(spot.x, 0f, spot.y);
            }

            var step = goal - transform.position;
            step.y = 0f;
            if (step.sqrMagnitude < 0.01f) return;
            var turn = Quaternion.LookRotation(step);
            transform.rotation = Quaternion.Slerp(transform.rotation, turn, 6f * Time.deltaTime);
            var next = transform.position + transform.forward * ((scared ? runSpeed : walkSpeed) * Time.deltaTime);
            next.y = DuneShape.MeshHeight(next.x, next.z);
            transform.position = next;
            goal.y = next.y;
        }
    }
}
