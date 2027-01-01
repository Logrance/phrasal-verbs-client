using UnityEngine;

namespace Dunes.Game
{
    /// <summary>First-person walking: WASD or arrow keys, mouse to look, Shift to run.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerWalker : MonoBehaviour
    {
        public Camera view;
        public float walkSpeed = 6f, runSpeed = 11f, lookSpeed = 2f;

        CharacterController body;
        float pitch, fall;
        bool frozen;

        /// <summary>True on the big wheel: the player can look round but not walk.</summary>
        public bool Seated { get; set; }

        public bool Frozen
        {
            get { return frozen; }
            set
            {
                frozen = value;
                Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = value;
            }
        }

        void Awake() { body = GetComponent<CharacterController>(); }

        void Update()
        {
            if (frozen) return;
            if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0)) Frozen = false;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                transform.Rotate(0f, Input.GetAxis("Mouse X") * lookSpeed, 0f);
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSpeed, -75f, 75f);
                view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            if (Seated) return;
            float side = Key(KeyCode.D, KeyCode.RightArrow) - Key(KeyCode.A, KeyCode.LeftArrow);
            float ahead = Key(KeyCode.W, KeyCode.UpArrow) - Key(KeyCode.S, KeyCode.DownArrow);
            var move = Vector3.ClampMagnitude(transform.right * side + transform.forward * ahead, 1f);
            move *= Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;

            fall = body.isGrounded ? -4f : fall - 20f * Time.deltaTime;
            body.Move((move + Vector3.up * fall) * Time.deltaTime);
        }

        /// <summary>Runs one frame's distance towards a point, bumping into things as a player would.</summary>
        public void RunTowards(Vector3 point)
        {
            var step = point - transform.position;
            step.y = 0f;
            if (step.sqrMagnitude < 0.01f) return;
            Turn(Quaternion.LookRotation(step).eulerAngles.y, 0f);
            body.Move(step.normalized * (runSpeed * Time.deltaTime));
        }

        /// <summary>Turns the player towards someone, with their face above the conversation panel.</summary>
        public void Face(Vector3 head)
        {
            var flat = head - view.transform.position;
            float rise = flat.y;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) return;
            Turn(Quaternion.LookRotation(flat).eulerAngles.y, 6f - Mathf.Atan2(rise, flat.magnitude) * Mathf.Rad2Deg);
        }

        public void Turn(float heading, float down)
        {
            transform.rotation = Quaternion.Euler(0f, heading, 0f);
            pitch = down;
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Puts the player somewhere else. The controller would otherwise undo the move.</summary>
        public void MoveTo(Vector3 place)
        {
            body.enabled = false;
            transform.position = place;
            body.enabled = !Seated;
            fall = 0f;
        }

        static float Key(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f; }
    }
}
