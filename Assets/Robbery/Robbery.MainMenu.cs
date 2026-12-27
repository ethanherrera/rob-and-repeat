using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        [SerializeField] bool titleScreen;
        Texture2D titleArt, titleShade;
        bool choosingSave, confirmingLeave, changingScene;
        string leaveSaveReminder;
        int menuIndex, optionIndex;
        enum MenuChoice { AlphaLevels, NewGame, LoadGame, Settings, Graphics, Controls, Quit, Resume, Missions, Options, Back, Abandon, MainMenu }
        MenuChoice[] titleChoices;
        static readonly MenuChoice[] GarageChoices = {MenuChoice.Resume,MenuChoice.Missions,MenuChoice.Options,MenuChoice.Controls,MenuChoice.MainMenu};
        static readonly MenuChoice[] JobChoices = {MenuChoice.Resume,MenuChoice.Missions,MenuChoice.Options,MenuChoice.Controls,MenuChoice.Abandon};
        static readonly MenuChoice[] SettingsChoices={MenuChoice.Settings,MenuChoice.Graphics,MenuChoice.Back};
        bool settingsMenu;
        MenuChoice[] PauseChoices => settingsMenu ? SettingsChoices :
#if UNITY_EDITOR
            PracticeJob ? AlphaChoices :
#endif
            garage ? GarageChoices : JobChoices;

        void SetSettingsMenu(bool open)
        {
            settingsMenu=open;
            menuIndex=open ? 0 : System.Array.IndexOf(PauseChoices,MenuChoice.Options);
            pressedButton=null;
        }
        bool AbandonSelected => !titleScreen && !garage;
        static string MenuLabel(MenuChoice choice) => choice switch
        {
            MenuChoice.AlphaLevels => "ALPHA LEVELS",
            MenuChoice.NewGame => "NEW GAME",
            MenuChoice.LoadGame => "LOAD GAME",
            MenuChoice.Quit => "QUIT GAME",
            MenuChoice.Abandon => "Abandon Robbery",
            MenuChoice.MainMenu => "Main Menu",
            MenuChoice.Missions => "Missions",
            MenuChoice.Resume => "Resume",
            MenuChoice.Options => "Settings",
            MenuChoice.Back => "Back to pause",
            MenuChoice.Settings => "Game Settings",
            MenuChoice.Graphics => "Graphics Settings",
            _ => "Controls"
        };
        static readonly Rect CancelLeave = new(-262,45,214,60);
        static readonly Rect AcceptLeave = new(-32,45,294,60);
        static readonly Rect LoadBack = new(-334,213,668,60);
        Rect OptionsBack => controlsOpen ? new Rect(-365,269,730,64) : new Rect(-235,270,470,61);

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void SetPlayModeStart()
        {
            if (!Application.isBatchMode) UnityEditor.EditorApplication.update += ApplyPlayModeStart;
        }

        static void ApplyPlayModeStart()
        {
            if (UnityEditor.EditorApplication.isUpdating || UnityEditor.EditorApplication.isCompiling) return;
            UnityEditor.EditorApplication.update -= ApplyPlayModeStart;
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
            {
                UnityEditor.EditorApplication.playModeStateChanged += SetStartAfterPlay;
                return;
            }
            var start = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>("Assets/Scenes/MainMenu.unity");
            if (start) UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = start;
        }

        static void SetStartAfterPlay(UnityEditor.PlayModeStateChange state)
        {
            if (state != UnityEditor.PlayModeStateChange.EnteredEditMode) return;
            UnityEditor.EditorApplication.playModeStateChanged -= SetStartAfterPlay;
            SetPlayModeStart();
        }
