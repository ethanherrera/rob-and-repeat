using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RobAndRepeat
{
    public sealed partial class Robbery : MonoBehaviour
    {
        Store.OfficeTarget office;
        bool targetingSafe => office == Store.OfficeTarget.Cash;
        bool targetingPile;
        float LootDuration => targetingPile ? .15f : .75f;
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
        DroppedItem pickup;
        string inventoryNotice;
        float noticeUntil;

        void InventoryNotice(string text)
        {
            inventoryNotice = text;
            noticeUntil = Time.unscaledTime + 1.5f;
        }

        void DropItem(int index)
        {
            bool duffle = bag.IsDuffle(index);
            if (store.Drop(player,duffle,duffle ? bag.StoredAt(index) : Backpack.StackValue))
                bag.Discard(index);
            else InventoryNotice("No room to drop here");
        }
        bool canCompliment, canThreaten;
        Store store;
        CharacterController player;
        float pitch = 2, yaw = 20.4f, elapsed, warning;
        int taken, ignoreLookUntil;
        enum ScreenMode { Playing, Backpack, Pause, Results }
        ScreenMode mode;
        bool enteredShop, opened, focused, blocked, hasFocus;
        string message;

        const string MusicKey = "Audio.Music";
        const float MusicGain = .125f;
        float MusicLevel
        {
            get => shopMusic.volume / MusicGain;
            set => shopMusic.volume = Mathf.Clamp01(value) * MusicGain;
        }
        AudioSource pickupSound, registerSound, shopMusic;
        bool musicInside;

        void UpdateShopMusic(Vector3 position)
        {
            bool salesFloor = Mathf.Abs(position.x) < 4.8f && Mathf.Abs(position.z) < 4.8f;
            bool officeInterior = position.x >= 2.18f && position.x <= 5.98f &&
                position.z >= 4.8f && position.z <= 8.6f;
            if (salesFloor) enteredShop = true;
            bool inside = salesFloor || officeInterior;
            if (inside == musicInside) return;
            musicInside = inside;
            if (inside && shopMusic.clip) shopMusic.Play();
            else shopMusic.Stop();
        }

        void PlayPickup(Vector3 position)
        {
            pickupSound.Stop();
            pickupSound.transform.position = position;
            pickupSound.Play();
        }

        void Start()
        {
            shopMusic = gameObject.AddComponent<AudioSource>();
            shopMusic.playOnAwake = false;
            shopMusic.loop = true;
            shopMusic.spatialBlend = 0f;
            MusicLevel = PlayerPrefs.GetFloat(MusicKey, .5f);
            shopMusic.clip = Resources.Load<AudioClip>("Audio/CornerStoreMusic");
            bag.AddDuffle(0);
            store = gameObject.AddComponent<Store>();
            pickupSound = SpatialSound.Attach(new GameObject("Pickup sound"), "Audio/ItemPickup");
            registerSound = SpatialSound.Attach(store.RegisterSpeaker, "Audio/RegisterOpen");
            var body = new GameObject("Player");
            body.transform.SetPositionAndRotation(new Vector3(-1.75f,.01f,-9.5f), Quaternion.Euler(0,yaw,0));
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
            weapons.Impact += ResolveImpact;
            hasFocus = Application.isFocused;
            SetMode(ScreenMode.Playing);
        }

        void SetMode(ScreenMode next)
        {
            if (store) store.ReleasePile();
            if (settingsOpen) CloseSettings();
            controlsOpen = false;
            menuPointer = Vector2.zero;
            pressedButton = null;
            selectedItem = 0;
            if (next == ScreenMode.Playing) ReleaseBackdrop();
            else if (!backdrop && !capturing) StartCoroutine(CaptureBackdrop());
            mode = next;
            noticeUntil = 0;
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
            pressedButton = null;
            if (!active) { sprinting = false; jumpRemaining = 0; }
            if (player == null) return;
            elapsed = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        bool capturePending, waitForMouseRelease;
        bool PointerCaptured => !capturePending && Cursor.lockState == CursorLockMode.Locked && !Cursor.visible;

        void ApplyCursor()
        {
            capturePending = hasFocus && mode != ScreenMode.Results && !PointerCaptured;
            if (hasFocus && mode != ScreenMode.Results)
            {
                ignoreLookUntil = Time.frameCount + 1;
                // Keep the lock across menu transitions. Only recapture after focus loss.
                Cursor.visible = false;
                waitForMouseRelease = true;
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void CapturePointer()
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            capturePending = false;
            waitForMouseRelease = true;
            elapsed = 0;
            // Ignore synthetic deltas from recentering the macOS cursor.
            ignoreLookUntil = Time.frameCount + 2;
        }

        void OnDisable()
        {
            ReleaseBackdrop();
            if (pointerIcon) Destroy(pointerIcon);
            if (heldFill) Destroy(heldFill);
            if (spareFill) Destroy(spareFill);
            if (weapons) weapons.Impact -= ResolveImpact;
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnEnable()
        {
            if (shopMusic) MusicLevel = PlayerPrefs.GetFloat(MusicKey, .5f);
            // Start runs only once. Restore input and pause state after a script reload.
            if (player == null) return;
            if (store == null || !store.HasRegister || !store.Ready || store.Cashier == null || weapons == null)
            {
                enabled = false;
                Restart();
                return;
            }
            weapons.Impact += ResolveImpact;
            hasFocus = Application.isFocused;
            view = GetComponent<Camera>();
            view.nearClipPlane = .03f;
            SetMode(mode);
        }

        // The first-person mesh is compressed into the camera. Sight tests use
        // a stable weapon point inside the player capsule for both weapon types.
        Vector3 WeaponPosition => transform.position + transform.right * .10f +
            transform.forward * .18f - Vector3.up * .23f;

        void LateUpdate()
        {
            float eye = player.height - .18f;
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, Vector3.up * eye, 4f * Time.deltaTime);
            if (mode == ScreenMode.Playing && hasFocus)
                store.ObserveWeapon(weapons.HasGunEquipped, WeaponPosition, Time.deltaTime);
            // Match the subtle zoom to the camera's vertical crouch transition.
            float stance = Mathf.InverseLerp(CrouchHeight, StandingHeight, transform.localPosition.y + .18f);
            float target = sprinting ? SprintFov : Mathf.Lerp(CrouchFov, WalkFov, stance);
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, target, 45f * Time.unscaledDeltaTime);
        }

        void Update()
        {
            if (!hasFocus) return;
            if (mode == ScreenMode.Results && (Cursor.lockState != CursorLockMode.None || !Cursor.visible))
                ApplyCursor();
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key == null || mouse == null) return;
            if (mode == ScreenMode.Results)
            {
                if (key.enterKey.wasPressedThisFrame) Restart();
                return;
            }
            if (!PointerCaptured)
            {
                CapturePointer();
                if (!key.escapeKey.wasPressedThisFrame && !key.tabKey.wasPressedThisFrame) return;
            }
            if (mode != ScreenMode.Playing) UpdateMenuPointer(mouse);
            if (settingsOpen) UpdateVolumeSliders(mouse);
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
                if (HandleDrag(mouse,key)) return;
                if (key.gKey.wasPressedThisFrame || key.eKey.wasPressedThisFrame)
                {
                    int index = ActiveItem();
                    if (index < 0) return;
                    if (key.gKey.wasPressedThisFrame) DropItem(index);
                    else TransferCash(index);
                    return;
                }
                if (key.qKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
                {
                    pendingDiscard = mouse.rightButton.wasPressedThisFrame ? HoveredStack() : ActiveItem();
                    return;
                }
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                if (settingsOpen) { CloseSettings(); return; }
                if (controlsOpen) { controlsOpen = false; return; }
                SetMode(mode == ScreenMode.Playing ? ScreenMode.Pause : ScreenMode.Playing);
                return;
            }
            if (key.tabKey.wasPressedThisFrame && mode != ScreenMode.Pause)
            {
                SetMode(mode == ScreenMode.Backpack ? ScreenMode.Playing : ScreenMode.Backpack);
                return;
            }
            if (mode != ScreenMode.Playing) return;
            if (key.digit1Key.wasPressedThisFrame) weapons.Select(false);
            else if (key.digit2Key.wasPressedThisFrame) weapons.Select(true);
            if (key.rKey.wasPressedThisFrame) weapons.Reload();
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

            // A click used to resume or finish a drag must not fire a held weapon.
            if (waitForMouseRelease)
                waitForMouseRelease = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
            else
                UpdateAttack(mouse.rightButton.wasPressedThisFrame, mouse.leftButton.wasPressedThisFrame,
                    mouse.leftButton.isPressed);
            Tick(Time.deltaTime, key.eKey.wasPressedThisFrame, key.eKey.isPressed, key.fKey.wasPressedThisFrame);
        }

        void UpdateAttack(bool secondary, bool primary, bool held)
        {
            bool attacked = secondary ? weapons.Attack(true)
                : primary ? weapons.Attack(false)
                : held && weapons.TryFire();
            if (attacked) store.ReactToAttack(weapons.HasGunEquipped, WeaponPosition);
        }

        void ResolveImpact(StrikeKind strike)
        {
            if (mode != ScreenMode.Playing) return;
            bool hitPerson = store.Strike(new Ray(transform.position, transform.forward), strike, out bool hitSurface);
            if (!hitPerson && !hitSurface && (strike == StrikeKind.Swing || strike == StrikeKind.Stab))
                weapons.PlayKnifeMiss();
            if (store.Health.Dead) canCompliment = canThreaten = false;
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
            var position = player.transform.position;
            UpdateShopMusic(position);
            if (store.AtExit(position))
            {
                SetMode(ScreenMode.Results);
                return;
            }
            var ray = new Ray(transform.position, transform.forward);
            pickup = null;
            if (Physics.Raycast(ray,out var hit,2.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                hit.collider.TryGetComponent(out pickup);
            var previousOffice = office;
            office = store.UpdateOffice(ray,pressed,dt,player);
            bool targetingCashier = office == Store.OfficeTarget.None && store.IsAimingAtCashier(ray);
            canCompliment = targetingCashier && store.Cashier.CanCompliment;
            canThreaten = targetingCashier && weapons.HasGunEquipped;
            bool wasOpen = opened;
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
            else if (!opened && pressed && store.CanInteract(ray, false, out _))
            {
                opened = true;
                store.AlarmCashier();
            }
            if (opened && !wasOpen) registerSound.Play();
            store.UpdateDrawer(opened, taken, dt);
            if (pickup)
            {
                focused = targetingPile = canCompliment = canThreaten = blocked = false;
                elapsed = 0;
                store.ReleasePile();
                if (!pressed) return;
                if (pickup.IsDuffle ? bag.AddDuffle(pickup.Cash) : bag.Pack())
                {
                    PlayPickup(pickup.transform.position);
                    pickup.gameObject.SetActive(false);
                    Destroy(pickup.gameObject);
                    pickup = null;
                    warning = 0;
                }
                else Notify("No space in inventory");
                return;
            }
            bool previousPile = targetingPile;
            targetingPile = false;
            focused = targetingSafe || (office == Store.OfficeTarget.None && store.CanInteract(ray, opened, out targetingPile));
            if (office != previousOffice) { elapsed = warning = 0; blocked = false; }
            if (targetingPile != previousPile) { elapsed = 0; blocked = false; }
            if (!held || !focused || !targetingPile) store.ReleasePile();
            if (!held || !focused) { elapsed = 0; blocked = false; }
            if ((!opened && !targetingSafe) || !focused || !held || LootEmpty || blocked) return;
            if (!bag.CanPack)
            {
                Notify("No space in inventory");
                blocked = true;
                elapsed = 0;
                return;
            }
            elapsed += dt;
            if (elapsed < LootDuration) return;
            elapsed -= LootDuration;
            if (!bag.Pack()) return;
            PlayPickup(store.CashPosition(targetingSafe, targetingPile, taken));
            if (targetingSafe)
            {
                store.TakeSafeStack();
                if (store.SafeEmpty) elapsed = 0;
                return;
            }
            taken++;
            if (targetingPile) store.CollectCounterStack();
            store.UpdateDrawer(true, taken, 0);
            if (targetingPile && !store.CashAvailable) focused = false;
            if (!focused || LootEmpty) elapsed = 0;
        }

        bool LootEmpty => targetingSafe ? store.SafeEmpty : !targetingPile && taken + store.CounterStacks >= 8;

        void Notify(string text) { message = text; warning = 1.75f; }
        void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
