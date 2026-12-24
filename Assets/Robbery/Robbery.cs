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
        readonly PlayerStamina stamina = new();
        bool sprinting, crouched;
        Backpack bag = new();
        ItemInstance jobMagazine;
        PistolAmmo ammo;
        readonly Withdrawal withdrawal=new();
        int startingCash;
        // Tick runs only during active shop play. The receipt retains this scene's final time.
        double robberySeconds;
        RaidFacts facts;
        int JobHaul => bag.LootValue - startingCash;
        AudioSource bustedPolice;
        JobOutcome outcome;
        int PotentialLoot => district ? district.PotentialLoot : store.PotentialLoot;
        JobGrade ResultGrade => new(JobHaul,PotentialLoot,outcome);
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

        void ResetTie()
        {
            tieTarget?.CancelRestraint();
            tieTarget=null;
            tieElapsed=0;
        }
        Store store;
        MissionBend district;
        internal float GroundSpeed(bool draggingBody,bool crouching,bool sprint)
        {
            float speed=draggingBody ? 1.6f : crouching ? CrouchSpeed : sprint ? stamina.SprintSpeed : PlayerMotion.WalkSpeed;
            return speed*PlayerMotion.SpeedScale(district);
        }
        Garage garage;
        GameSaveData career;
        StashScreen stash;
        Garage.Interaction garageFocus;
        string garagePrompt => garageFocus switch
        {
            Garage.Interaction.Collection => "View collection",
            Garage.Interaction.Stash => "Open stash",
            Garage.Interaction.Computer => "Use computer",
            Garage.Interaction.Save => "Save game",
            Garage.Interaction.Exit => "Leave garage",
            _ => null
        };
        CharacterController player;
        float recoil, recoilVelocity;
        float pitch = 2, yaw = 20.4f, elapsed, warning;
        int taken, ignoreLookUntil;
        enum ScreenMode { Playing, Backpack, Pause, Results, Brief, Stash, SaveGame, ConfirmExit, Robme, Map }
        ScreenMode mode;
        DroppedItem[] exitDrops;
        bool waitForExitReentry;
        JobTravel travel;
        bool enteredShop, opened, focused, blocked, hasFocus;
        string message;

        SceneMusic.AlternatingLoops districtMusic;
        float MusicLevel
        {
            get => districtMusic?.Level ?? shopMusic.volume / SceneMusic.Gain;
            set
            {
                if (districtMusic != null) districtMusic.Level = value;
                else shopMusic.volume = Mathf.Clamp01(value) * SceneMusic.Gain;
            }
        }
        AudioSource pickupSound, shopMusic, menuClick;

        System.Collections.IEnumerator PlayExitMusic()
        {
            bool passed = ResultGrade.Passed || facts?.chapterCompleted==true;
            if (districtMusic!=null)
            {
                districtMusic.Stop();
                shopMusic.volume=districtMusic.Level*SceneMusic.Gain;
                districtMusic=null;
            }
            shopMusic.Stop();
            shopMusic.loop = false;
            var result = passed ? Cue.ExitWithCash : Cue.ExitEmpty;
            shopMusic.clip = result.Clip();
            if (!shopMusic.clip) yield break;

            float level = shopMusic.volume * result.Gain();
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

        InventoryActions inventoryActions;

        void PlayItem(Cue cue, Vector3? position = null)
        {
            if (cue == Cue.Silent) return;
            pickupSound.Stop();
            pickupSound.spatialBlend = position.HasValue ? 1f : 0f;
            if (position.HasValue) pickupSound.transform.position = position.Value;
            var clip = cue.Clip();
            if (clip) pickupSound.PlayOneShot(clip, cue.Gain());
        }

        void Start()
        {
            DisplaySettings.ConfigureCamera(GetComponent<Camera>());
            LoadNotifications();
            cameraLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(CameraKey,.5f));
            menuLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(MenuSensitivityKey,.5f));
            var music = titleScreen || garage ? Cue.GarageMusic : Cue.MissionBendMusic;
            shopMusic = SceneMusic.PlayLoop(gameObject, music);
            if (music == Cue.MissionBendMusic)
                districtMusic = new SceneMusic.AlternatingLoops(shopMusic, Cue.MissionBendSolo);
            menuClick = SpatialSound.Attach(gameObject, Cue.MenuClick);
            if (titleScreen) return;
            pickupSound = SpatialSound.Attach(new GameObject("Pickup sound"));
            if (garage)
            {
                player = garage.GetComponent<CharacterController>();
                yaw = player.transform.eulerAngles.y;
                pitch = Mathf.DeltaAngle(0,transform.localEulerAngles.x);
            }
            else
            {
                if (GameSession.Selected==GameSession.Job.MissionBend)
                {
                    district=gameObject.AddComponent<MissionBend>();
                    yaw=Quaternion.LookRotation(district.Extraction-district.Spawn).eulerAngles.y;
                    Landmarks[ExitRow]=(district.ExitName,Plan(district.Extraction));
                }
                store = district ? district.BuildShops() : gameObject.AddComponent<Store>();
                var body = new GameObject("Player");
                body.transform.SetPositionAndRotation(district ? district.WorldPoint(district.Spawn)+Vector3.up*.15f : new Vector3(-1.75f,.01f,-9.5f), Quaternion.Euler(0,yaw,0));
                player = body.AddComponent<CharacterController>();
                player.height = StandingHeight;
                player.center = Vector3.up * (StandingHeight * .5f + .01f);
                player.radius = .28f;
                player.stepOffset = .18f;
                if(district)district.PlaceCounterStock(player);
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
            weapons.Ammo=ammo;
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
            if(next==ScreenMode.Brief) GameSession.Selected=GameSession.Job.MissionBend;
            garageFocus=Garage.Interaction.None;
            bankView=bankFocus=null;
            CloseJewelry();
            ResetBodyAction();
            if (next!=ScreenMode.Stash || garage) EnterTutorialScreen(next);
            if (next!=ScreenMode.Pause && next!=ScreenMode.Playing) currentTip=Lesson.None;
            if (next!=ScreenMode.Robme) browsingGuide=manual=false;
            StopJewelry();
            ResetTie();
            if (store)
            {
                if (next==ScreenMode.Results) store.StopTaser();
                else store.PauseTaser(next!=ScreenMode.Playing || !hasFocus);
            }
            if (next==ScreenMode.Robme) { product=bagChoice=peptide=0; shotChoice=false; browsingPeptides=false; ResetOffer(); fence=null; fenceReceipt=null; }
            if (mode != next && mode != ScreenMode.Results && next != ScreenMode.Results &&
                (next!=ScreenMode.Stash || garage) && menuClick)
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
            if (next == ScreenMode.Playing) fromCabinet=false;
            mode = next;
            SyncAdrenalineBlur();
            if (mode == ScreenMode.Playing || FullscreenActivity!=null) backdrop.Release();
            else if (!backdrop.Ready && !backdrop.Capturing) StartCoroutine(backdrop.Capture());
            medicine?.Cancel();
            withdrawal.Cancel();
            if (next==ScreenMode.Results) StopHealthAudio();
            else SyncHeartbeat();
            noticeUntil = 0;
            if (next == ScreenMode.SaveGame) OpenSaveSlots();
            motion.ClearJump();
            sprinting = false;
            Time.timeScale = mode == ScreenMode.Playing ? 1 : 0;
#if UNITY_EDITOR || DEBUG
            if(mode==ScreenMode.Playing) Time.timeScale=debug.Rate;
#endif
            elapsed = warning = 0;
            weaponDrag=0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        void OnApplicationFocus(bool active)
        {
            if (!active) { ResetBodyAction(); SetPickTurning(false); }
            hasFocus = active;
            SyncHeartbeat();
            if (!active) StopJewelry();
            if (store) store.PauseTaser(!active || mode!=ScreenMode.Playing);
            ResetTie();
            if (!active && store) store.StopDial();
            if (!active) { CancelJewelPress(); stash?.CancelDrag(); medicine?.Cancel(); withdrawal.Cancel(); }
            pressedButton = null;
            if (!active) { sprinting = false; motion.ClearJump(); }
            if (!titleScreen && player == null) return;
            elapsed = 0;
            weaponDrag=0;
            dragging = pendingDiscard = -1;
            ApplyCursor();
        }

        bool capturePending, waitForMouseRelease;
        bool PointerCaptured => !capturePending && Cursor.lockState == CursorLockMode.Locked && !Cursor.visible;

        void ApplyCursor()
        {
#if UNITY_EDITOR || DEBUG
            if(consoleOpen) { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; return; }
#endif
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
            if(RaidFacts.Active==facts) RaidFacts.Active=null;
#if UNITY_EDITOR || DEBUG
            if(typing!=null) typing.onTextInput-=TypeChar;
            typing=null;consoleOpen=false;
            if(DebugSettings.Current==debug) DebugSettings.Current=null;
#endif
            if (adrenalineBlur && effectCamera) SyncAdrenalineBlur();
            ResetBodyAction();
            ResetTie();
            StopHealthAudio();
            StopJewelry();
            SetPickTurning(false);
            if (store) { store.StopDial(); store.StopTaser(); }
            if (bustedPolice) bustedPolice.Stop();
            if (titleShade) Destroy(titleShade);
            stash?.Close();
            bag.DuffleFilled -= PlayDuffleFull;
            travel?.Release();
            backdrop.Release();
            if (pointerIcon) Destroy(pointerIcon);
            if (heldFill) Destroy(heldFill);
            if (damageEdges) Destroy(damageEdges);
            if (damageArc) Destroy(damageArc);
            if (stunGlow) Destroy(stunGlow);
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
            inventoryActions = new InventoryActions(cue => PlayItem(cue));
            garage = GetComponentInParent<Garage>();
            duffleIcon = Resources.Load<Texture2D>("JobUI/Duffle");
            if (player == null)
            {
                career = GameSession.Current;
                // A job owns a working copy until the player extracts.
                bag = garage ? career.inventory.pack :
                    JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(career.inventory.pack));
                if (!garage) jobMagazine=career.equippedMagazine==null ? null :
                    JsonUtility.FromJson<ItemInstance>(JsonUtility.ToJson(career.equippedMagazine));
                startingCash = bag.LootValue;
            }
            else
            {
                if (career?.inventory?.pack == null) career = GameSession.Current;
                else GameSession.Reattach(career);
#if UNITY_EDITOR || DEBUG
                career.DebugTainted|=blockedBeforeReload;
#endif
                if (garage) career.inventory.pack = bag;
            }
            RaidFacts.Active=facts=garage ? null : facts??new RaidFacts(career.progress);
            ammo=new PistolAmmo(bag,garage ? career.equippedMagazine : jobMagazine, magazine =>
            {
                if (garage) career.equippedMagazine=magazine;
                else jobMagazine=magazine;
            });
            if (garage) career.IssueSpare();
            medicine=new MedicineHold(this);
            stash = new StashScreen(new InteractionUI(),Drop,inventoryActions,PlayDuffleFull,medicine) { Inspect=InspectJewelry };
            if (mode == ScreenMode.Stash) mode = ScreenMode.Playing;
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
            weapons.Ammo=ammo;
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

        internal void MovementSound(Store.SoundEvent sound)
        {
            if (store) store.EmitSound(sound,transform.parent.position);
        }

        void AdvanceEncounter(float dt)
        {
            if (district) district.AdvanceBank(dt);
#if UNITY_EDITOR || DEBUG
            if(debug.Freeze) { store.Status.Advance(dt); return; }
#endif
            if (district) district.TickOtherAlarms(dt);
            bool wasStunned=Stunned;
            bool tampering=activeLock!=null || bankView?.kind is MissionBend.Fixture.Relay or MissionBend.Fixture.Door;
            store.ObserveWeapon(weapons.ThreatWeapon,WeaponPosition,dt,tampering);
            if (!wasStunned && Stunned) InterruptForStun();
        }

        void LateUpdate()
        {
#if UNITY_EDITOR || DEBUG
            if(consoleOpen) return;
#endif
            if (titleScreen || travel.Loading) return;
            if (mode == ScreenMode.Playing && hasFocus)
            {
                TickVitals(Time.deltaTime);
                if (stamina.Exhausted) sprinting = false;
            }
            float eye = Mathf.Max(player.height-.18f,player.height*.81f);
            if (Stunned) eye=Mathf.Min(eye,.94f);
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, Vector3.up * eye, 4f * Time.deltaTime);
            if (store && mode == ScreenMode.Playing && hasFocus)
            {
                AdvanceEncounter(Time.deltaTime);
                if (mode!=ScreenMode.Playing) return;
                if (store.Arrest.Busted)
                {
                    EndJob(JobOutcome.Busted);
                    return;
                }
                // Resolve extraction after this frame's detection and arrest checks.
                bool atExit=district ? district.AtExit(district.CityPoint(player.transform.position)) : store.AtExit(player.transform.position);
                if (!atExit) waitForExitReentry=false;
                else if (!waitForExitReentry && !store.ExitBlocked) RequestExit();
            }
            // Match the subtle zoom to the camera's vertical crouch transition.
            float stance = Mathf.InverseLerp(CrouchHeight, StandingHeight, transform.localPosition.y + .18f);
            float target = sprinting ? SprintFov : Mathf.Lerp(CrouchFov, WalkFov, stance);
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, target, 45f * Time.unscaledDeltaTime);
        }

        void Update()
        {
            if(facts!=null && store && !facts.settled)
            {
                facts.heat|=store.Dispatch.Heat!=Crime.None;
                facts.officeVisited|=store.InMarketOffice(player.transform.position);
            }
            districtMusic?.Advance(Time.unscaledDeltaTime, store && store.Dispatch.Heat != Crime.None);
            if (changingScene) return;
            if (!titleScreen && travel.Loading) { travel.Tick(); return; }
            if (!hasFocus) return;
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key == null || mouse == null) return;
#if UNITY_EDITOR || DEBUG
            if (!titleScreen && (Application.isEditor || Debug.isDebugBuild) && ConsoleInput(key)) return;