#endif

        void OpenTitle()
        {
            Time.timeScale = 1;
            hasFocus = Application.isFocused;
            ApplyCursor();
            changingScene = choosingSave = choosingTips = false;
            ResetPauseMenu();
            GameSession.Reattach(null);
            LoadTitleChoices();
            LoadTitleArt();
        }

        void LoadTitleChoices()
        {
            RefreshSlots();
            titleChoices = System.Array.Exists(slots,s => s.Data != null)
                ? new[]{MenuChoice.NewGame,MenuChoice.LoadGame,MenuChoice.Settings,MenuChoice.Graphics,MenuChoice.Controls,MenuChoice.Quit}
                : new[]{MenuChoice.NewGame,MenuChoice.Settings,MenuChoice.Graphics,MenuChoice.Controls,MenuChoice.Quit};
#if UNITY_EDITOR
            if (Application.productName!="RobAndRepeatRegression") return;
            int at = titleChoices.Length - 4;
            System.Array.Resize(ref titleChoices,titleChoices.Length+1);
            System.Array.Copy(titleChoices,at,titleChoices,at+1,titleChoices.Length-at-1);
            titleChoices[at]=MenuChoice.AlphaLevels;
#endif
        }

        void LoadTitleArt()
        {
            titleArt = Resources.Load<Texture2D>("JobUI/MainMenu");
            titleShade = new Texture2D(128,1,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            for (int x=0;x<128;x++)
                titleShade.SetPixel(x,0,new Color(.008f,.014f,.016f,Mathf.Min(.988f,1-Mathf.Pow(Mathf.SmoothStep(0,1,(x-13)/74f),1.75f))));
            titleShade.Apply(false,true);
        }

        void ResetPauseMenu()
        {
            settingsMenu=journal=journalGuide=false;
            menuIndex = optionIndex = 0;
            graphicsOpen = settingsOpen = controlsOpen = confirmingLeave = false;
            pressedButton = null;
        }

        static bool Enter(Keyboard key) => Pad.Confirm || key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame;
        static int StepMenu(Keyboard key,int index,int count)
        {
            if ((key.upArrowKey.wasPressedThisFrame || Pad.Y<0) || key.tabKey.wasPressedThisFrame && key.shiftKey.isPressed)
                return (index+count-1)%count;
            if ((key.downArrowKey.wasPressedThisFrame || Pad.Y>0) || key.tabKey.wasPressedThisFrame) return (index+1)%count;
            return index;
        }

        bool MenuClick(Rect rect,Mouse mouse)
        {
            if (!rect.Contains(menuPointer)) return false;
            if (mouse.leftButton.wasPressedThisFrame) pressedButton = rect;
            return mouse.leftButton.wasReleasedThisFrame && pressedButton == rect;
        }

        Rect ChoiceArea(int i) => titleScreen
            ? new Rect(-623,-42+i*(titleChoices.Length>6 ? 50 : 58)+(i==titleChoices.Length-1 ? 8 : 0),365,titleChoices.Length>6 ? 48 : 54)
            : new Rect(-262,PauseTop+167+i*66,524,56);

        void UpdateTitle(Keyboard key,Mouse mouse)
        {
#if UNITY_EDITOR
            if (alphaPicker) { UpdateAlphaPicker(key,mouse); return; }
#endif
            if (choosingTips) { ChooseTips(key,mouse); return; }
            if (!choosingSave) { UpdatePauseMenu(key,mouse); return; }
            if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || MenuClick(LoadBack,mouse))
            {
                choosingSave=false;
                return;
            }
            int next = StepMenu(key,slotIndex,slots.Length);
            if (next != slotIndex)
            {
                for (int i=0;i<slots.Length && slots[next].Data==null;i++) next=StepMenu(key,next,slots.Length);
                slotIndex=next;
            }
            for (int i=0;i<slots.Length;i++)
            {
                if (slots[i].Data==null) continue;
                var rect=SlotArea(i);
                if (!Pad.Active && rect.Contains(menuPointer) && mouse.delta.ReadValue()!=Vector2.zero) slotIndex=i;
                if (MenuClick(rect,mouse) || (i==slotIndex && Enter(key)))
                {
                    if (GameSession.Saves.TryLoad(slots[i],out var loaded)) StartCareer(loaded);
                    else
                    {
                        RefreshSlots();
                        SlotFeedback("Save changed. Choose again.",true);
                    }
                    return;
                }
            }
        }

        void StartCareer(GameSaveData data)
        {
            GameSession.MarketSelected=false;
            GameSession.Reattach(data);
            changingScene = JobTravel.LoadScene("Garage") != null;
        }

        void UpdatePauseMenu(Keyboard key,Mouse mouse)
        {
            if(Pad.Pause && !titleScreen && !confirmingLeave && !settingsOpen && !journal && !controlsOpen){SetMode(ScreenMode.Playing);return;}
            if(journal) { UpdateJournal(key,mouse); return; }
            if (confirmingLeave)
            {
                if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || MenuClick(CancelLeave,mouse)) confirmingLeave=false;
                else if (Enter(key) || MenuClick(AcceptLeave,mouse))
                {
                    if (AbandonSelected) EndJob(JobOutcome.Abandoned);
                    else if (garage && !titleScreen) changingScene = JobTravel.LoadScene("MainMenu") != null;
                    else
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                    }
                }
                return;
            }
            if (controlsOpen && manual) { UpdateGuide(key,mouse); return; }
            if (controlsOpen && ((key.f1Key.wasPressedThisFrame || Pad.L3) || MenuClick(OpenManual,mouse)))
            {
                OpenGuide(true);
                return;
            }
            if (controlsOpen || settingsOpen)
            {
                if (settingsOpen && UpdatePadSettings(key,mouse))return;
                if (settingsOpen) UpdateSettingsSliders(mouse);
                if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || MenuClick(OptionsBack,mouse) || Enter(key))
                {
                    if (settingsOpen) CloseSettings();
                    controlsOpen=false;
                }
                return;
            }
            if (!titleScreen && !settingsMenu && !district && (store || garage) && ((key.f1Key.wasPressedThisFrame || Pad.L3) || MenuClick(TipsToggle,mouse)))
            {
                career.tutorialEnabled=!career.tutorialEnabled;
                if (!career.tutorialEnabled) currentTip=Lesson.None;
                pressedButton=null;
                return;
            }
            if (!titleScreen && (key.escapeKey.wasPressedThisFrame || Pad.Back))
            {
                if(settingsMenu) SetSettingsMenu(false);
                else SetMode(ScreenMode.Playing);
                return;
            }
            var choices = titleScreen ? titleChoices : PauseChoices;
            if (!titleScreen && Pad.Triangle && System.Array.IndexOf(choices,MenuChoice.Missions)>=0)
            {
                Activate(MenuChoice.Missions);
                return;
            }
            menuIndex = StepMenu(key,menuIndex,choices.Length);
            for (int i=0;i<choices.Length;i++)
            {
                var rect = ChoiceArea(i);
                if (!Pad.Active && rect.Contains(menuPointer) && mouse.delta.ReadValue()!=Vector2.zero) menuIndex=i;
                if (!MenuClick(rect,mouse) && !(i==menuIndex && Enter(key))) continue;
                menuIndex=i;
                Activate(choices[i]);
                return;
            }

            void Activate(MenuChoice choice)
            {
                pressedButton=null;
                if (menuClick && choice!=MenuChoice.Resume) menuClick.Play();
                switch (choice)
                {
#if UNITY_EDITOR
                    case MenuChoice.AlphaLevels: SelectAlphaLevels(); break;
#endif
                    case MenuChoice.NewGame: choosingTips=true; skipTips=false; break;
                    case MenuChoice.LoadGame:
                        RefreshSlots();
                        slotIndex = Mathf.Max(0,System.Array.FindIndex(slots,s=>s.Data!=null));
                        loadingSlots = choosingSave = true;
                        saveNoticeUntil=0;
                        break;
                    case MenuChoice.Missions: OpenJournal(Journal.Missions); break;
                    case MenuChoice.Resume: SetMode(ScreenMode.Playing); break;
                    case MenuChoice.Options: SetSettingsMenu(true); break;
                    case MenuChoice.Back: SetSettingsMenu(false); break;
                    case MenuChoice.Settings:
                    case MenuChoice.Graphics:
                        graphicsOpen=choice==MenuChoice.Graphics;
                        settingsOpen=true;
                        padSettings=!graphicsOpen && Pad.Active;
                        optionIndex=0;
                        break;
                    case MenuChoice.Controls: controlsOpen=true; break;
                    case MenuChoice.Abandon:
                    case MenuChoice.Quit:
                    case MenuChoice.MainMenu:
                        if (choice==MenuChoice.MainMenu)
                            leaveSaveReminder=SaveReminder(career,GameSession.Saves,System.DateTime.UtcNow);
                        confirmingLeave=true;
                        break;
                }
            }
        }

        void DrawTitle(float w,float h)
        {
            var tint = GUI.color;
            GUI.color = new Color(.62f,.62f,.62f,1);
            GUI.DrawTexture(new Rect(-w,-h,2*w,2*h),titleArt,ScaleMode.ScaleAndCrop);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(-w,-h,2*w,2*h),titleShade);
