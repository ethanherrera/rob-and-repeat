using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RobAndRepeat
{
    public sealed partial class Robbery : MonoBehaviour
    {
        float LootDuration => store.Directed ? .30f : .75f;
        const float WalkSpeed = 3.1f, SprintSpeed = 5.6f;
        const float CrouchFov = 62f, WalkFov = 64f, SprintFov = 74f;
        Camera view;
        WeaponView weapons;
        // The counter is 1.09 m tall. Leave 11 cm of clearance at the apex.
        const float JumpHeight = 1.2f, Gravity = 24f;
        const float StandingHeight = 1.8f, CrouchHeight = 1.2f, CrouchSpeed = 1.7f;
        const float JumpBuffer = .1f, GroundGrace = .08f;
        float verticalSpeed, jumpRemaining, graceRemaining;
        bool sprinting, crouched;
        Backpack bag = new();
        bool canCompliment, canThreaten;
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
            player.height = StandingHeight;
            player.center = Vector3.up * (StandingHeight * .5f + .01f);
            player.radius = .28f;
            player.stepOffset = .18f;
            transform.SetParent(player.transform);
            transform.localPosition = Vector3.up * 1.62f;
            transform.localRotation = Quaternion.Euler(pitch,0,0);
            view = GetComponent<Camera>();
            view.nearClipPlane = .03f;
            view.fieldOfView = WalkFov;
            var hand = new GameObject("Weapon View");
            hand.transform.SetParent(transform, false);
            weapons = hand.AddComponent<WeaponView>();
            hasFocus = Application.isFocused;
            SetMode(ScreenMode.Playing);
        }

        void SetMode(ScreenMode next)
        {
            mode = next;
            jumpRemaining = 0;
            sprinting = false;
            Time.timeScale = mode == ScreenMode.Playing ? 1 : 0;
            elapsed = warning = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        void OnApplicationFocus(bool active)
        {
            hasFocus = active;
            if (!active) { sprinting = false; jumpRemaining = 0; }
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
            if (store == null || !store.HasRegister || !store.Ready || store.Cashier == null || weapons == null)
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
            float eye = player.height - .18f;
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, Vector3.up * eye, 4f * Time.deltaTime);
            if (mode == ScreenMode.Playing && hasFocus)
            {
                // The first-person mesh is scaled into the camera for rendering. Use a
                // stable weapon point inside the player radius for cover and crouching.
                var gun = transform.position + transform.right * .10f +
                    transform.forward * .18f - Vector3.up * .23f;
                store.ObserveWeapon(weapons.HasGunEquipped, gun, Time.deltaTime);
            }
            // Match the subtle zoom to the camera's vertical crouch transition.
            float stance = Mathf.InverseLerp(CrouchHeight, StandingHeight, transform.localPosition.y + .18f);
            float target = sprinting ? SprintFov : Mathf.Lerp(CrouchFov, WalkFov, stance);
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

            if (key.digit1Key.wasPressedThisFrame) weapons.Select(false);
            else if (key.digit2Key.wasPressedThisFrame) weapons.Select(true);
            if (key.rKey.wasPressedThisFrame) weapons.Reload();
            UpdateAttack(mouse.rightButton.wasPressedThisFrame, mouse.leftButton.wasPressedThisFrame,
                mouse.leftButton.isPressed);

            var delta = Time.frameCount <= ignoreLookUntil ? Vector2.zero : mouse.delta.ReadValue() * .105f;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -82, 82);
            player.transform.rotation = Quaternion.Euler(0,yaw,0);
            transform.localRotation = Quaternion.Euler(pitch,0,0);
            Vector3 move = new Vector3((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),0,
                (key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0));
            bool toggleSprint = key.leftShiftKey.wasPressedThisFrame || key.rightShiftKey.wasPressedThisFrame;
            if (toggleSprint && move.z > 0) SetCrouch(false);
            else if (key.cKey.wasPressedThisFrame) SetCrouch(!crouched);
            if (move.z <= 0 || crouched) sprinting = false;
            else if (toggleSprint) sprinting = !sprinting;
            float speed = crouched ? CrouchSpeed : sprinting ? SprintSpeed : WalkSpeed;
            MovePlayer(player.transform.rotation * Vector3.ClampMagnitude(move,1) * speed,
                key.spaceKey.wasPressedThisFrame, Time.deltaTime);

            Tick(Time.deltaTime, key.eKey.wasPressedThisFrame, key.eKey.isPressed, key.fKey.wasPressedThisFrame);
        }

        void UpdateAttack(bool secondary, bool primary, bool held)
        {
            bool attacked = secondary ? weapons.Attack(true)
                : primary ? weapons.Attack(false)
                : held && weapons.TryFire();
            if (attacked) store.Cashier.Attacked();
        }

        void SetCrouch(bool low)
        {
            if (low == crouched) return;
            if (!low)
            {
                var head = player.transform.position + player.center +
                    Vector3.up * (player.height * .5f - player.radius);
                if (Physics.SphereCast(head, player.radius, Vector3.up, out _,
                    StandingHeight - CrouchHeight, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    return;
            }
            crouched = low;
            player.height = low ? CrouchHeight : StandingHeight;
            player.center = Vector3.up * (player.height * .5f + .01f);
        }

        void MovePlayer(Vector3 horizontal, bool jumpPressed, float dt)
        {
            if (jumpPressed) jumpRemaining = JumpBuffer;
            if (player.isGrounded && verticalSpeed <= 0)
                graceRemaining = GroundGrace;
            if (jumpRemaining > 0 && graceRemaining > 0)
            {
                SetCrouch(false);
                if (!crouched)
                {
                    verticalSpeed = Mathf.Sqrt(2 * Gravity * JumpHeight);
                    graceRemaining = jumpRemaining = 0;
                }
            }
            graceRemaining = Mathf.Max(0, graceRemaining - dt);
            jumpRemaining = Mathf.Max(0, jumpRemaining - dt);

            // Integrate displacement with the average velocity for this frame.
            float rise = (verticalSpeed - .5f * Gravity * dt) * dt;
            verticalSpeed -= Gravity * dt;
            var hits = player.Move(horizontal * dt + Vector3.up * rise);
            if ((hits & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            if ((hits & CollisionFlags.Below) != 0 && verticalSpeed < 0) verticalSpeed = -2f;
        }

        internal void Tick(float dt, bool pressed, bool held, bool threaten = false)
        {
            if (mode != ScreenMode.Playing) return;
            warning -= dt;
            if (player.transform.position.z < -4.86f)
            {
                SetMode(ScreenMode.Results);
                return;
            }
            var ray = new Ray(transform.position, transform.forward);
            bool targetingCashier = store.IsAimingAtCashier(ray);
            canCompliment = targetingCashier && store.Cashier.CanCompliment;
            canThreaten = targetingCashier && weapons.HasGunEquipped;
            opened |= store.DrawerOpened;
            if (threaten && canThreaten)
            {
                store.Threaten(taken);
                canThreaten = canCompliment = false;
                elapsed = 0;
            }
            else if (pressed && canCompliment)
            {
                store.Cashier.Talk();
                canCompliment = false;
            }
            else if (!opened && pressed && store.CanInteract(ray, false)) opened = true;
            store.UpdateDrawer(opened, taken, dt);
            focused = store.CanInteract(ray, opened);
            if (!held || !focused) { elapsed = 0; blocked = false; }
            if (!opened || !focused || !held || taken >= 8 || blocked) return;
            if (!bag.FindSpace(out _))
            {
                Notify("No space in inventory");
                blocked = true;
                elapsed = 0;
                return;
            }
            elapsed += dt;
            if (elapsed < LootDuration) return;
            if (store.Directed)
            {
                elapsed = 0;
                taken += bag.PackUpTo(store.CounterStacks);
                store.UpdateDrawer(true, taken, 0);
                focused = store.CashAvailable;
                if (focused)
                {
                    Notify("No space in inventory");
                    blocked = true;
                }
                return;
            }
            elapsed -= LootDuration;
            if (bag.Pack()) taken++;
            store.UpdateDrawer(true, taken, 0);
            if (taken == 8) elapsed = 0;
        }

        void Notify(string text) { message = text; warning = 1.75f; }
        void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
