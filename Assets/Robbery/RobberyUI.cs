using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        internal static readonly Color Paper = new Color32(255,245,222,255);
        internal static readonly Color Mint = new Color32(148,237,188,255);
        internal static readonly Color Dark = new Color32(19,34,36,255);
        internal static readonly Color Chip = new Color32(16,30,32,253);
        internal static readonly Color Yellow = new Color32(255,202,72,255);
        internal static readonly Color Coral = new Color32(255,136,109,255);
        internal static readonly Color Muted = new Color32(180,195,188,255);
        internal static readonly Color Slate = new Color32(43,60,62,255);
        const TextAnchor Left = TextAnchor.MiddleLeft, Right = TextAnchor.MiddleRight;
        static float UiScale => Mathf.Min(Screen.width/1440f, Screen.height/810f);
        internal static string DiscardName(Backpack bag,int index) =>
            bag.ItemAt(index).IsWeapon ? bag.ItemAt(index).WeaponInfo.FullLabel :
            bag.ItemAt(index).IsAccess ? bag.ItemAt(index).AccessName.ToUpperInvariant() :
            bag.ItemAt(index).IsJewelry ? bag.ItemAt(index).UnitName.ToUpperInvariant()+" × "+bag.ItemAt(index).Quantity :
            bag.ItemAt(index).IsAmmo ? bag.ItemAt(index).AmmoLabel.ToUpperInvariant() :
            bag.IsTool(index) ? bag.ItemAt(index).ToolLabel.ToUpperInvariant() :
            bag.IsBag(index) ? bag.ItemAt(index).Bag.title.ToUpperInvariant()+" AND "+Money(bag.ItemAt(index).Worth) : Money(bag.ItemAt(index).Cash);

        internal static string Money(int value) => "$"+value.ToString("N0",CultureInfo.InvariantCulture);

        Font body, heavy, headline;
        Texture2D weaponHudFill;
        Texture2D flagIcon, bagIcon, diamondIcon, duffleIcon, receipt, stripes, rings, callIcon, surrenderIcon, restrainedIcon, bundleIcon, picksIcon, cylinderIcon;
        GUIStyle label;
        bool controlsOpen;

        void LoadStyle()
        {
            controls ??= new InteractionUI();
            body = Resources.Load<Font>("JobUI/Barlow-SemiBold");
            heavy = Resources.Load<Font>("JobUI/Barlow-ExtraBold");
            headline = Resources.Load<Font>("JobUI/BarlowCondensed-ExtraBoldItalic");
            flagIcon = Resources.Load<Texture2D>("JobUI/Flag");
            diamondIcon = Resources.Load<Texture2D>("JobUI/Diamond");
            bagIcon = Resources.Load<Texture2D>("JobUI/Bag");
            picksIcon=Resources.Load<Texture2D>("JobUI/Lockpicks");
            cylinderIcon=Resources.Load<Texture2D>("JobUI/LockCylinder");
            bundleIcon=Resources.Load<Texture2D>("JobUI/TieBundle");
            restrainedIcon=Resources.Load<Texture2D>("JobUI/Restrained");
            receipt = Resources.Load<Texture2D>("JobUI/Receipt");
            stripes = Resources.Load<Texture2D>("JobUI/Stripes");
            rings = Resources.Load<Texture2D>("JobUI/Rings");
            callIcon = Resources.Load<Texture2D>("JobUI/CallReceiver");
            surrenderIcon = Resources.Load<Texture2D>("JobUI/Surrender");
            label = new GUIStyle { clipping = TextClipping.Clip };
        }

        // The style tokens are authored in sRGB. The URP camera composites in linear space.
        internal static Color Tint(Color c) => QualitySettings.activeColorSpace==ColorSpace.Linear ? c.linear : c;

        internal static void Panel(float x,float y,float w,float h,Color color,float radius=0)
        {
            if (w<=0 || h<=0) return;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(color),0,radius);
        }

        internal static void Card(float x,float y,float w,float h)
        {
            Panel(x,y+7,w,h,new Color(0,0,0,.23f),10);
            Panel(x,y,w,h,Dark,9);
        }

        void Text(float x,float y,float w,float h,string text,int size,Color color,
            TextAnchor alignment=TextAnchor.MiddleCenter, Font face=null)
        {
            label.font=face ? face : body;
            label.fontSize=size;
            label.alignment=alignment;
            label.normal.textColor=label.hover.textColor=Tint(color);
            GUI.Label(new Rect(x,y,w,h),text,label);
        }

        InteractionUI controls;
        void Key(float x,float y,string key) => controls.Key(x,y,key);
        void Hint(float x,float y,string key,string title,bool danger=false,int size=21) =>
            controls.Hint(x,y,key,title,danger,size);

        // Inventory and pause use one relative pointer so Tab never releases the OS cursor.
        Vector2 menuPointer;
        Rect? pressedButton;
        Texture2D pointerIcon;

        void UpdateMenuPointer(Mouse mouse)
        {
            if (UiScale<=0) return;
            if(Pad.Active){pressedButton=null;if(mode!=ScreenMode.Map)menuPointer=new Vector2(-2000,-2000);return;}
            InteractionUI.UpdatePointer(ref menuPointer,mouse,UiScale,Time.frameCount>ignoreLookUntil,
                MenuSpeed);
            if (!mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame)
                pressedButton=null;
        }

        void DrawMenuPointer()
        {
            if (Pad.Active || !hasFocus || !PointerCaptured || Event.current.type!=EventType.Repaint) return;
            InteractionUI.Pointer(menuPointer,ref pointerIcon);
        }

        internal bool ActionButton(Rect r,string key,string title,Color fill,bool light=false,bool danger=false)
        {
            bool hover=r.Contains(mode==ScreenMode.Backpack ? BagPointer : menuPointer);
            controls.Button(r,key,title,fill,hover,light,danger,center:mode!=ScreenMode.Backpack);
            if (Pad.Active || !GUI.enabled || !hasFocus || !hover || Event.current.type!=EventType.Repaint) return false;
            var mouse=Mouse.current;
            if (mouse==null) return false;
            if (mouse.leftButton.wasPressedThisFrame) pressedButton=r;
            if (!mouse.leftButton.wasReleasedThisFrame || pressedButton!=r) return false;
            pressedButton=null;
            return true;
        }

        // Fullscreen activities own the whole frame. Input and simulation still follow ScreenMode.
        internal interface IFullscreenActivity
        {
            void Draw(Robbery game,float halfW,float halfH);
        }

        readonly LockpickingActivity lockpickingActivity=new();
        readonly ComputerActivity computerActivity=new();

        internal IFullscreenActivity FullscreenActivity => mode switch
        {
            ScreenMode.Playing when bankView!=null => bankActivity,
            ScreenMode.Playing when activeLock!=null => lockpickingActivity,
            ScreenMode.Robme => computerActivity,
            _ => null
        };

        void OnGUI()
        {
            float scale=UiScale;
            if (scale<=0 || (!titleScreen && !InJob && !garage && !district) || backdrop.Capturing) return;
            if (label==null || controls==null) LoadStyle();
            var previous=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f,0),
                Quaternion.identity,Vector3.one*scale);
            float halfW=Screen.width/(2*scale), halfH=Screen.height/(2*scale);