#if UNITY_EDITOR
            if (alphaPicker) { DrawAlphaPicker(w,h); return; }
#endif
            var prior=GUI.matrix;
            GUI.matrix=prior*Matrix4x4.Translate(new Vector3(-612,-301,0))*Matrix4x4.Rotate(Quaternion.Euler(0,0,-4));
            Text(0,-32,247,165,"ROB",136,Paper,Left,headline);
            Text(199,6,90,118,"&",91,Paper,Left,headline);
            GUI.DrawTexture(new Rect(274,84,74,14),stripes);
            Text(-15,76,510,165,"REPEAT",136,Yellow,Left,headline);
            GUI.matrix=prior;
            for (int i=0;i<titleChoices.Length;i++)
            {
                var rect=ChoiceArea(i);
                bool active=menuIndex==i;
                if(active)
                {
                    var skew=Matrix4x4.identity;
                    skew.m01=-.17f;
                    GUI.matrix=prior*Matrix4x4.Translate(new Vector3(rect.x+10,rect.y,0))*skew;
                    Panel(0,0,rect.width-10,rect.height,Yellow);
                    GUI.matrix=prior;
                    Text(rect.xMax-56,rect.y-2,40,58,">",32,Dark,TextAnchor.MiddleCenter,heavy);
                }
                Text(rect.x+22,rect.y,rect.width-80,rect.height,MenuLabel(titleChoices[i]).ToUpperInvariant(),33,active?Dark:Paper,Left,headline);
            }
            Key(-606,351,"↑"); Key(-567,351,"↓");
            Text(-523,332,100,38,"Navigate",18,Paper,Left);
            Key(-420,351,"ENTER");
            Text(Pad.Active?-376:-337,332,110,38,"Select",18,Paper,Left);
            if (choosingTips || choosingSave || settingsOpen || controlsOpen || confirmingLeave)
                Panel(-w,-h,2*w,2*h,new Color(.02f,.06f,.07f,.83f));
            if (choosingTips) DrawTipsChoice();
            else if (choosingSave)
            {
                Card(-370,-307,740,614);
                GUI.DrawTexture(new Rect(-334,-271,74,9),stripes);
                Text(-334,-253,655,83,"LOAD GAME",62,Paper,Left,headline);
                for(int i=0;i<slots.Length;i++) DrawSlotRow(i);
                controls.Button(LoadBack,"ESC","Back",Slate,LoadBack.Contains(menuPointer),center:true);
                if(Time.unscaledTime<saveNoticeUntil) Text(-310,310,620,45,slotNotice,21,Coral);
            }
            else if (settingsOpen || controlsOpen) DrawPause();
            else if (confirmingLeave) DrawLeaveConfirmation();
        }

        void DrawOptionsBack() => controls.Button(OptionsBack,"ESC",titleScreen?"Back":settingsMenu?"Back to settings":"Back to pause",
            Slate,OptionsBack.Contains(menuPointer),center:true);

        float PauseTop => -235-(PauseChoices.Length-4)*33;

        void DrawPauseChoices()
        {
            var choices=PauseChoices;
            float top=PauseTop;
            Card(-300,top,600,-2*top);
            float width=garage?100:Mathf.Max(162,JobTitle.Length*12);
            Panel(-262,top+34,width,34,Yellow,4);
            Text(-262,top+34,width,34,garage?"GARAGE":JobTitle,17,Dark,TextAnchor.MiddleCenter,heavy);
            Text(-262,top+77,524,76,settingsMenu?"SETTINGS":"PAUSED",62,Paper,Left,headline);
            for(int i=0;i<choices.Length;i++)
            {
                Color selected=choices[i]==MenuChoice.Abandon ? Coral : Yellow;
                string binding=choices[i] switch
                {
                    MenuChoice.Resume or MenuChoice.Back => "ESC",
                    MenuChoice.Missions when Pad.Active => "NORTH",
                    _ => null
                };
                controls.Button(ChoiceArea(i),binding,MenuLabel(choices[i]),menuIndex==i?selected:Slate,
                    false,light:menuIndex==i,center:true);
            }
            if (!settingsMenu && !district && (store || garage)) controls.Button(TipsToggle,"F1",career.tutorialEnabled?"Skip tutorial":"Enable tips",Slate,
                TipsToggle.Contains(menuPointer),center:true);
            if (!confirmingLeave) return;
            Panel(-Screen.width/UiScale,-Screen.height/UiScale,2*Screen.width/UiScale,2*Screen.height/UiScale,new Color(.02f,.06f,.07f,.88f));
            DrawLeaveConfirmation();
        }

        void DrawLeaveConfirmation()
        {
            Card(-300,-143,600,286);
            GUI.DrawTexture(new Rect(-262,-108,74,9),stripes);
            Text(-262,-93,532,72,AbandonSelected?"ABANDON ROBBERY?":titleScreen?"QUIT GAME?":"RETURN TO MAIN MENU?",55,Paper,Left,headline);
#if UNITY_EDITOR
            if(PracticeJob) Text(-262,-15,524,40,"Leave this haul and return to Alpha Levels?",22,Paper,Left);
            else
#endif
            if (AbandonSelected)
            {
                Text(-262,-23,524,30,"You’ll lose your backpack contents and loaded magazine.",19,Paper,Left);
                Text(-262,5,524,30,"Return to the garage with your weapons and stash intact.",19,Mint,Left);
            }
            else if (titleScreen) Text(-262,-15,524,40,"Are you sure you want to quit?",22,Paper,Left);
            else
            {
                Text(-262,-23,524,30,leaveSaveReminder,21,Yellow,Left,heavy);
                Text(-262,5,524,30,"You’ll lose all unsaved progress.",20,Paper,Left);
            }
            controls.Button(CancelLeave,"ESC","Cancel",Slate,CancelLeave.Contains(menuPointer),center:true);
            controls.Button(AcceptLeave,"ENTER",AbandonSelected?"Abandon":titleScreen?"Quit Game":"Main Menu",Coral,
                AcceptLeave.Contains(menuPointer),light:true,center:true);
        }
    }
}
