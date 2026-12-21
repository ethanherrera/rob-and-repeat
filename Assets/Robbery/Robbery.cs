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
        const float CrouchFov = 62f, WalkFov = 64f, SprintFov = 74f;
        Camera view;
        WeaponView weapons;
        const float StandingHeight = 1.8f, CrouchHeight = 1.2f, CrouchSpeed = 1.7f;
        internal bool TryStandForJump()
        {
            SetCrouch(false);
            return !crouched;
        }

        PlayerMotion motion;
        bool sprinting, crouched;
        Backpack bag = new();
        int startingCash;
        // Tick runs only during active shop play. The receipt retains this scene's final time.
        double robberySeconds;
        int JobHaul => bag.Value - startingCash;
        JobGrade ResultGrade => new(JobHaul,store.PotentialLoot);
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
            if (Drop(duffle,duffle ? bag.StoredAt(index) : Backpack.StackValue))
            {
                bag.Discard(index);
                if (garage) InventoryNotice("Pick up before leaving");
            }
            else InventoryNotice("No room to drop here");
        }
        bool canCompliment, canThreaten;
        Store store;
        Garage garage;
        GarageInventory homeInventory;
        StashScreen stash;
        string garagePrompt;
        CharacterController player;
        float pitch = 2, yaw = 20.4f, elapsed, warning;
        int taken, ignoreLookUntil;
        enum ScreenMode { Playing, Backpack, Pause, Results, Brief, Stash }
        ScreenMode mode;
        JobTravel travel;
        bool enteredShop, opened, focused, blocked, hasFocus;
        string message;

        float MusicLevel
        {
            get => shopMusic.volume / SceneMusic.Gain;
            set => shopMusic.volume = Mathf.Clamp01(value) * SceneMusic.Gain;
        }
        AudioSource pickupSound, registerSound, shopMusic, menuClick;

        System.Collections.IEnumerator PlayExitMusic()
        {
            bool passed = ResultGrade.Passed;
            shopMusic.Stop();
            shopMusic.loop = false;
            shopMusic.clip = Resources.Load<AudioClip>(passed ? "Audio/ExitWithCash" : "Audio/ExitEmpty");
            if (!shopMusic.clip) yield break;

            float level = shopMusic.volume * (passed ? 1.2f : .9f);
            shopMusic.volume = level;
            shopMusic.Play();
            // Results freeze game time. Fade before scene unload even on an early replay.
            float departure = 1f;
            while (shopMusic.isPlaying)
            {
                if (travel.Loading)
                    departure = Mathf.MoveTowards(departure, 0f, Time.unscaledDeltaTime / .5f);
                float tail = Mathf.Clamp01((shopMusic.clip.length - shopMusic.time) / .6f);
                shopMusic.volume = level * Mathf.SmoothStep(0f, 1f, Mathf.Min(tail, departure));
                if (departure <= 0f) { shopMusic.Stop(); yield break; }
                yield return null;
            }
        }

        void PlayPickup(Vector3 position)
        {
            pickupSound.Stop();
            pickupSound.transform.position = position;
            pickupSound.Play();
        }

        void Start()
        {
            shopMusic = SceneMusic.PlayLoop(gameObject, garage ? "Audio/GarageMusic" : "Audio/CornerStoreMusic");
            menuClick = SpatialSound.Attach(gameObject, "Audio/MenuClick");
            menuClick.spatialBlend = 0f;
            pickupSound = SpatialSound.Attach(new GameObject("Pickup sound"), "Audio/ItemPickup");
            if (garage)
            {
                player = garage.GetComponent<CharacterController>();
                yaw = player.transform.eulerAngles.y;
                pitch = Mathf.DeltaAngle(0,transform.localEulerAngles.x);
            }
            else
            {
                store = gameObject.AddComponent<Store>();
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
            }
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
            if (garage && mode == ScreenMode.Backpack && next != mode) homeInventory.Save();
            if (mode != next && mode != ScreenMode.Results && next != ScreenMode.Results && menuClick)
                menuClick.Play();
            if (store) store.ReleasePile();
            if (settingsOpen) CloseSettings();
            controlsOpen = false;
            menuPointer = Vector2.zero;
            pressedButton = null;
            selectedItem = 0;
            if (next == ScreenMode.Playing) backdrop.Release();
            else if (!backdrop.Ready && !backdrop.Capturing) StartCoroutine(backdrop.Capture());
            mode = next;
            noticeUntil = 0;
            motion.ClearJump();
            sprinting = false;
            Time.timeScale = mode == ScreenMode.Playing ? 1 : 0;
            elapsed = warning = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        void OnApplicationFocus(bool active)
        {
            hasFocus = active;
            if (!active) stash?.CancelDrag();
            pressedButton = null;
            if (!active) { sprinting = false; motion.ClearJump(); }
            if (player == null) return;
            elapsed = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        bool capturePending, waitForMouseRelease;
        bool PointerCaptured => !capturePending && Cursor.lockState == CursorLockMode.Locked && !Cursor.visible;

        void ApplyCursor()
        {
            bool native = mode == ScreenMode.Results || mode == ScreenMode.Brief;
            capturePending = hasFocus && !native && !PointerCaptured;
            if (hasFocus && !native)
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
            if (garage && mode == ScreenMode.Backpack) homeInventory?.Save();
            stash?.Close();
            bag.DuffleFilled -= PlayDuffleFull;
            travel?.Release();
            backdrop.Release();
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
            garage = GetComponentInParent<Garage>();
            duffleIcon = Resources.Load<Texture2D>("JobUI/Duffle");
            if (player == null)
            {
                var inventory = GarageInventory.Load();
                if (garage) homeInventory = inventory;
                bag = inventory.pack;
                startingCash = bag.Value;
            }
            if (garage)
            {
                homeInventory ??= GarageInventory.Load();
                homeInventory.pack = bag;
                stash = new StashScreen(new InteractionUI(),Drop,() => PlayPickup(transform.position),PlayDuffleFull);
                if (mode == ScreenMode.Stash) mode = ScreenMode.Playing;
            }
            bag.DuffleFilled += PlayDuffleFull;
            travel = new JobTravel(GetComponent<Camera>(), garage != null);
            if (shopMusic) MusicLevel = SceneMusic.SavedLevel;
            // Start runs only once. Restore input and pause state after a script reload.
            if (player == null) return;
            if ((!garage && (store == null || !store.HasRegister || !store.Ready || store.Cashier == null)) || weapons == null)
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
            if (travel.Loading) return;
            float eye = player.height - .18f;
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, Vector3.up * eye, 4f * Time.deltaTime);
            if (store && mode == ScreenMode.Playing && hasFocus)
                store.ObserveWeapon(weapons.HasGunEquipped, WeaponPosition, Time.deltaTime);
            // Match the subtle zoom to the camera's vertical crouch transition.
            float stance = Mathf.InverseLerp(CrouchHeight, StandingHeight, transform.localPosition.y + .18f);
            float target = sprinting ? SprintFov : Mathf.Lerp(CrouchFov, WalkFov, stance);
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, target, 45f * Time.unscaledDeltaTime);
        }

        void Update()
        {
            if (travel.Loading) { travel.Tick(); return; }
            if (!hasFocus) return;
            if (mode == ScreenMode.Results && (Cursor.lockState != CursorLockMode.None || !Cursor.visible))
                ApplyCursor();
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key == null || mouse == null) return;
            if (mode == ScreenMode.Brief)
            {
                if (key.escapeKey.wasPressedThisFrame) ResumeGarage();
                else if (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame) travel.Begin(false);
                return;
            }
            if (mode == ScreenMode.Results)
            {
                if (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame) travel.Begin(true);
                else if (key.rKey.wasPressedThisFrame) travel.Begin(false);
                return;
            }
            if (!PointerCaptured)
            {
                CapturePointer();
                if (!key.escapeKey.wasPressedThisFrame && !key.tabKey.wasPressedThisFrame) return;
            }
            if (mode == ScreenMode.Stash)
            {
                stash.Tick(key, mouse, Time.frameCount > ignoreLookUntil);
                if (!stash.Open) ResumeGarage();
                return;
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
                if (key.rKey.wasPressedThisFrame) { RotateStack(ActiveItem()); return; }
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
            else if (key.digit3Key.wasPressedThisFrame) weapons.PutAway();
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
            float speed = crouched ? CrouchSpeed : sprinting ? PlayerMotion.SprintSpeed : PlayerMotion.WalkSpeed;
            motion.Move(player, player.transform.rotation * Vector3.ClampMagnitude(move,1) * speed,
                key.spaceKey.wasPressedThisFrame, Time.deltaTime, this, crouched, sprinting);

            // A click used to resume or finish a drag must not fire a held weapon.
            if (waitForMouseRelease)
                waitForMouseRelease = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
            else
                UpdateAttack(mouse.rightButton.wasPressedThisFrame, mouse.leftButton.wasPressedThisFrame,
                    mouse.leftButton.isPressed);
            if (garage) TickGarage(key.eKey.wasPressedThisFrame);
            else Tick(Time.deltaTime, key.eKey.wasPressedThisFrame, key.eKey.isPressed, key.fKey.wasPressedThisFrame);
        }

        void UpdateAttack(bool secondary, bool primary, bool held)
        {
            bool attacked = secondary ? weapons.Attack(true)
                : primary ? weapons.Attack(false)
                : held && weapons.TryFire();
            if (attacked && store) store.ReactToAttack(weapons.HasGunEquipped, WeaponPosition);
        }

        void ResolveImpact(StrikeKind strike)
        {
            if (mode != ScreenMode.Playing) return;
            if (garage)
            {
                if (strike == StrikeKind.Swing || strike == StrikeKind.Stab) weapons.PlayKnifeMiss();
                return;
            }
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

        void ResumeGarage() => SetMode(ScreenMode.Playing);

        bool Drop(bool duffle, int cash)
        {
            if (store) return store.Drop(player,duffle,cash);
            var model = duffle ? Resources.Load<GameObject>("CompactDuffle").transform :
                Resources.Load<GameObject>("CornerShop").transform.Find("Bundle0");
            return model && DroppedItem.TryDrop(player,duffle,cash,model);
        }

        void TickGarage(bool interact)
        {
            warning -= Time.deltaTime;
            garagePrompt = null;
            pickup = null;
            if (!Physics.Raycast(transform.position,transform.forward,out var hit,2.35f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
            if (hit.collider.TryGetComponent(out pickup))
            {
                if (interact) CollectPickup();
                return;
            }
            if (garage.IsChest(hit.collider))
            {
                garagePrompt = "Open stash";
                if (!interact) return;
                stash.Show(homeInventory);
                SetMode(ScreenMode.Stash);
            }
            else if (garage.IsExit(hit.collider))
            {
                garagePrompt = "Leave garage";
                if (interact) SetMode(ScreenMode.Brief);
            }
        }

        void CollectPickup()
        {
            if (pickup.IsDuffle ? bag.AddDuffle(pickup.Cash) : bag.Pack())
            {
                PlayPickup(pickup.transform.position);
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
                pickup = null;
                warning = 0;
                homeInventory?.Save();
            }
            else Notify("No space in inventory");
        }

        internal void Tick(float dt, bool pressed, bool held, bool threaten = false)
        {
            if (mode != ScreenMode.Playing) return;
            robberySeconds += dt;
            warning -= dt;
            var position = player.transform.position;
            if (Mathf.Abs(position.x) < 4.8f && Mathf.Abs(position.z) < 4.8f) enteredShop = true;
            if (store.AtExit(position))
            {
                var inventory = GarageInventory.Load();
                inventory.pack = bag;
                inventory.Save();
                StartCoroutine(PlayExitMusic());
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
            if (opened && !wasOpen) registerSound.PlayOneShot(registerSound.clip, .9f);
            store.UpdateDrawer(opened, taken, dt);
            if (pickup)
            {
                focused = targetingPile = canCompliment = canThreaten = blocked = false;
                elapsed = 0;
                store.ReleasePile();
                if (!pressed) return;
                CollectPickup();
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

        bool LootEmpty => targetingSafe ? store.SafeEmpty : !targetingPile && taken + store.CounterStacks >= store.RegisterStacks;

        void Notify(string text) { message = text; warning = 1.75f; }
        void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