#if UNITY_EDITOR || DEBUG
            if(consoleOpen) { DrawConsole(halfW,halfH); GUI.matrix=previous; return; }
            if(!titleScreen && !travel.Loading && mode==ScreenMode.Playing && FullscreenActivity==null)
            {
                if(debug.Layers.Count>0 && Event.current.type==EventType.Repaint) DrawDiagnostics(scale,halfW,halfH);
                if(debug.HideHud) { GUI.matrix=previous; return; }
            }
#endif
            if (titleScreen)
            {
#if UNITY_EDITOR || RR_ALPHA_LEVELS
                if (alphaWorld) DrawAlphaVisit(halfW,halfH);
                else
#endif
                {
                    DrawTitle(halfW,halfH);
                    DrawMenuPointer();
                }
            }
            else if (travel.Loading) travel.DrawTravel(halfW,halfH);
            else if (FullscreenActivity is { } activity)
            {
                activity.Draw(this,halfW,halfH);
                if (mode==ScreenMode.Playing && store && Event.current.type==EventType.Repaint)
                    DrawArrest(-halfH+4,compact:true);
            }
            else if (mode==ScreenMode.Playing)
            {
                if (Event.current.type==EventType.Repaint)
                {
                    DrawHud(halfW,halfH,scale);
                    DrawVitals(halfW,halfH);
                    DrawTutorial(halfW,halfH);
                    if (CrosshairVisible) InteractionUI.Crosshair();
                    if (store || (garage && garagePrompt == null && !pickup)) travel.DrawArrival(garage != null,halfW,halfH);
                }
            }
            else
            {
                backdrop.Draw(halfW,halfH);
                if (mode==ScreenMode.Brief) travel.DrawBrief(this,halfW,halfH,ResumeGarage,RequestExit);
                else if (mode==ScreenMode.ConfirmExit)
                    travel.DrawExitWarning(this,garage != null,CancelExit,ConfirmExit);
                else if (manual && mode is ScreenMode.Stash or ScreenMode.Backpack) DrawGuide();
                else if (jewelGrid!=null) DrawJewelry();
                else if (mode==ScreenMode.Stash)
                {
                    stash.Draw(menuPointer);
                    DrawToast(-ToastWidth/2,-302);
                }
                else if (mode==ScreenMode.Backpack) DrawInventory();
#if UNITY_EDITOR || RR_ALPHA_LEVELS
                else if (AlphaLive && mode==ScreenMode.Map) DrawAlphaMap();
#endif
                else if (mode==ScreenMode.Map) DrawMap();
                else if (mode==ScreenMode.Pause) DrawPause();
                else if (mode==ScreenMode.SaveGame) DrawSaveGame();
                else DrawReceipt();
                if (!journal && !manual && jewelGrid==null) DrawMenuTip();
                DrawMenuPointer();
            }
            GUI.matrix=previous;
        }

