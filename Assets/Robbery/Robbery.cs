using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RobAndRepeat
{
    public sealed partial class Robbery : MonoBehaviour
    {
        const float SecondsPerStack = .75f;
        const float WalkSpeed = 3.1f, SprintSpeed = 5.6f;
        const float WalkFov = 64f, SprintFov = 74f;
        Camera view;
        bool sprinting;
        Backpack bag = new();
        Store store;
        CharacterController player;
        float pitch = 7, yaw = 12, elapsed, warning;
        int taken, ignoreLookUntil;
        enum ScreenMode { Playing, Backpack, Pause, Results }
        ScreenMode mode;
        bool opened, focused, blocked, hasFocus;
        string message;

        void Start()
        {
            store = gameObject.AddComponent<Store>();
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
            view = GetComponent<Camera>();
            view.nearClipPlane = .03f;
            view.fieldOfView = WalkFov;
            hasFocus = Application.isFocused;
            SetMode(ScreenMode.Playing);
        }

        void SetMode(ScreenMode next)
        {
            mode = next;
            sprinting = false;
            Time.timeScale = mode == ScreenMode.Playing ? 1 : 0;
            elapsed = warning = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        void OnApplicationFocus(bool active)
        {
            hasFocus = active;
            if (!active) sprinting = false;
            if (player == null) return;
            elapsed = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        void ApplyCursor()
        {
            bool capture = hasFocus && mode == ScreenMode.Playing;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
            // Ignore synthetic deltas from recentering the macOS cursor.
            if (capture) ignoreLookUntil = Time.frameCount + 2;
        }

        void OnDisable()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnEnable()
        {
            // Start runs only once. Restore input and pause state after a script reload.
            if (player == null) return;
            if (store == null)
            {
                enabled = false;
                Restart();
                return;
            }
            hasFocus = Application.isFocused;
            view = GetComponent<Camera>();
            view.nearClipPlane = .03f;
            SetMode(mode);
        }

        void LateUpdate()
        {
            float target = sprinting ? SprintFov : WalkFov;
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, target, 45f * Time.unscaledDeltaTime);
        }

        void Update()
        {
            if (!hasFocus) return;
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key == null || mouse == null) return;
            if (mode == ScreenMode.Results)
            {
                if (key.enterKey.wasPressedThisFrame) Restart();
                return;
            }
            if (mode == ScreenMode.Backpack)
            {
                if (pendingDiscard >= 0)
                {
                    if (key.escapeKey.wasPressedThisFrame || key.tabKey.wasPressedThisFrame)
                        pendingDiscard = -1;
                    else if (key.qKey.wasPressedThisFrame)
                    {
                        bag.Discard(pendingDiscard);
                        pendingDiscard = -1;
                    }
                    return;
                }
                if (dragging < 0 && (key.qKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                {
                    pendingDiscard = HoveredStack();
                    return;
                }
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                SetMode(mode == ScreenMode.Playing ? ScreenMode.Pause : ScreenMode.Playing);
                return;
            }
            if (key.tabKey.wasPressedThisFrame && mode != ScreenMode.Pause)
            {
                SetMode(mode == ScreenMode.Backpack ? ScreenMode.Playing : ScreenMode.Backpack);
                return;
            }
            if (mode != ScreenMode.Playing) return;
            // The Editor can release the pointer independently of game input.
            if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
            {
                elapsed = 0;
                ApplyCursor();
                return;
            }

            var delta = Time.frameCount <= ignoreLookUntil ? Vector2.zero : mouse.delta.ReadValue() * .105f;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -82, 82);
            player.transform.rotation = Quaternion.Euler(0,yaw,0);
            transform.localRotation = Quaternion.Euler(pitch,0,0);
            Vector3 move = new Vector3((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),0,
                (key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0));
            if (move.z <= 0) sprinting = false;
            else if (key.leftShiftKey.wasPressedThisFrame || key.rightShiftKey.wasPressedThisFrame)
                sprinting = !sprinting;
            float speed = sprinting ? SprintSpeed : WalkSpeed;
            player.Move((player.transform.rotation * Vector3.ClampMagnitude(move,1)*speed
                + Vector3.down*2) * Time.deltaTime);

            Tick(Time.deltaTime, key.eKey.wasPressedThisFrame, key.eKey.isPressed);
        }

        internal void Tick(float dt, bool pressed, bool held)
        {
            if (mode != ScreenMode.Playing) return;
            warning -= dt;
            if (player.transform.position.z < -4.86f)
            {
                if (bag.Count > 0)
                {
                    SetMode(ScreenMode.Results);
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
