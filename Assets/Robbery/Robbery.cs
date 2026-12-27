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
        // A press starts the clock. Only time observed while continuously held
        // counts, including when a release and another press share a frame.
        internal static bool CashReady(ref float progress,float duration,float dt,bool pressed,bool held)
        {
            if(pressed || !held) { progress=0; return false; }
            progress+=dt;
            if(progress<duration)return false;
            progress-=duration;
            return true;
        }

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
        PlayerStamina stamina = new();
        bool sprinting, crouched;
        Backpack bag = new();
        Backpack pockets=Backpack.Protected();
        int CarriedCash=>bag.Value+pockets.Value;
        int CarriedValue=>bag.LootValue+pockets.LootValue;
        ItemInstance jobMagazine;
        PistolAmmo ammo;
        readonly Withdrawal withdrawal=new();
        readonly SortTap sortTap=new();
        int startingCash;
        // Tick runs only during active shop play. The receipt retains this scene's final time.
        double robberySeconds;
        RaidFacts facts;
        int JobHaul => CarriedValue - startingCash;
        AudioSource bustedPolice;
        JobOutcome outcome;
        int PotentialLoot =>
            AlphaLive ? AlphaPotential :
            district ? district.PotentialLoot : store.PotentialLoot;
        string JobTitle =>
            AlphaLive ? AlphaLevel.Maps[alphaSelection].title :
            GameSession.JobName;
        bool InJob => store
            || AlphaLive
            ;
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
            if (Drop(SelectedGrid.ItemAt(index)))
            {
                Tracking?.Record("drop."+SelectedGrid.ItemAt(index).definitionId);
                SelectedGrid.Discard(index);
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
            float speed=draggingBody ? 1.6f : crouching ? CrouchSpeed : sprint ? stamina.SprintSpeed :
                weapons && weapons.Unarmed ? PlayerMotion.UnarmedSpeed : PlayerMotion.WalkSpeed;
            return speed*PlayerMotion.SpeedScale(district || AlphaLive && !PracticeJob);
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
            // Results freeze game time. Fade before scene unload on return to the garage.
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
            int destination=garage ? -1 : GameSession.MapIndex;
            if (destination>=0)
            {
                PrepareDestination(destination,UnityEngine.Random.Range(1,int.MaxValue));
                store=gameObject.AddComponent<MissionBend>().OpenVenue(AlphaRoot,alphaJob.Arrival.at);
            }
            else if (garage)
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
                CreateWalker(district ? district.WorldPoint(district.Spawn)+Vector3.up*.15f : new Vector3(-1.75f,.01f,-9.5f));
                if(district)district.PlaceCounterStock(player);
            }
            view = GetComponent<Camera>();
            StartWeaponView();
            if (AlphaLive) StartMapSystems();
            if (garage)
            {
                foreach (var drop in career.garageDrops) DroppedItem.Restore(player,drop);
                career.garageDrops.Clear();
            }
            hasFocus = Application.isFocused;
            SetMode(ScreenMode.Playing);
        }

        // The first-person model is quarter-scale. Keep its near plane the
        // same for a scene start, an Alpha visit and an editor script reload.
        const float WeaponNearPlane=.03f;

        void StartWeaponView(GameSaveData loadout=null)
        {
            view.nearClipPlane=WeaponNearPlane;
            view.fieldOfView=WalkFov;
            var hand=new GameObject("Weapon View");
            hand.SetActive(false);
            hand.transform.SetParent(transform,false);
            weapons=hand.AddComponent<WeaponView>();
            if (loadout!=null) weapons.UseLoadout(loadout);
            weapons.Ammo=ammo;
            weapons.Impact+=ResolveImpact;
            hand.SetActive(true);
        }

        void SetMode(ScreenMode next)
        {
            if (AlphaLive && next!=ScreenMode.Playing)
            {
                alphaOpening=null;
                alphaHintText=alphaSecondary=null;
                alphaExitRequested=false;
            }
            Pad.Barrier();
            sortTap.Cancel();
            padGrid.Reset();
            pocketFocus=false;
            mapFocus=-1;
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
            if (store && !AlphaLive) store.ReleasePile();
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
            if (!active) { Pad.Barrier(); padGrid.Reset(); ResetBodyAction(); SetPickTurning(false); }
            if (!active && AlphaLive) alphaOpening=null;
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
            LeaveAlphaLevel();
            ReleaseDevices();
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
            Pad.Begin();
            if (titleScreen) { OpenTitle(); return; }
            inventoryActions = new InventoryActions(cue => PlayItem(cue),action=>Tracking?.Record(action));
            garage = GetComponentInParent<Garage>();
            duffleIcon = Resources.Load<Texture2D>("JobUI/Duffle");
            if (player == null)
            {
                career = GameSession.Current;
                Health=career.Health;
                // A job owns a working copy until the player extracts.
                bag = garage ? career.inventory.pack :
                    JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(career.inventory.pack));
                if (!garage) jobMagazine=career.equippedMagazine==null ? null :
                    JsonUtility.FromJson<ItemInstance>(JsonUtility.ToJson(career.equippedMagazine));
                pockets=garage ? career.inventory.Pockets :
                    JsonUtility.FromJson<Backpack>(JsonUtility.ToJson(career.inventory.Pockets));
                startingCash = CarriedValue;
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
            pockets.IsProtected=true;
            if (garage) career.inventory.Pockets=pockets;
            RaidFacts.Active=facts=garage ? null : facts??new RaidFacts(career.progress);
            if (facts!=null) facts.ProtectedItems=pockets;
            ammo=new PistolAmmo(bag,garage ? career.equippedMagazine : jobMagazine, magazine =>
            {
                if (garage) career.equippedMagazine=magazine;
                else jobMagazine=magazine;
            });
            if (garage) career.IssueSpare();
            medicine=new MedicineHold(this);
            stash = new StashScreen(controls ??= new InteractionUI(),Drop,inventoryActions,PlayDuffleFull,medicine) { Inspect=InspectJewelry, PlayerPockets=pockets };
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
            view.nearClipPlane=WeaponNearPlane;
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

        bool AtJobExit => AlphaLive ? NearAlphaExit(out _) :
            district ? district.AtExit(district.CityPoint(player.transform.position)) : store.AtExit(player.transform.position);

        void AdvanceEncounter(float dt)
        {
            if (district) district.AdvanceBank(dt);
#if UNITY_EDITOR || DEBUG
            if(debug.Freeze) { store.Status.Advance(dt); return; }
#endif
            if (district) district.TickOtherAlarms(dt);
            bool wasStunned=Stunned;
            bool tampering=activeLock!=null || bankView?.kind is MissionBend.Fixture.Relay or MissionBend.Fixture.Door;
            if (AlphaLive) store.AdvanceVenue(dt,weapons.ThreatWeapon);
            else store.ObserveWeapon(weapons.ThreatWeapon,WeaponPosition,dt,tampering);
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
            UpdateEye();
            if (AlphaLive && mode==ScreenMode.Playing && hasFocus) AdvanceAlphaJob(Time.deltaTime);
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
                bool atExit=AtJobExit;
                if (!atExit) waitForExitReentry=false;
                else if (!waitForExitReentry && !store.ExitBlocked) RequestExit();
            }
            UpdateFov();
        }

        void Update()
        {
            if(facts!=null && store && !facts.settled)
            {
                facts.heat|=store.Dispatch.Heat!=Crime.None;
                if (!AlphaLive) facts.officeVisited|=store.InMarketOffice(player.transform.position);
            }
            districtMusic?.Advance(Time.unscaledDeltaTime, store && store.Dispatch.Heat != Crime.None);
            if (changingScene) return;
            if (!titleScreen && travel.Loading) { travel.Tick(); return; }
            if (!hasFocus) return;
            if (garage && mode==ScreenMode.Playing && career.refill!=null)
            {
                ShowRefill(career.refill);
                career.refill=null;
            }
            var key = Keyboard.current;
            var mouse = Mouse.current;
            bool lost=Pad.Poll(key,mouse,mode!=ScreenMode.Playing && mode!=ScreenMode.Map);
            if(Pad.Changed)CancelControllerInput();
            if(lost)
            {
                if(!titleScreen && mode==ScreenMode.Playing)SetMode(ScreenMode.Pause);
                return;
            }
            if(Pad.Active)
            {
                if(key==null)key=idleKeyboard=InputSystem.AddDevice<Keyboard>();
                if(mouse==null)mouse=idleMouse=InputSystem.AddDevice<Mouse>();
            }
            if(key==null || mouse==null)return;
#if UNITY_EDITOR || DEBUG
            if (!titleScreen && (garage || store) && (Application.isEditor || Debug.isDebugBuild) && ConsoleInput(key)) return;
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
            if (!PointerCaptured && !Pad.Active)
            {
                CapturePointer();
                if (!key.escapeKey.wasPressedThisFrame && !key.tabKey.wasPressedThisFrame) return;
            }
            TrackTime(key,mouse);
            HandleInput(key,mouse);
            if (!titleScreen && !district && !AlphaLive && !travel.Loading) TickTutorial(key);
        }

        void HandleInput(Keyboard key,Mouse mouse)
        {
            if (titleScreen && alphaWorld) { WalkAlpha(key,mouse); return; }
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
            if(Pad.Pause && mode==ScreenMode.Playing){SetMode(ScreenMode.Pause);return;}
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
                int count=AlphaLevel.Maps.Length+1;
                int row=StepMenu(key,GameSession.MapIndex+1,count);
                for (int i=0;i<count;i++)
                    if (key[(Key)((int)UnityEngine.InputSystem.Key.Digit1+i)].wasPressedThisFrame) row=i;
                SelectJob(GameSession.Destination(row));
                if (key.escapeKey.wasPressedThisFrame || Pad.Back) ResumeGarage();
                else if (Enter(key))
                    RequestExit();
                return;
            }
            if (mode == ScreenMode.ConfirmExit)
            {
                if (key.escapeKey.wasPressedThisFrame || Pad.Back) CancelExit();
                else if (Enter(key)) ConfirmExit();
                return;
            }
            if (mode == ScreenMode.Results)
            {
                if (Enter(key)) LeaveResults();
                return;
            }
            if (mode is ScreenMode.Stash or ScreenMode.Backpack)
            {
                if (jewelGrid!=null) { UpdateJewelry(key,mouse); return; }
                if (manual)
                {
                    if ((key.f1Key.wasPressedThisFrame || Pad.L3) || key.tabKey.wasPressedThisFrame) manual=false;
                    else UpdateGuide(key,mouse);
                    return;
                }
                if ((key.f1Key.wasPressedThisFrame || Pad.L3 && !Pad.InActions && !padGrid.Held && !stash.Confirming) && !mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame &&
                    pendingDiscard<0 && dragging<0 && weaponDrag==0)
                {
                    OpenGuide(true);
                    guideIndex=garage && mode==ScreenMode.Stash ? GuidePages.Stash : GuidePages.Backpack;
                    return;
                }
            }
            if(Pad.Active && mode is (ScreenMode.Backpack or ScreenMode.Stash))
            {
                int before=garage?0:CarriedCash;
                ControllerInventory(key,mouse);
                if(!garage && facts!=null) facts.picked+=Mathf.Max(0,CarriedCash-before);
                if(mode==ScreenMode.Stash && !stash.Open)FinishStash();
                return;
            }
            if (mode == ScreenMode.Stash)
            {
                int before=garage?0:CarriedCash;
                stash.Tick(key, mouse, menuPointer);
                if(!garage && facts!=null) facts.picked+=Mathf.Max(0,CarriedCash-before);
                if(!stash.Open)FinishStash();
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
            if (AlphaLive && mode==ScreenMode.Map) { UpdateAlphaMap(key,mouse); return; }
            if (mode == ScreenMode.Map) { UpdateMap(key, mouse); return; }
            if ((district
                || AlphaLive
                ) && mode == ScreenMode.Playing && (key.mKey.wasPressedThisFrame || Pad.Map))
            {
                SetMode(ScreenMode.Map);
                return;
            }
            if (mode == ScreenMode.Pause) { UpdatePauseMenu(key,mouse); return; }
            if (mode == ScreenMode.Backpack)
            {
                var command=InventoryInput.Read(key,pendingDiscard>=0);
                if (pendingDiscard<0 && dragging<0 && weaponDrag==0)
                {
                    FocusInventory(GridUnder(BagPointer));
                    if (key.shiftKey.isPressed && mouse.leftButton.wasPressedThisFrame && StackAt(BagPointer)>=0)
                    {
                        QuickPocket(StackAt(BagPointer));
                        return;
                    }
                }
                if (pendingDiscard<0 && dragging<0 && HandleWeaponDrag(mouse,command)) { medicine.Cancel(); return; }
                if(pendingDiscard<0 && dragging<0 && weaponDrag==0 && command==InventoryCommand.None && sortTap.Read(SelectedGrid,key))
                {
                    medicine.Cancel();
                    withdrawal.Cancel();
                    inventoryActions.Sort(SelectedGrid);
                    return;
                }
                if (pendingDiscard<0 && dragging<0 && medicine.Tick(SelectedGrid,ActiveItem(),command,key,mouse,MedicineArea.Contains(BagPointer)))
                {
                    selectedItem=Mathf.Min(selectedItem,SelectedGrid.Count-1);
                    return;
                }
                int activeBag=ActiveItem();
                if (pendingDiscard<0 && dragging<0 && weaponDrag==0 && activeBag>=0 &&
                    key.wKey.wasPressedThisFrame && SelectedGrid.ItemAt(activeBag).CanWithdrawAll)
                {
                    withdrawal.Cancel();
                    inventoryActions.WithdrawAll(SelectedGrid,activeBag,InventoryNotice);
                    return;
                }
                bool inspect=pendingDiscard<0 && dragging<0 && activeBag>=0 && SelectedGrid.ItemAt(activeBag).IsJewelBag;
                if (inspect && command==InventoryCommand.Transfer) { InspectJewelry(SelectedGrid,activeBag); return; }
                if (!inspect && pendingDiscard<0 && dragging<0 && withdrawal.Tick(SelectedGrid,activeBag,ref command,
                    key,mouse,SeparateArea.Contains(BagPointer),inventoryActions,InventoryNotice)) return;
                if (pendingDiscard>=0)
                {
                    if (command==InventoryCommand.Confirm) inventoryActions.Discard(SelectedGrid,pendingDiscard);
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
            if ((key.tabKey.wasPressedThisFrame || Pad.Pack) && mode != ScreenMode.Pause)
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
                if(Pad.Active)ControllerWeapon();
                if (key.rKey.wasPressedThisFrame) weapons.Reload();
            }
            ReadLook(mouse);
            recoil=Mathf.SmoothDamp(recoil,0,ref recoilVelocity,.115f,Mathf.Infinity,Time.deltaTime);
            ApplyAim();
            if (!Walk(key,dragBody)) return;
            if (crouched) RefreshCover();
            var velocity=player.velocity;
            weapons.GroundSpeed=player.isGrounded ? new Vector2(velocity.x,velocity.z).magnitude : 0;

            // A click used to resume or finish a drag must not fire a held weapon.
            if (waitForMouseRelease || dragBody || weapons.Bashing)
                waitForMouseRelease = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
            else
                UpdateAttack(mouse.rightButton.wasPressedThisFrame || Pad.Stab, mouse.leftButton.wasPressedThisFrame || Pad.Fire,
                    mouse.leftButton.isPressed || Pad.FireHeld);
            if (garage)
            {
                TickGarage(key.eKey.wasPressedThisFrame || Pad.Interact);
            }
            else
            {
                waitForInteractRelease &= key.eKey.isPressed || Pad.InteractHeld && !Pad.Interact;
                bool pressed=(key.eKey.wasPressedThisFrame || Pad.Interact) && !waitForInteractRelease;
                bool held=(key.eKey.isPressed || Pad.InteractHeld) && !waitForInteractRelease;
                bool hostile=key.fKey.wasPressedThisFrame || Pad.Hostile;
                bool grab=key.gKey.wasPressedThisFrame || Pad.Left, grabbing=key.gKey.isPressed || Pad.LeftHeld;
                if(AlphaLive) { TickAlphaJob(Time.deltaTime,pressed,hostile,grab,grabbing); return; }
                TickActions(Time.deltaTime,pressed,held,hostile,grab,grabbing);
            }
        }

        void UpdateAttack(bool secondary, bool primary, bool held)
        {
            bool attacked = secondary ? weapons.Attack(true)
                : primary ? weapons.Attack(false)
                : held && weapons.TryFire();
            if(attacked)Pad.Pulse();
            if (attacked && store && !weapons.HasGunEquipped) store.ReactToAttack(false, WeaponPosition);
        }

        // Pockets, shelf stock, display cases and Alpha fixtures all enter
        // the same inventory, with the scene supplying its transfer consequences.
        void OpenSearch(ISearchContainer container,System.Action onTake=null)
        {
            stash.ShowPockets(bag,container,onTake);
            SetMode(ScreenMode.Stash);
        }

        void FinishStash()
        {
            if (AlphaLive) CloseAlphaStorage();
            waitForInteractRelease=true;
            if(returnToRewards)
            {
                returnToRewards=false;
                int focus=menuIndex;
                SetMode(ScreenMode.Pause);
                menuIndex=focus;
                OpenJournal(Journal.Rewards);
            }
            else SetMode(ScreenMode.Playing);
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
            if (AlphaLive && AlphaStrike(aim,strike))
            {
                RecordAttack(strike,true);
                return;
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
            RecordAttack(strike,hitPerson);
            if (!hitPerson && !hitSurface && (strike == StrikeKind.Swing || strike == StrikeKind.Stab))
                weapons.PlayKnifeMiss(strike);
            if (hitPerson) canCompliment = canThreaten = false;
        }

        void RecordAttack(StrikeKind strike,bool hitPerson)
        {
            if(Tracking?.current is {} raid)
            {
                raid.attacks++;
                if(hitPerson) raid.hits++;
                Tracking.Record("attack."+strike,hitPerson?1:0);
            }
        }

        void CreateWalker(Vector3 feet)
        {
            var body = new GameObject("Player");
            body.transform.SetPositionAndRotation(feet, Quaternion.Euler(0,yaw,0));
            player = body.AddComponent<CharacterController>();
            player.height = StandingHeight;
            player.center = Vector3.up * (StandingHeight * .5f + .01f);
            player.radius = .28f;
            player.stepOffset = .18f;
            transform.SetParent(player.transform);
            transform.localPosition = Vector3.up * 1.62f;
            transform.localRotation = Quaternion.Euler(pitch,0,0);
        }

        void ReadLook(Mouse mouse)
        {
            var delta = Time.frameCount <= ignoreLookUntil ? Vector2.zero : Pad.Active ? StickLook() : mouse.delta.ReadValue() * CameraSpeed(cameraLevel);
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -82, 82);
            player.transform.rotation = Quaternion.Euler(0,yaw,0);
        }

        bool Walk(Keyboard key, bool dragBody)
        {
            Vector3 move = new Vector3((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),0,
                (key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0));

#if UNITY_EDITOR || DEBUG
            if (debug.Fly) { Fly(key,move); return false; }
#endif
            if(Pad.Active)move=new Vector3(Pad.Move.x,0,Pad.Move.y);
            bool toggleSprint = !stamina.Exhausted &&
                (key.leftShiftKey.wasPressedThisFrame || key.rightShiftKey.wasPressedThisFrame ||
                 (Pad.HoldSprint ? Pad.SprintHeld && !sprinting : Pad.L3));
            if(Pad.Active && Pad.HoldSprint && !Pad.SprintHeld)sprinting=false;
            if (toggleSprint && move.z > 0) SetCrouch(false);
            else if(Pad.Active && Pad.HoldCrouch)SetCrouch(Pad.CrouchHeld);
            else if (key.cKey.wasPressedThisFrame || Pad.Crouch) SetCrouch(!crouched);
            if (move.z <= 0 || crouched || dragBody) sprinting = false;
            else if (toggleSprint) sprinting = !sprinting;
            float speed = GroundSpeed(dragBody,crouched,sprinting);
#if UNITY_EDITOR || DEBUG
            speed*=debug.Speed;
#endif
            motion.Move(player, player.transform.rotation * Vector3.ClampMagnitude(move,1) * speed,
                !dragBody && (key.spaceKey.wasPressedThisFrame || Pad.Jump), Time.deltaTime, this, crouched, sprinting);
            return true;
        }

        void UpdateEye()
        {
            float eye = Mathf.Max(player.height-.18f,player.height*.81f);
            if (Stunned) eye=Mathf.Min(eye,.94f);
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, Vector3.up * eye, 4f * Time.deltaTime);
        }

        void UpdateFov()
        {
            // Match the subtle zoom to the camera's vertical crouch transition.
            float stance = Mathf.InverseLerp(CrouchHeight, StandingHeight, transform.localPosition.y + .18f);
            float target = sprinting ? SprintFov : Mathf.Lerp(CrouchFov, WalkFov, stance);
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, target, 45f * Time.unscaledDeltaTime);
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
            if (PracticeJob) { FinishAlphaJob(result); return; }
            if (!store || mode==ScreenMode.Results || travel.Loading) return;
            if ((district || AlphaLive) && result==JobOutcome.Escaped && store.ExitBlocked) return;
            outcome=result;
            weapons.InterruptAttack();
            facts?.Finish(result,bag);
            if(facts?.summary!=null) PlayItem(Cue.MissionComplete);
            career.Health=result==JobOutcome.Died ? 1 : Health;
            career.CompleteJob(result,bag,ammo.Equipped,pockets);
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
                LeaveResults();
                return;
            }
            StartCoroutine(PlayExitMusic());
            SetMode(ScreenMode.Results);
        }

        void LeaveResults()
        {
            if (bustedPolice) bustedPolice.Stop();
            if (PracticeJob) { LeaveAlphaLevel(); return; }
            travel.Begin(true);
        }

        bool Drop(ItemInstance item)
        {
            if (store && !AlphaLive) return store.Drop(player,item);
            var model = DroppedItem.GarageModel(item);
            if (AlphaLive) return model && DroppedItem.TryDrop(player,item,model,AlphaRoot);
            return model && DroppedItem.TryDrop(player,item,model);
        }

        void TickGarage(bool interact)
        {
            warning -= Time.deltaTime;
            garageFocus=garage.Focus(transform,garageFocus,out pickup);
            if (!pickup && garageFocus==Garage.Interaction.None)
            {
                if(Pad.Square && !weapons.Bashing)weapons.Reload();
                return;
            }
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
                    var contents=tray.Open(store,facts);
                    PlayItem(Cue.OpenContainer);
                    OpenSearch(contents);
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
            var previousBank=bankFocus;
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
            if(previousBank!=bankFocus)elapsed=0;
            if(bankFocus!=null)
            {
                ResetTie();
                pocketTarget=null;
                canCompliment=canThreaten=focused=targetingPile=blocked=false;
                office=Store.OfficeTarget.None;
                if(dangerPressed || bankView!=null || activeLock!=null)
                {
                    elapsed=0;
                    if(dangerPressed && bankView==null && activeLock==null) DoBankTask(bankFocus);
                }
                else if(BankCash(bankFocus))
                {
                    if(CashReady(ref elapsed,LootDuration,dt,pressed,held)) UseBank(bankFocus);
                }
                else
                {
                    elapsed=0;
                    if(pressed)UseBank(bankFocus);
                }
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
            IComplimentTarget friendly=null;
            var target = office == Store.OfficeTarget.None ? store.AimAtActor(ray,out guard,out friendly) : null;
            canCompliment = friendly?.CanCompliment==true;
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
                            Tracking.Record("restraint");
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
            bool usedRegister=false;
            if (dangerPressed && canThreaten)
            {
                Tracking.Record("threat");
                if (guard) store.ThreatenSecurity();
                else store.Threaten(target,taken,weapons.ThreatWeapon);
                canThreaten = canCompliment = false;
                elapsed = 0;
            }
            else if (pressed && canCompliment)
            {
                friendly.Compliment();
                canCompliment = false;
            }
            else if (pocketTarget==null && target==null && !opened && pressed && store.CanInteract(ray, false, out _))
            {
                opened = true;
                usedRegister=true;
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
            // Early returns above handled an actor, pickup, puzzle or other interaction.
            bool canReload=!usedRegister && !focused && office==Store.OfficeTarget.None && !dragBody && !weapons.Bashing;
            if(Pad.Square && canReload)weapons.Reload();
            if ((!opened && !targetingSafe) || !focused || !held || LootEmpty || blocked) return;
            int amount=store.CashAmount(targetingSafe,targetingPile,taken);
            if (!bag.CanPackAmount(amount))
            {
                Notify("No space in inventory");
                blocked = true;
                elapsed = 0;
                return;
            }
            if (!CashReady(ref elapsed,LootDuration,dt,pressed,held)) return;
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
