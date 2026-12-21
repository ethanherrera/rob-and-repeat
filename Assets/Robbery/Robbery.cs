using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RobAndRepeat
{
    public sealed partial class Robbery : MonoBehaviour
    {
        const float SecondsPerStack = .75f;
        readonly Backpack bag = new();
        Store store;
        CharacterController player;
        float pitch = 7, yaw = 12, elapsed, warning;
        int taken, ignoreLookUntil;
        bool opened, focused, paused, finished, blocked;
        string message;

        void Start()
        {
            store = new Store();
            var body = new GameObject("Player");
            body.transform.SetPositionAndRotation(new Vector3(.53f,.01f,-3.45f), Quaternion.Euler(0,yaw,0));
            player = body.AddComponent<CharacterController>();
            player.height = 1.8f;
            player.center = Vector3.up * .91f;
            player.radius = .28f;
            player.stepOffset = .18f;
            transform.SetParent(player.transform);
            transform.localPosition = Vector3.up * 1.62f;
            transform.localRotation = Quaternion.Euler(pitch,0,0);
            GetComponent<Camera>().fieldOfView = 64;
            SetMenu(false);
        }

        void SetMenu(bool show)
        {
            paused = show;
            Time.timeScale = show ? 0 : 1;
            Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = show;
            // Locking the cursor can report a warp as a mouse delta on macOS.
            if (!show) ignoreLookUntil = Time.frameCount + 2;
            elapsed = 0;
            warning = 0;
            dragging = -1;
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            store?.Dispose();
        }

        void Update()
        {
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key == null || mouse == null) return;
            if (finished)
            {
                if (key.enterKey.wasPressedThisFrame) Restart();
                return;
            }
            if (key.tabKey.wasPressedThisFrame || (paused && key.escapeKey.wasPressedThisFrame))
            {
                SetMenu(!paused);
                return;
            }
            if (paused) return;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                elapsed = 0;
                if (mouse.leftButton.wasPressedThisFrame) SetMenu(false);
                return;
            }

            var delta = Time.frameCount <= ignoreLookUntil ? Vector2.zero : mouse.delta.ReadValue() * .105f;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -82, 82);
            player.transform.rotation = Quaternion.Euler(0,yaw,0);
            transform.localRotation = Quaternion.Euler(pitch,0,0);
            Vector3 move = new Vector3((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),0,
                (key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0));
            player.Move((player.transform.rotation * Vector3.ClampMagnitude(move,1)*3.1f
                + Vector3.down*2) * Time.deltaTime);

            Tick(Time.deltaTime, key.eKey.wasPressedThisFrame, key.eKey.isPressed);
        }

        internal void Tick(float dt, bool pressed, bool held)
        {
            if (paused || finished) return;
            warning -= dt;
            if (player.transform.position.z < -4.86f)
            {
                if (bag.Count > 0)
                {
                    finished = true;
                    SetMenu(true);
                    return;
                }
                player.Move(Vector3.forward * .42f);
                Notify("Take some cash first");
            }
            var ray = new Ray(transform.position, transform.forward);
            focused = store.Register.bounds.Contains(ray.origin)
                || (Physics.Raycast(ray, out var hit, 1.8f) && hit.collider == store.Register);
            if (!held || !focused) { elapsed = 0; blocked = false; }
            if (focused && pressed) opened = true;
            store.UpdateDrawer(opened, taken, dt);
            if (!opened || !focused || !held || taken >= 8 || blocked) return;
            if (!bag.FindSpace(out _))
            {
                Notify("No space in inventory");
                blocked = true;
                elapsed = 0;
                return;
            }
            elapsed += dt;
            if (elapsed < SecondsPerStack) return;
            elapsed -= SecondsPerStack;
            if (bag.Pack()) taken++;
            store.UpdateDrawer(true, taken, 0);
            if (taken == 8) elapsed = 0;
        }

        void Notify(string text) { message = text; warning = 1.75f; }
        void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
