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

            float side = Key(KeyCode.D, KeyCode.RightArrow) - Key(KeyCode.A, KeyCode.LeftArrow);
            float ahead = Key(KeyCode.W, KeyCode.UpArrow) - Key(KeyCode.S, KeyCode.DownArrow);
            var move = Vector3.ClampMagnitude(transform.right * side + transform.forward * ahead, 1f);
            move *= Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;

            fall = body.isGrounded ? -4f : fall - 20f * Time.deltaTime;
            body.Move((move + Vector3.up * fall) * Time.deltaTime);
        }

        /// <summary>Turns the player towards a point, so that the character is in view.</summary>
        public void Face(Vector3 point)
        {
            var flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.LookRotation(flat);
            pitch = 6f; // Puts the person's face above the conversation panel.
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        static float Key(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f; }
    }
}
