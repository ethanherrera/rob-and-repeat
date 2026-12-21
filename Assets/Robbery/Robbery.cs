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
        AudioSource bustedPolice;
        bool Busted => store && store.Arrest.Busted;
        JobGrade ResultGrade => new(JobHaul,store.PotentialLoot,Busted ? JobOutcome.Busted : JobOutcome.Escaped);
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
            if (Drop(bag.ItemAt(index)))
            {
                bag.Discard(index);
                if (garage) InventoryNotice("Dropped in garage");
            }
            else InventoryNotice("No room to drop here");
        }
        bool canCompliment, canThreaten;
        const float TieDuration=2f;
        Store.Witness tieTarget;
        float tieElapsed;
        AudioSource zipSound;

        void ResetTie()
        {
            tieTarget=null;
            tieElapsed=0;
        }
        Store store;
        Garage garage;
        GameSaveData career;
        StashScreen stash;
        string garagePrompt;
        CharacterController player;
        float pitch = 2, yaw = 20.4f, elapsed, warning;
        int taken, ignoreLookUntil;
        enum ScreenMode { Playing, Backpack, Pause, Results, Brief, Stash, SaveGame, ConfirmExit, Robme }
        ScreenMode mode;
        DroppedItem[] exitDrops;
        bool waitForExitReentry;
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
            LoadNotifications();
            cameraLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(CameraKey,.5f));
            menuLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(MenuSensitivityKey,.5f));
            shopMusic = SceneMusic.PlayLoop(gameObject, titleScreen || garage ? "Audio/GarageMusic" : "Audio/CornerStoreMusic");
            menuClick = SpatialSound.Attach(gameObject, "Audio/MenuClick");
            menuClick.spatialBlend = 0f;
            if (titleScreen) return;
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
            if (garage)
            {
                foreach (var drop in career.garageDrops) DroppedItem.Restore(player,drop);
                career.garageDrops.Clear();
            }
            hasFocus = Application.isFocused;
            SetMode(ScreenMode.Playing);
        }

        void SetMode(ScreenMode next)
        {
            ResetTie();
            if (next==ScreenMode.Robme) { product=0; deliveredUntil=0; }
            if (mode != next && mode != ScreenMode.Results && next != ScreenMode.Results && menuClick)
                menuClick.Play();
            if (store) store.ReleasePile();
            if (store && next!=ScreenMode.Playing) store.StopDial();
            SetPickTurning(false);
            activeLock=null;
            if (settingsOpen) CloseSettings();
            controlsOpen = false;
            menuPointer = next == ScreenMode.Stash ? new Vector2(-110,0) : Vector2.zero;
            pressedButton = null;
            selectedItem = 0;
            if (next == ScreenMode.Pause) ResetPauseMenu();
            if (next == ScreenMode.Playing) backdrop.Release();
            else if (!backdrop.Ready && !backdrop.Capturing) StartCoroutine(backdrop.Capture());
            mode = next;
            noticeUntil = 0;
            if (next == ScreenMode.SaveGame) OpenSaveSlots();
            motion.ClearJump();
            sprinting = false;
            Time.timeScale = mode == ScreenMode.Playing ? 1 : 0;
            elapsed = warning = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        void OnApplicationFocus(bool active)
        {
            if (!active) SetPickTurning(false);
            hasFocus = active;
            ResetTie();
            if (!active && store) store.StopDial();
            if (!active) stash?.CancelDrag();
            pressedButton = null;
            if (!active) { sprinting = false; motion.ClearJump(); }
            if (!titleScreen && player == null) return;
            elapsed = 0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        bool capturePending, waitForMouseRelease;
        bool PointerCaptured => !capturePending && Cursor.lockState == CursorLockMode.Locked && !Cursor.visible;

        void ApplyCursor()
        {
            capturePending = hasFocus && !PointerCaptured;
            if (hasFocus)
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
            SetPickTurning(false);
            if (store) store.StopDial();
            if (bustedPolice) bustedPolice.Stop();
            if (titleShade) Destroy(titleShade);
            stash?.Close();
            bag.DuffleFilled -= PlayDuffleFull;
            travel?.Release();
            backdrop.Release();
            if (pointerIcon) Destroy(pointerIcon);
            if (heldFill) Destroy(heldFill);
            if (weaponHudFill) Destroy(weaponHudFill);
            if (spareFill) Destroy(spareFill);
            if (weapons) weapons.Impact -= ResolveImpact;
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnEnable()
        {
            if (titleScreen) { OpenTitle(); return; }
            garage = GetComponentInParent<Garage>();
            duffleIcon = Resources.Load<Texture2D>("JobUI/Duffle");
            if (player == null)
            {
                career = GameSession.Current;
                // A job owns a working copy until the player extracts.
                bag = garage ? career.inventory.pack :
                    JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(career.inventory.pack));
                startingCash = bag.Value;
            }
            else
            {
                if (career?.inventory?.pack == null) career = GameSession.Current;
                else GameSession.Reattach(career);
                if (garage) career.inventory.pack = bag;
            }
            if (garage)
            {
                career.IssueSpare();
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
            if (titleScreen || travel.Loading) return;
            float eye = player.height - .18f;
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, Vector3.up * eye, 4f * Time.deltaTime);
            if (store && mode == ScreenMode.Playing && hasFocus)
            {
                store.ObserveWeapon(weapons.HasGunEquipped, WeaponPosition, Time.deltaTime);
                if (Busted)
                {
                    bag.DuffleFilled-=PlayDuffleFull;
                    bag=career.inventory.pack;
                    bag.DuffleFilled+=PlayDuffleFull;
                    ShowResults();
                    return;
                }
                // Resolve extraction after this frame's detection and arrest checks.
                if (!store.AtExit(player.transform.position)) waitForExitReentry=false;
                else if (!waitForExitReentry && !store.ExitBlocked) RequestExit();
            }
            // Match the subtle zoom to the camera's vertical crouch transition.
            float stance = Mathf.InverseLerp(CrouchHeight, StandingHeight, transform.localPosition.y + .18f);
            float target = sprinting ? SprintFov : Mathf.Lerp(CrouchFov, WalkFov, stance);
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, target, 45f * Time.unscaledDeltaTime);
        }

        void Update()
        {
            if (changingScene) return;
            if (!titleScreen && travel.Loading) { travel.Tick(); return; }
            if (!hasFocus) return;
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key == null || mouse == null) return;
#if UNITY_EDITOR
            if (store && key.f3Key.wasPressedThisFrame) showTactics=!showTactics;
#endif
            if (!PointerCaptured)
            {
                CapturePointer();
                if (!key.escapeKey.wasPressedThisFrame && !key.tabKey.wasPressedThisFrame) return;
            }
            HandleInput(key,mouse);
        }

        void HandleInput(Keyboard key,Mouse mouse)
        {
            // Advance exactly once for every menu, including nested dialogs and the computer.
            if (titleScreen || mode != ScreenMode.Playing) UpdateMenuPointer(mouse);
            if (titleScreen) { UpdateTitle(key,mouse); return; }
            if (activeLock!=null && mode==ScreenMode.Playing) { UpdateLock(key,mouse); return; }
            if (mode == ScreenMode.Brief)
            {
                if (key.escapeKey.wasPressedThisFrame) ResumeGarage();
                else if (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame)
                    RequestExit();
                return;
            }
            if (mode == ScreenMode.ConfirmExit)
            {
                if (key.escapeKey.wasPressedThisFrame) CancelExit();
                else if (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame) ConfirmExit();
                return;
            }
            if (mode == ScreenMode.Results)
            {
                if (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame) LeaveResults(true);
                else if (key.rKey.wasPressedThisFrame) LeaveResults(false);
                return;
            }
            if (mode == ScreenMode.Stash)
            {
                stash.Tick(key, mouse, menuPointer);
                if (!stash.Open) ResumeGarage();
                return;
            }
            if (mode == ScreenMode.Robme)
            {
                UpdateRobme(key,mouse);
                return;
            }
            if (mode == ScreenMode.SaveGame)
            {
                UpdateSaveGame(key,mouse);
                return;
            }
            if (mode == ScreenMode.Pause) { UpdatePauseMenu(key,mouse); return; }
            if (mode == ScreenMode.Backpack)
            {
                var command=InventoryInput.Read(key,mouse,pendingDiscard>=0);
                if (pendingDiscard>=0)
                {
                    if (command==InventoryCommand.Confirm) bag.Discard(pendingDiscard);
                    if (command is InventoryCommand.Confirm or InventoryCommand.Close) pendingDiscard=-1;
                    return;
                }
                if (HandleDrag(mouse,command)) return;
                switch (command)
                {
                    case InventoryCommand.Close: SetMode(ScreenMode.Playing); break;
                    case InventoryCommand.Rotate: RotateStack(ActiveItem()); break;
                    case InventoryCommand.Discard:
                        pendingDiscard=mouse.rightButton.wasPressedThisFrame ? HoveredStack() : ActiveItem();
                        break;
                    case InventoryCommand.Drop:
                    case InventoryCommand.Transfer:
                        int index=ActiveItem();
                        if (index<0) return;
                        if (command==InventoryCommand.Drop) DropItem(index);
                        else TransferCash(index);
                        break;
                }
                return;
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                SetMode(mode == ScreenMode.Playing ? ScreenMode.Pause : ScreenMode.Playing);
                return;
            }
            if (key.tabKey.wasPressedThisFrame && mode != ScreenMode.Pause)
            {
                SetMode(ScreenMode.Backpack);
                return;
            }
            if (mode != ScreenMode.Playing) return;
            weapons.ReadSelection(key);
            if (key.rKey.wasPressedThisFrame) weapons.Reload();
            var delta = Time.frameCount <= ignoreLookUntil ? Vector2.zero : mouse.delta.ReadValue() * (.105f * Sensitivity(cameraLevel));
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
            if (hitPerson) canCompliment = canThreaten = false;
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

        void RequestExit()
        {
            if (travel.Loading || mode == ScreenMode.ConfirmExit) return;
            exitDrops = System.Array.FindAll(FindObjectsByType<DroppedItem>(),
                drop => drop.gameObject.scene == gameObject.scene);
            if (exitDrops.Length == 0) FinishExit();
            else SetMode(ScreenMode.ConfirmExit);
        }

        void CancelExit()
        {
            exitDrops = null;
            // The street exit is automatic. Let the player walk back out of its radius.
            waitForExitReentry = !garage;
            SetMode(ScreenMode.Playing);
        }

        void ConfirmExit()
        {
            if (mode != ScreenMode.ConfirmExit || travel.Loading) return;
            foreach (var drop in exitDrops)
            {
                if (!drop) continue;
                drop.gameObject.SetActive(false);
                Destroy(drop.gameObject);
            }
            FinishExit();
        }

        void FinishExit()
        {
            exitDrops = null;
            if (garage)
            {
                career.garageDrops.Clear();
                travel.Begin(false);
                return;
            }
            career.inventory.pack = bag;
            ShowResults();
        }

        void ShowResults()
        {
            if (Busted)
            {
                bustedPolice=SpatialSound.Attach(gameObject,"Audio/BustedPolice");
                bustedPolice.spatialBlend=0;
                if (bustedPolice.clip) bustedPolice.Play();
            }
            StartCoroutine(PlayExitMusic());
            SetMode(ScreenMode.Results);
        }

        void LeaveResults(bool toGarage)
        {
            if (bustedPolice) bustedPolice.Stop();
            travel.Begin(toGarage);
        }

        bool Drop(ItemInstance item)
        {
            if (store) return store.Drop(player,item);
            var model = DroppedItem.GarageModel(item);
            return model && DroppedItem.TryDrop(player,item,model);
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
                stash.Show(career.inventory);
                SetMode(ScreenMode.Stash);
            }
            else if (garage.IsComputer(hit.collider))
            {
                garagePrompt = "Use computer";
                if (interact)
                {
                    deliveredUntil = 0;
                    SetMode(ScreenMode.Robme);
                }
            }
            else if (garage.IsTypewriter(hit.collider))
            {
                garagePrompt = "Save game";
                if (interact) SetMode(ScreenMode.SaveGame);
            }
            else if (garage.IsExit(hit.collider))
            {
                garagePrompt = "Leave garage";
                if (interact) SetMode(ScreenMode.Brief);
            }
        }

        void CollectPickup()
        {
            if (bag.Receive(pickup.Content))
            {
                PlayPickup(pickup.transform.position);
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
                pickup = null;
                warning = 0;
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
            var ray = new Ray(transform.position, transform.forward);
            pickup = null;
            if (Physics.Raycast(ray,out var hit,2.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                hit.collider.TryGetComponent(out pickup);
            var previousOffice = office;
            office = store.UpdateOffice(ray,pressed,dt,player);
            if (pressed && office is Store.OfficeTarget.PickDoor or Store.OfficeTarget.PickSafe)
            {
                if (bag.PickCount>0)
                {
                    activeLock=store.Puzzle(office);
                    activeLock.Begin();
                    coreRotation=90f*activeLock.Step/activeLock.Length;
                    nextTick=missUntil=0;
                    lastLight=-1;
                    ResetTie();
                    elapsed=warning=0;
                    sprinting=false;
                    motion.ClearJump();
                    store.ReleasePile();
                }
                else Notify("Lockpick required");
            }
            var target = office == Store.OfficeTarget.None ? store.Target(ray) : null;
            canCompliment = target!=null && target.Actor==store.Cashier && store.Cashier.CanCompliment;
            canThreaten = target!=null && !target.Restrained && weapons.HasGunEquipped;
            if (target!=tieTarget || !held || threaten) ResetTie();
            if (target!=null && target.Activity==Store.WitnessActivity.Surrendered &&
                hit.collider==target.Body && hit.distance<=2f && !threaten && hasFocus)
            {
                tieTarget=target;
                if (held && bag.ZipTieIndex>=0)
                {
                    tieElapsed+=dt;
                    if (tieElapsed>=TieDuration && target.Restrain(bag))
                    {
                        ResetTie();
                        canThreaten=false;
                        if (!zipSound) zipSound=SpatialSound.Attach(gameObject,"Audio/DuffleFull");
                        zipSound.spatialBlend=0;
                        zipSound.Play();
                    }
                }
            }
            else ResetTie();
            bool wasOpen = opened;
            opened |= store.DrawerOpened;
            if (threaten && canThreaten)
            {
                store.Threaten(target,taken);
                canThreaten = canCompliment = false;
                elapsed = 0;
            }
            else if (pressed && canCompliment)
            {
                store.Cashier.Talk();
                canCompliment = false;
            }
            else if (target==null && !opened && pressed && store.CanInteract(ray, false, out _))
            {
                opened = true;
                store.RegisterOpened();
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
            if (target!=null)
            {
                focused=targetingPile=blocked=false;
                elapsed=0;
                store.ReleasePile();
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