#if UNITY_EDITOR
        bool showTactics;
        void DrawTactics(float x,float y)
        {
            Panel(x,y,405,40+58*store.patrol.Length,Dark,8);
            Text(x+12,y+4,380,26,"F3    COP TACTICS     "+store.TeamTarget,16,Yellow,Left,heavy);
            foreach (var cop in store.patrol)
            {
                y+=30;
                string state=cop.Health.Incapacitated ? "Down" : !cop.Ready ? "Off duty" :
                    $"{cop.Assignment}   /   sight {(cop.SeesPlayer?"yes":"no")}   /   suspicion {cop.Vision.Suspicion:P0}";
                Text(x+12,y,380,28,state,17,Paper,Left,heavy);
                y+=28;
                if (!cop.Ready) continue;
                var point=cop.Destination;
                var p=cop.Profile;
                string scores=cop.Assignment is Store.Duty.Chase or Store.Duty.Flank ?
                    $"   Chase {p.chaseScore:F1}   Flank {(cop.Choice.Available?cop.Choice.FlankScore.ToString("F1"):"-")}   {cop.Choice.Remaining:F2}s" : "";
                Text(x+12,y,380,25,$"Goal {point.x:F1}, {point.z:F1}"+scores,16,Muted,Left);
            }
        }
#endif
        // Aiming belongs to the gameplay HUD, independent of cursor capture
        // and which device supplied the most recent input.
        bool CrosshairVisible => hasFocus && !Stunned && mode==ScreenMode.Playing && FullscreenActivity==null;

        void DrawHud(float halfW,float halfH,float scale)
        {
            if (store) DrawTaserEffects(halfW,halfH,scale);
            if (store) DrawJobObjective(halfW,halfH,scale);
            var compass=new Vector2(112-halfW,110-halfH);
            if (district)
            {
                DrawTimer(36-halfH);
                DrawCompass(compass);
            }
#if UNITY_EDITOR || RR_ALPHA_LEVELS
            if (AlphaLive)
            {
                DrawTimer(36-halfH);
                DrawAlphaCompass(compass);
                DrawAlphaPeople(halfW,halfH);
            }
#endif
            DrawBagHud(halfW-40,36-halfH);
            if (store)
            {
#if UNITY_EDITOR
                if (showTactics) DrawTactics(36-halfW,148-halfH);
#endif
                if (Stunned) DrawStun(halfH-(store.Arrest.Progress>0 ? 323 : 205));
                else DrawDispatchNotice(halfH-197);
                DrawArrest(halfH-205);
            }
            DrawWeaponHud(40-halfW,halfH-118);
            if (weapons.PistolInHand)
                Text(halfW-240,halfH-85,200,48,$"{ammo.Loaded} / {ammo.Total}",34,Color.white,Right,headline);
            if (!Stunned && (!store || store.Arrest.Progress<=0)) DrawPrompt(InteractionUI.PromptY(halfH));
        }

        void DrawWeaponHud(float x,float y)
        {
            if (!weaponHudFill)
                weaponHudFill=SlotGradient(new Color32(75,74,51,255),new Color32(27,41,38,255),new Vector2(46,27));
            var items=weapons.Loadout.Items;
            for (int i=0;i<items.Count;i++)
            {
                var item=items[i];
                DrawHudSlot(x,y,item,weapons.SelectedSlot==item.Type);
                x+=132;
            }
        }

        void DrawHudSlot(float x,float y,WeaponLoadout.Item item,bool active)
        {
            var icon=item.Icon;
            float width=item.Width;
            Color ink=active ? Yellow : Paper;
            Panel(x,y+3,124,82,new Color(0,0,0,.2f),9);
            Panel(x,y,124,82,active ? Yellow : new Color32(67,82,83,255),9);
            if (active)
                GUI.DrawTexture(new Rect(x+2,y+2,120,78),weaponHudFill,ScaleMode.StretchToFill,true,0,Color.white,0,7);
            else Panel(x+2,y+2,120,78,new Color32(16,30,32,255),7);

            var previous=GUI.matrix;
            var center=new Vector3(x+79,y+30,0);
            if (item.Type!=WeaponType.Fists)
                GUI.matrix=previous*Matrix4x4.Translate(center)*Matrix4x4.Rotate(Quaternion.Euler(0,0,-7))*Matrix4x4.Translate(-center);
            var rect=new Rect(center.x-width/2,y+8,width,52);
            GUI.DrawTexture(rect,icon,ScaleMode.ScaleToFit,true,0,new Color(0,0,0,.38f),0,0);
            rect.y-=4;
            GUI.DrawTexture(rect,icon,ScaleMode.ScaleToFit);
            GUI.matrix=previous;
            controls.Keycap(new Rect(x+12,y+12,29,29),item.Binding,ink,Dark,18);
            Text(x+12,y+52,110,25,item.Label,18,ink,Left,headline);
        }

        int displayedSecond = -1;
        string timerText;
        string RobberyTime
        {
            get
            {
                int seconds = (int)robberySeconds;
                if (seconds != displayedSecond || timerText == null)
                {
                    displayedSecond = seconds;
                    timerText = string.Format(CultureInfo.InvariantCulture,"{0:00}:{1:00}",seconds/60,seconds%60);
                }
                return timerText;
            }
        }

        const float TimerHalfWidth = 86;

        static void StopwatchIcon(float x,float y,float scale,Color ink,Color face)
        {
            var prior = GUI.matrix;
            GUI.matrix = prior * Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,Vector3.one*scale);
            Panel(-2,-14,4,6,ink,1);
            Panel(-5,-16,10,3,ink,1.5f);
            Panel(-13,-11,26,26,ink,13);
            Panel(-10,-8,20,20,face,10);
            GUI.matrix *= Matrix4x4.TRS(new Vector3(0,2,0),Quaternion.Euler(0,0,36),Vector3.one);
            Panel(-1.6f,-8,3.2f,10,ink,1.6f);
            GUI.matrix = prior;
        }

        void DrawJobObjective(float halfW,float halfH,float scale)
        {
            markerCount=0;
            DrawConversation(scale);
            DrawKnockouts(scale);
            if (store.Security!=null) DrawOfficer(scale,store.Security,Store.SecuritySlot);
            for(int i=0;i<store.patrol.Length;i++) DrawOfficer(scale,store.patrol[i],i);
            for (int i=0;i<store.Witnesses.Length;i++) DrawAwareness(scale,store.Witnesses[i],i);
            if (district) return;
            var pos=player.transform.position;
            bool outdoors=!store.Inside(pos);
            string objective=store.Warning ? "Leave the restricted area" : store.ExitBlocked ? "LOSE THE COPS" : !enteredShop ? (store.Royale ? "Enter Royale" : store.Market ? "Enter 8/12 Market" : "Enter the corner shop") :
                outdoors || JobHaul>0 || taken==store.RegisterStacks ? "Reach the exit in front of the shop" :
                targetingSafe ? "Take cash" : store.Royale && !opened ? "Smash a case and take jewelry" : store.Directed && !store.CashAvailable ?
                "Wait for the cashier" : !opened ? "Open the register" : "Take cash";
            DrawObjectivePanel(halfW,halfH,store.Royale ? "R O Y A L E" : store.Market ? "8 / 1 2   M A R K E T" : "C O R N E R   S H O P",objective);
        }

        void DrawTimer(float y)
        {
            Panel(-TimerHalfWidth,y,TimerHalfWidth*2,74,Chip,9);
            StopwatchIcon(-51,y+37,1.1f,Yellow,Chip);
            Text(-30,y,105,74,RobberyTime,RobberyTime.Length>5 ? 34 : 41,Paper,TextAnchor.MiddleCenter,headline);
        }

        void DrawObjectivePanel(float halfW,float halfH,string location,string objective)
        {
            float x=40-halfW,y=36-halfH;
            DrawTimer(y);
            label.font=body;
            label.fontSize=24;
            float width=96+label.CalcSize(new GUIContent(objective)).x;
            Panel(x,y,width,85,Chip,9);
            Panel(x,y,6,85,Yellow,3);
            GUI.DrawTexture(new Rect(x+25,y+26,33,33),flagIcon,ScaleMode.ScaleToFit,true,0,Tint(Yellow),0,0);
            Text(x+73,y+11,200,24,location,14,Yellow,Left,heavy);
            Text(x+73,y+32,width-75,40,objective,24,Paper,Left);
        }

        const int BalanceFontSize=34;
        const float BalanceHeight=62;

        void DrawBagHud(float right,float y)
        {
            var storage=garage ? career.inventory.stash : null;
            int cash=CarriedCash, stored=storage?.Value ?? 0;
            int jewels=CarriedValue-cash, storedJewels=(storage?.LootValue ?? 0)-stored;
            label.font=headline;
            label.fontSize=BalanceFontSize;
            float Column(int amount) => Mathf.Max(86,Mathf.Ceil(label.CalcSize(new GUIContent(Money(amount))).x)+4);
            float cashWidth=Column(Mathf.Max(cash,stored));
            int maxJewels=Mathf.Max(jewels,storedJewels);
            float width=76+cashWidth+(maxJewels>0 ? 54+Column(maxJewels) : 0);
            float x=right-width;
            Panel(x,y,width,garage ? BalanceHeight*2 : BalanceHeight,Chip,9);
            DrawBalanceRow(x,y,right,cashWidth,cash,jewels,false);
            y+=BalanceHeight;
            if (garage)
            {
                Panel(x+18,y,width-36,1,Slate);
                DrawBalanceRow(x,y,right,cashWidth,stored,storedJewels,true);
                y+=BalanceHeight;
            }
            else if (store && store.Dispatch.Heat!=Crime.None)
            {
                DrawPolice(right,y+14);
                y+=74;
            }
            DrawToast(right-ToastWidth,y+14);
        }

        void DrawBalanceRow(float x,float y,float right,float cashWidth,int cash,int jewels,bool chest)
        {
            if (chest)
            {
                Panel(x+18,y+18,32,26,Paper,4);
                Panel(x+21,y+21,26,20,Chip,1);
                Panel(x+19,y+27,30,3,Paper);
                Panel(x+30,y+26,8,8,Paper,1);
            }
            else GUI.DrawTexture(new Rect(x+18,y+15,32,32),bagIcon,ScaleMode.ScaleToFit,true,0,Tint(Paper),0,0);
            Text(x+58,y,cashWidth,BalanceHeight,Money(cash),BalanceFontSize,Mint,Right,headline);
            if (jewels<=0) return;
            float gem=x+58+cashWidth+18;
            GUI.DrawTexture(new Rect(gem,y+18,26,26),diamondIcon,ScaleMode.ScaleToFit,true,0,Tint(Yellow),0,0);
            Text(gem+36,y,right-18-(gem+36),BalanceHeight,Money(jewels),BalanceFontSize,Yellow,Right,headline);
        }

        void DrawBodyOptions(float y,string action,string other)
        {
            if (other==null) { controls.Prompt(y,action,true,"G"); return; }
            Panel(-210,y-36,420,72,Chip,9);
            Hint(-187,y,"G",action,true,22);
            Panel(0,y-16,1,32,Slate);
            Hint(22,y,"F",other,true,22);
        }

        static string AccessPrompt(string id,bool has) => id==ItemDefinition.StaffKey
            ? (has ? "Use staff key" : "Staff key required")
            : (has ? "Use staff keycard" : "Staff keycard required");

        void DrawPrompt(float y)
        {
            if (dragBody)
            {
                controls.Prompt(y,"Release to let go",true,"G");
                return;
            }
#if UNITY_EDITOR || RR_ALPHA_LEVELS
            if (AlphaLive && !pickup && warning<=0) { DrawAlphaAction(y); return; }
#endif
            if ((canBash && tieTarget==null) || canDrag)
            {
                string action=canDrag ? "Hold to drag" : "Knock out";
                string other=pocketTarget!=null ? (stealing ? "Pickpocket" : "Loot") : canThreaten ? "Threaten" : null;
                DrawBodyOptions(y,action,other);
                return;
            }
            if (warning>0)
            {
                Panel(-236,y-36,472,72,Chip,9);
                Text(-220,y-20,250,40,message,21,Coral,Left);
                Hint(40,y,"TAB","Backpack",false,19);
                return;
            }
            if(aimedStock!=null){controls.Prompt(y,aimedStock.Grid.Delivery!=null?"Deliver parcel":"Search "+aimedStock.Title.ToLowerInvariant(),aimedStock.IllegalSearch,"E");return;}
            if(bankFocus!=null) { controls.Prompt(y,BankHint(bankFocus),true,"E");
                if(BankCash(bankFocus))Panel(-105,y+30,210*Mathf.Clamp01(elapsed/LootDuration),6,Mint,3);
                if(BankTask(bankFocus) is string task)controls.Prompt(y-54,task,true,"F"); return; }
            if (pickup)
            {
                Panel(-180,y-36,360,72,Chip,9);
                if(pickup.ShelfStock){controls.Prompt(y,"Steal "+pickup.Content.UnitName.ToLowerInvariant(),true,"E");return;}
                if (pickup.Content.IsWeapon) { Hint(-156,y,"E","Pick up "+pickup.Content.WeaponInfo.Name); return; }
                if (pickup.Content.IsAccess) { Hint(-156,y,"E","Pick up "+pickup.Content.AccessName.ToLowerInvariant()); return; }
                if (pickup.Content.IsJewelry) { Hint(-156,y,"E","Pick up "+pickup.Content.UnitName,false,18); return; }
                if (pickup.Content.IsAmmo) { Hint(-156,y,"E","Pick up "+pickup.Content.AmmoLabel.ToLowerInvariant(),false,18); return; }
                if (pickup.Content.IsTool) { Hint(-156,y,"E","Pick up "+pickup.Content.ToolLabel.ToLowerInvariant()); return; }
                if (pickup.Content.IsBag) Hint(-156,y,"E","Pick up "+pickup.Content.Bag.title,false,17);
                else Hint(-156,y,"E","Pick up cash");
                Text(78,y-20,84,40,Money(pickup.Content.Worth),20,Mint,Right,heavy);
                return;
            }
            if (!store)
            {
                if (garagePrompt != null) controls.Prompt(y,garagePrompt);
                return;
            }
            if (tieTarget!=null)
            {
                float tieWidth=canBash ? 568 : pocketTarget!=null ? 380 : 262;
                Panel(-tieWidth/2,y-36,tieWidth,72,Chip,9);
                bool ready=bag.ZipTieIndex>=0;
                Hint(20-tieWidth/2,y,"E",ready?"Hold to restrain":"Zip tie required",true,22);
                if (!ready) controls.Disabled(-tieWidth/2,y-36,240,72);
                if (pocketTarget!=null)
                {
                    Hint(263-tieWidth/2,y,"F","Loot",true,22);
                    if (canBash) Hint(102,y,"G","Knock out",true,22);
                    if (tieElapsed>0) controls.Disabled(55,y-36,135,72);
                }
                if (tieElapsed>0) Panel(12-tieWidth/2,y+26,(tieWidth-24)*Mathf.Clamp01(tieElapsed/TieDuration),5,Yellow,2);
                return;
            }
            if (pocketTarget!=null)
            {
                controls.Prompt(y,stealing ? "Pickpocket" : "Loot",danger:true);
                return;
            }
            if (canCompliment || canThreaten)
            {
                bool both=canCompliment && canThreaten;
                float w=both?400:212;
                Panel(-w/2,y-36,w,72,Chip,9);
                if (both) Panel(8,y-16,1,32,Slate);
                if (canCompliment) Hint(24-w/2,y,"E","Compliment",false,23);
                if (canThreaten) Hint(both?32:-82,y,"F","Threaten",true,23);
                return;
            }
            if (office==Store.OfficeTarget.GlassPanel)
            {
                controls.Prompt(y,"Disable glass alarm",danger:true);
                if(facts?.inspected==false) controls.Prompt(y-54,"Inspect alarm",false,"E");
                else if(bag.SmallestStack("bypass")>=0) controls.Prompt(y-54,"Bypass for 60 seconds",true,"E");
                return;
            }
            if (office==Store.OfficeTarget.Glass)
            {
                controls.Prompt(y,"Smash glass",danger:true);
                return;
            }
            if (office==Store.OfficeTarget.Jewelry)
            {
                var tray=store.TargetTray;
                if(tray.Next!=null) controls.Prompt(y,tray.Capacity>1 ? "Search display case" : "Take "+Jewelry.Name(tray.Next).ToLowerInvariant(),true,"E");
                return;
            }
            if (office!=Store.OfficeTarget.None && !targetingSafe)
            {
                string access=store.RequiredAccess(office);
                if (access!=null)
                {
                    bool has=bag.SmallestStack(access)>=0;
                    string title=AccessPrompt(access,has);
                    controls.Prompt(y,title,true,"E",has);
                    return;
                }
                string action=office switch
                {
                    Store.OfficeTarget.PickDoor=>bag.PickCount>0?"Pick staff door":"Lockpick required",
                    Store.OfficeTarget.PickSafe=>bag.PickCount>0?"Pick safe":"Lockpick required",
                    Store.OfficeTarget.OpenDoor=>"Open door", Store.OfficeTarget.CloseDoor=>"Close door",
                    Store.OfficeTarget.OpenSafe=>"Open safe", _=>"Close safe"
                };
                bool locked=office is Store.OfficeTarget.PickDoor or Store.OfficeTarget.PickSafe;
                bool illegal=store.StaffPassage || office is not (Store.OfficeTarget.OpenDoor or Store.OfficeTarget.CloseDoor);
                controls.Prompt(y,action,illegal,"E",!locked || bag.PickCount>0);
                return;
            }
            if (!focused) return;
            bool collect=opened || targetingSafe;
            if (!collect && !LootEmpty) { controls.Prompt(y,"Open register",true,"E"); return; }
            float width=collect && !LootEmpty ? 354 : 248;
            Panel(-width/2,y-36,width,72,Chip,9);
            if (LootEmpty) Text(-124,y-25,248,50,targetingSafe?"Safe empty":"Register empty",22,Paper);
            else
            {
                Hint(-154,y,"E","Hold to steal cash",true,20);
                Text(74,y-20,82,40,"+"+Money(store.CashAmount(targetingSafe,targetingPile,taken)),22,Mint,Right,heavy);
                Panel(-174,y+30,348*Mathf.Clamp01(elapsed/LootDuration),6,Mint,3);
            }
        }
    }
}