#endif
#if UNITY_EDITOR
            if (store && key.f3Key.wasPressedThisFrame) showTactics=!showTactics;
#endif
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if ((key.leftCommandKey.isPressed || key.rightCommandKey.isPressed) && key.fKey.wasPressedThisFrame)
            {
                DisplaySettings.Change(0,1);
                PlayerPrefs.Save();
                return;
            }
#endif
            if (!PointerCaptured)
            {
                CapturePointer();
                if (!key.escapeKey.wasPressedThisFrame && !key.tabKey.wasPressedThisFrame) return;
            }
            HandleInput(key,mouse);
            if (!titleScreen && !district && !travel.Loading) TickTutorial(key);
        }

        void HandleInput(Keyboard key,Mouse mouse)
        {
            // Advance exactly once for every menu, including nested dialogs and the computer.
            if (titleScreen || mode != ScreenMode.Playing) UpdateMenuPointer(mouse);
            if (titleScreen) { UpdateTitle(key,mouse); return; }
#if UNITY_EDITOR
            if (store && mode==ScreenMode.Playing && key.f8Key.wasPressedThisFrame)
            {
                TakeDamage(25,transform.position+transform.right);
                if (Health==0) return;
            }
#endif
            if (Stunned && mode==ScreenMode.Playing)
            {
                if (key.escapeKey.wasPressedThisFrame) { SetMode(ScreenMode.Pause); return; }
                motion.Move(player,Vector3.zero,false,Time.deltaTime,this,crouched,false);
                Tick(Time.deltaTime,false,false);
                return;
            }
            if (bankView!=null && mode==ScreenMode.Playing) { UpdateBank(key,mouse); return; }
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
            if (mode is ScreenMode.Stash or ScreenMode.Backpack)
            {
                if (jewelGrid!=null) { UpdateJewelry(key,mouse); return; }
                if (manual)
                {
                    if (key.f1Key.wasPressedThisFrame || key.tabKey.wasPressedThisFrame) manual=false;
                    else UpdateGuide(key,mouse);
                    return;
                }
                if (key.f1Key.wasPressedThisFrame && !mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame &&
                    pendingDiscard<0 && dragging<0 && weaponDrag==0)
                {
                    OpenGuide(true);
                    guideIndex=garage && mode==ScreenMode.Stash ? GuidePages.Stash : GuidePages.Backpack;
                    return;
                }
            }
            if (mode == ScreenMode.Stash)
            {
                int before=garage?0:bag.Value;
                stash.Tick(key, mouse, menuPointer);
                if(!garage && facts!=null) facts.picked+=Mathf.Max(0,bag.Value-before);
                if (!stash.Open)
                {
                    waitForInteractRelease=true;
                    if(returnToRewards)
                    {
                        returnToRewards=false;
                        SetMode(ScreenMode.Pause);
                        OpenJournal(Journal.Rewards);
                    }
                    else SetMode(ScreenMode.Playing);
                }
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
            if (mode == ScreenMode.Map) { UpdateMap(key, mouse); return; }
            if (district && mode == ScreenMode.Playing && key.mKey.wasPressedThisFrame)
            {
                SetMode(ScreenMode.Map);
                return;
            }
            if (mode == ScreenMode.Pause) { UpdatePauseMenu(key,mouse); return; }
            if (mode == ScreenMode.Backpack)
            {
                var command=InventoryInput.Read(key,pendingDiscard>=0);
                if (pendingDiscard<0 && dragging<0 && HandleWeaponDrag(mouse,command)) { medicine.Cancel(); return; }
                if (pendingDiscard<0 && dragging<0 && medicine.Tick(bag,ActiveItem(),command,key,mouse,MedicineArea.Contains(BagPointer)))
                {
                    selectedItem=Mathf.Min(selectedItem,bag.Count-1);
                    return;
                }
                int activeBag=ActiveItem();
                bool inspect=pendingDiscard<0 && dragging<0 && activeBag>=0 && bag.ItemAt(activeBag).IsJewelBag;
                if (inspect && command==InventoryCommand.Transfer) { InspectJewelry(bag,activeBag); return; }
                if (!inspect && pendingDiscard<0 && dragging<0 && withdrawal.Tick(bag,activeBag,ref command,
                    key,mouse,SeparateArea.Contains(BagPointer),inventoryActions,InventoryNotice)) return;
                if (pendingDiscard>=0)
                {
                    if (command==InventoryCommand.Confirm) inventoryActions.Discard(bag,pendingDiscard);
                    if (command is InventoryCommand.Confirm or InventoryCommand.Cancel) pendingDiscard=-1;
                    if (command==InventoryCommand.Close) SetMode(ScreenMode.Playing);
                    return;
                }
                if (HandleDrag(mouse,command)) return;
                switch (command)
                {
                    case InventoryCommand.Cancel:
                    case InventoryCommand.Close: SetMode(ScreenMode.Playing); break;
                    case InventoryCommand.Rotate: RotateStack(ActiveItem()); break;
                    case InventoryCommand.Discard:
                        pendingDiscard=ActiveItem();
                        break;
                    case InventoryCommand.Drop:
                    case InventoryCommand.Combine:
                    case InventoryCommand.Transfer:
                        int index=ActiveItem();
                        if (index<0) return;
                        if (command==InventoryCommand.Drop) DropItem(index);
                        else TransferItem(index,command==InventoryCommand.Combine);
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
#if UNITY_EDITOR || DEBUG
            if(!debug.Fly)
#endif
                RefreshDistrict();
            if (!dragBody && !weapons.Bashing)
            {
                weapons.ReadSelection(key);
                if (key.rKey.wasPressedThisFrame) weapons.Reload();
            }
            var delta = Time.frameCount <= ignoreLookUntil ? Vector2.zero : mouse.delta.ReadValue() * CameraSpeed(cameraLevel);
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -82, 82);
            player.transform.rotation = Quaternion.Euler(0,yaw,0);
            recoil=Mathf.SmoothDamp(recoil,0,ref recoilVelocity,.115f,Mathf.Infinity,Time.deltaTime);
            ApplyAim();
            Vector3 move = new Vector3((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),0,
                (key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0));

#if UNITY_EDITOR || DEBUG
            if (debug.Fly) { Fly(key,move); return; }
#endif
            bool toggleSprint = !stamina.Exhausted &&
                (key.leftShiftKey.wasPressedThisFrame || key.rightShiftKey.wasPressedThisFrame);
            if (toggleSprint && move.z > 0) SetCrouch(false);
            else if (key.cKey.wasPressedThisFrame) SetCrouch(!crouched);
            if (move.z <= 0 || crouched || dragBody) sprinting = false;
            else if (toggleSprint) sprinting = !sprinting;
            float speed = GroundSpeed(dragBody,crouched,sprinting);
#if UNITY_EDITOR || DEBUG
            speed*=debug.Speed;
#endif
            motion.Move(player, player.transform.rotation * Vector3.ClampMagnitude(move,1) * speed,
                !dragBody && key.spaceKey.wasPressedThisFrame, Time.deltaTime, this, crouched, sprinting);

            if (crouched) RefreshCover();
            var velocity=player.velocity;
            weapons.GroundSpeed=player.isGrounded ? new Vector2(velocity.x,velocity.z).magnitude : 0;

            // A click used to resume or finish a drag must not fire a held weapon.
            if (waitForMouseRelease || dragBody || weapons.Bashing)
                waitForMouseRelease = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
            else
                UpdateAttack(mouse.rightButton.wasPressedThisFrame, mouse.leftButton.wasPressedThisFrame,
                    mouse.leftButton.isPressed);
            if (garage)
            {
                TickGarage(key.eKey.wasPressedThisFrame);
            }
            else
            {
                waitForInteractRelease &= key.eKey.isPressed;
                TickActions(Time.deltaTime,key.eKey.wasPressedThisFrame && !waitForInteractRelease,
                    key.eKey.isPressed && !waitForInteractRelease,key.fKey.wasPressedThisFrame,
                    key.gKey.wasPressedThisFrame,key.gKey.isPressed);
            }
        }

        void UpdateAttack(bool secondary, bool primary, bool held)
        {
            bool attacked = secondary ? weapons.Attack(true)
                : primary ? weapons.Attack(false)
                : held && weapons.TryFire();
            if (attacked && store && !weapons.HasGunEquipped) store.ReactToAttack(false, WeaponPosition);
        }

        void RefreshDistrict()
        {
            if (district && district.Approach(player,ref yaw))
            {
                ResetBodyAction();
                store.CityTaken=taken;
                store.CityOpened=opened;
                store.ReleasePile();
                ResetTie();
                StopJewelry();
                store=district.Active;
                taken=store.CityTaken;
                opened=store.CityOpened;
                enteredShop=focused=blocked=targetingPile=false;
                office=Store.OfficeTarget.None;
                elapsed=warning=0;
            }
        }

        void ApplyAim() => transform.localRotation=Quaternion.Euler(Mathf.Max(-84,pitch-recoil),0,0);

        void ResolveImpact(StrikeKind strike)
        {
            if (mode != ScreenMode.Playing || Stunned) return;
            if (strike==StrikeKind.Bash)
            {
                if (store && hasFocus) store.Bash(new Ray(transform.position,transform.forward),bashTarget);
                bashTarget=null;
                return;
            }
            // Snapshot the shot before kick. Recovery never overwrites mouse input.
            var aim=new Ray(transform.position,transform.forward);
            if (strike==StrikeKind.Bullet)
            {
                recoil=Mathf.Min(2.5f,recoil+1.55f);
                recoilVelocity=0;
                ApplyAim();
            }
            if (!store)
            {
                if (strike == StrikeKind.Bullet)
                {
                    if (Physics.Raycast(aim,out var contact,Mathf.Infinity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                        BulletImpacts.Hit(gameObject,contact,garage && (garage.IsExit(contact.collider) || garage.IsComputer(contact.collider) ||
                            garage.IsTypewriter(contact.collider)) ? BulletSurface.Metal : null);
                    return;
                }
                if (Physics.Raycast(transform.position, transform.forward, out var hit, Store.MeleeReach,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    SpatialSound.PlayAt(CombatSounds.Impact(strike, Contact.Solid), hit.point);
                else weapons.PlayKnifeMiss(strike);
                return;
            }
            bool hitPerson = store.Strike(aim, strike, out bool hitSurface);
            if (!hitPerson && !hitSurface && (strike == StrikeKind.Swing || strike == StrikeKind.Stab))
                weapons.PlayKnifeMiss(strike);
            if (hitPerson) canCompliment = canThreaten = false;
        }

        void SetCrouch(bool low)
        {
            if (low == crouched) return;
            if (!low && !CanRaiseTo(StandingHeight)) return;
            crouched=low;
            if (low) RefreshCover();
            else ResizePlayer(StandingHeight);
        }

        void RefreshCover()
        {
            float height=CoverSurface.CrouchHeight(gameObject.scene,player.transform.position,CrouchHeight,player.height);
            if (Mathf.Abs(player.height-height)<.001f) return;
            if (height<player.height || CanRaiseTo(height)) ResizePlayer(height);
        }

        bool CanRaiseTo(float height)
        {
            var head=player.transform.position+player.center+Vector3.up*(player.height*.5f-player.radius);
            return !Physics.SphereCast(head,player.radius,Vector3.up,out _,height-player.height,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        void ResizePlayer(float height)
        {
            player.height=height;
            player.center=Vector3.up*(height*.5f+.01f);
        }

        void ResumeGarage() => SetMode(ScreenMode.Playing);

        void RequestExit()
        {
            if (travel.Loading || mode == ScreenMode.ConfirmExit) return;
            exitDrops = System.Array.FindAll(FindObjectsByType<DroppedItem>(),
                drop => !drop.ShelfStock && drop.gameObject.scene == gameObject.scene);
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

        internal void SelectJob(GameSession.Job job)
        {
            if (mode != ScreenMode.Brief || travel.Loading || GameSession.Selected == job) return;
            GameSession.Selected = job;
            if (menuClick) menuClick.Play();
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
            EndJob(JobOutcome.Escaped);
        }

        internal void EndJob(JobOutcome result)
        {
            if (!store || mode==ScreenMode.Results || travel.Loading) return;
            if (district && result==JobOutcome.Escaped && store.ExitBlocked) return;
            outcome=result;
            weapons.InterruptAttack();
            facts?.Finish(result,bag);
            if(facts?.summary!=null) PlayItem(Cue.MissionComplete);
            career.CompleteJob(result,bag,ammo.Equipped);
            career.progress.AppraiseCareer(career);
            if (result!=JobOutcome.Escaped)
            {
                bag.DuffleFilled-=PlayDuffleFull;
                bag=career.inventory.pack;
                jobMagazine=null;
                weapons.Ammo=ammo=new PistolAmmo(bag,null);
            }
            if (district) district.StopAlarms(); else store.StopAlarm();
            if (result==JobOutcome.Busted)
            {
                bustedPolice=SpatialSound.Attach(gameObject, Cue.BustedPolice);
                if (bustedPolice.clip) bustedPolice.Play();
            }
            if (result==JobOutcome.Abandoned)
            {
                store.StopTaser();
                StopHealthAudio();
                LeaveResults(true);
                return;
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
            garageFocus=garage.Focus(transform,garageFocus,out pickup);
            if (!interact) return;
            if (pickup)
            {
                CollectPickup();
                return;
            }
            switch (garageFocus)
            {
                case Garage.Interaction.Collection:
                    SetMode(ScreenMode.Pause);
                    fromCabinet=true;
                    OpenJournal(Journal.Collection);
                    break;
                case Garage.Interaction.Stash:
                    stash.Show(career.inventory);
                    SetMode(ScreenMode.Stash);
                    break;
                case Garage.Interaction.Computer:
                    deliveredUntil = 0;
                    SetMode(ScreenMode.Robme);
                    break;
                case Garage.Interaction.Save:
                    SetMode(ScreenMode.SaveGame);
                    break;
                case Garage.Interaction.Exit:
                    SetMode(ScreenMode.Brief);
                    break;
            }
        }

        void CollectPickup()
        {
            if (bag.Receive(pickup.Content))
            {
                if(pickup.ShelfStock){store.NoticeTheft(player.transform.position);facts?.Register(pickup.Content,store,RaidFacts.Source.Pocket);}
                PlayItem(ItemSounds.Resolve(pickup.Content.definitionId, ItemAction.Collect), pickup.transform.position);
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
                pickup = null;
                warning = 0;
            }
            else Notify("No space in inventory");
        }

        Store.Tray looting;
        void StopJewelry()
        {
            if (looting==null) return;
            if (looting.Loop) looting.Loop.Stop();
            looting=null;
            elapsed=0;
        }

        void TakeJewelry(float dt,bool held,bool pressed)
        {
            focused=targetingPile=false;
            store.ReleasePile();
            var tray=store.TargetTray;
            if(tray.Capacity>1)
            {
                if(pressed && tray.Next!=null)
                {
                    stash.ShowPockets(bag,tray.Open(store,facts));
                    PlayItem(Cue.OpenContainer);
                    SetMode(ScreenMode.Stash);
                }
                return;
            }
            if (!pressed || tray.Next==null) { StopJewelry(); blocked=false; elapsed=0; return; }
            if (blocked) return;
            if (looting!=tray)
            {
                StopJewelry();
                elapsed=0;
                looting=tray;
            }
            // A tap takes the targeted piece. Sustained looting uses the case loop.
            if (!pressed && !tray.Loop.isPlaying) tray.Loop.Play();
            elapsed=pressed ? LootDuration : elapsed+dt;
            if (elapsed<LootDuration) return;
            elapsed-=LootDuration;
            var piece=tray.Current;
            if (!tray.Take(bag))
            {
                Notify("No space in inventory");
                blocked=true;
                StopJewelry();
            }
            else
            {
                facts?.Register(piece.item,store,RaidFacts.Source.Case);
                if (pressed) PlayItem(ItemSounds.Resolve(piece.item.definitionId,ItemAction.Collect),piece.model.position);
                if (tray.Next==null) StopJewelry();
            }
        }

        internal void Tick(float dt, bool pressed, bool held, bool dangerPressed = false) =>
            TickActions(dt,pressed,held,dangerPressed,false,false);

        void BeginPick(LockPuzzle puzzle)
        {
            activeLock=puzzle;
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

        internal void TickActions(float dt,bool pressed,bool held,bool dangerPressed,bool grabPressed,bool grabHeld)
        {
            if (mode != ScreenMode.Playing) return;
            robberySeconds += dt;
            warning -= dt;
            var position = player.transform.position;
            if (store.Inside(position)) enteredShop = true;
            var ray = new Ray(transform.position, transform.forward);
            pickup = null;
            if (Physics.Raycast(ray,out var hit,2.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                hit.collider.TryGetComponent(out pickup);
            aimedStock=null;
            bankFocus=null;
            // Ragdolls ignore the physics ray. Resolve a closer body before
            // dispatching the same button to a pane or door behind it.
            var fallen=store.FallenPockets(ray,hit.collider ? Mathf.Min(2f,hit.distance) : 2f);
            if (BodyAction(ray,hit,fallen,grabPressed,grabHeld))
            {
                ResetTie();
                StopJewelry();
                store.ReleasePile();
                pickup=null;
                pocketTarget=null;
                canCompliment=canThreaten=focused=targetingPile=blocked=false;
                office=Store.OfficeTarget.None;
                elapsed=0;
                store.UpdateDrawer(opened,taken,dt);
                return;
            }
            if (fallen!=null)
            {
                pickup=null;
                pressed=held=false;
            }
            if(district && !pickup && fallen==null && !Stunned)
                bankFocus=district.AimBank(ray,hit.collider ? Mathf.Min(2.35f,hit.distance+.035f) : 2.35f);
            if(bankFocus!=null)
            {
                ResetTie();
                pocketTarget=null;
                canCompliment=canThreaten=focused=targetingPile=blocked=false;
                office=Store.OfficeTarget.None;
                elapsed=0;
                if(dangerPressed && bankView==null && activeLock==null) DoBankTask(bankFocus);
                else if(pressed && bankView==null && activeLock==null) UseBank(bankFocus);
                return;
            }
            var previousOffice = office;
            var previousTray=store.TargetTray;
            office = store.UpdateOffice(ray,pressed,dt,player,dangerPressed && fallen==null,bag);
            if (previousTray!=store.TargetTray) { blocked=false; warning=0; }
            if (office!=Store.OfficeTarget.Jewelry || looting!=store.TargetTray) StopJewelry();
            if (pressed && bag.PickCount>0 && store.RequiredAccess(office)==null &&
                office is Store.OfficeTarget.PickDoor or Store.OfficeTarget.PickSafe)
            {
                BeginPick(store.Puzzle(office));
            }
            bool guard=false;
            var target = office == Store.OfficeTarget.None ? store.AimAtActor(ray,out guard) : null;
            canCompliment = guard || target!=null && target.Actor==store.Cashier && store.Cashier.CanCompliment;
            canThreaten = guard ? store.CanThreatenAt(store.Security.Pivot.position,weapons.ThreatWeapon) : target!=null && !target.Down && store.CanIntimidate(target,weapons.ThreatWeapon);
            if (CheckPockets(ray,hit,target,fallen,dangerPressed)) return;
            if (fallen!=null) target=null;
            if (target!=tieTarget || !held) ResetTie();
            if (target!=null && target.Activity==Store.WitnessActivity.Surrendered &&
                hit.collider==target.Body && hit.distance<=2f && hasFocus)
            {
                tieTarget=target;
                if (held && bag.ZipTieIndex>=0 && target.BeginRestraint())
                {
                    tieElapsed+=dt;
                    if (tieElapsed>=TieDuration)
                    {
                        if (target.Restrain(bag))
                        {
                            canThreaten=false;
                            SpatialSound.PlayAt(ItemSounds.Resolve(ItemDefinition.ZipTie, ItemAction.Use), target.Body.bounds.center);
                        }
                        ResetTie();
                    }
                }
                else if (tieElapsed>0) ResetTie();
            }
            else ResetTie();
            opened |= store.DrawerOpened;
            if (dangerPressed && canThreaten)
            {
                if (guard) store.ThreatenSecurity();
                else store.Threaten(target,taken,weapons.ThreatWeapon);
                canThreaten = canCompliment = false;
                elapsed = 0;
            }
            else if (pressed && canCompliment)
            {
                if (guard) store.ComplimentSecurity();
                else store.Cashier.Talk();
                canCompliment = false;
            }
            else if (pocketTarget==null && target==null && !opened && pressed && store.CanInteract(ray, false, out _))
            {
                opened = true;
                store.RegisterOpened();
            }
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
            if (pocketTarget!=null || guard || target!=null)
            {
                focused=targetingPile=blocked=false;
                elapsed=0;
                store.ReleasePile();
                return;
            }
            if (office==Store.OfficeTarget.Jewelry)
            {
                if (previousOffice!=office) blocked=false;
                TakeJewelry(dt,held,pressed);
                return;
            }
            if(office==Store.OfficeTarget.None && !store.CanInteract(ray,opened,out _) && SearchStock(hit,pressed))return;
            bool previousPile = targetingPile;
            targetingPile = false;
            focused = targetingSafe || (office == Store.OfficeTarget.None && store.CanInteract(ray, opened, out targetingPile));
            if (office != previousOffice) { elapsed = warning = 0; blocked = false; }
            if (targetingPile != previousPile) { elapsed = 0; blocked = false; }
            if (!held || !focused || !targetingPile) store.ReleasePile();
            if (!held || !focused) { elapsed = 0; blocked = false; }
            if ((!opened && !targetingSafe) || !focused || !(held||pressed) || LootEmpty || blocked) return;
            int amount=store.CashAmount(targetingSafe,targetingPile,taken);
            if (!bag.CanPackAmount(amount))
            {
                Notify("No space in inventory");
                blocked = true;
                elapsed = 0;
                return;
            }
            elapsed = pressed ? LootDuration : elapsed+dt;
            if (elapsed < LootDuration) return;
            elapsed -= LootDuration;
            var loot=ItemInstance.Loot(ItemDefinition.Cash,amount);
            var source=targetingSafe?RaidFacts.Source.Safe:targetingPile?RaidFacts.Source.Counter:RaidFacts.Source.Register;
            if (!(facts?.ReceiveCash(bag,loot,store,source)??bag.Receive(loot))) return;
            PlayItem(ItemSounds.Resolve(ItemDefinition.Cash, ItemAction.Collect), store.CashPosition(targetingSafe, targetingPile, taken));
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
