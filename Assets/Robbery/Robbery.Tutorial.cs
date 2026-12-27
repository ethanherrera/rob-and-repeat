using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    [System.Flags]
    internal enum Lesson
    {
        None=0, Move=1, Mobility=2, Kit=4, Door=8, Arrival=16, Gun=32, Knife=64,
        Cashier=128, Tie=256, Register=512, Collect=1024, Cash=2048, Call=4096,
        Pursuit=8192, Return=16384, Save=32768, Computer=65536, Pack=131072,
        Stash=262144, Brief=524288, Results=1048576, Home=2097152,
        All=(1<<22)-1
    }

    public sealed partial class Robbery
    {
        bool choosingTips, skipTips;
        static readonly Rect WithTips=new(-306,22,296,66), WithoutTips=new(10,22,296,66);
        static readonly Rect TipsBack=new(-306,109,158,51);
        static readonly Rect TipsToggle=new(-156,321,312,55);

        void ChooseTips(Keyboard key,Mouse mouse)
        {
            if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || MenuClick(TipsBack,mouse))
            {
                choosingTips=false;
                pressedButton=null;
                return;
            }
            if ((key.leftArrowKey.wasPressedThisFrame || Pad.X<0)) skipTips=false;
            if ((key.rightArrowKey.wasPressedThisFrame || Pad.X>0)) skipTips=true;
            if (key.tabKey.wasPressedThisFrame || (key.upArrowKey.wasPressedThisFrame || Pad.Y<0) ||
                (key.downArrowKey.wasPressedThisFrame || Pad.Y>0)) skipTips=!skipTips;
            if (mouse.delta.ReadValue()!=Vector2.zero && (WithTips.Contains(menuPointer)||WithoutTips.Contains(menuPointer)))
                skipTips=WithoutTips.Contains(menuPointer);
            if (MenuClick(WithTips,mouse)) skipTips=false;
            else if (MenuClick(WithoutTips,mouse)) skipTips=true;
            else if (!Enter(key)) return;
            choosingTips=false;
            pressedButton=null;
            var data=GameSaveData.NewCareer();
            data.tutorialEnabled=!skipTips;
            StartCareer(data);
        }

        void DrawTipsChoice()
        {
            Card(-345,-195,690,390);
            GUI.DrawTexture(new Rect(-306,-156,74,10),stripes);
            Text(-306,-139,612,73,"TUTORIAL TIPS?",61,Paper,Left,headline);
            Text(-306,-64,612,68,"Get a few tips in the garage and on your first job.\nYou can always open Controls or Thief’s Guide.",22,Paper,Left);
            controls.Button(WithTips,skipTips?null:"ENTER","Play with tips",skipTips?Slate:Yellow,false,light:!skipTips,center:true);
            controls.Button(WithoutTips,skipTips?"ENTER":null,"Skip tutorial",skipTips?Yellow:Slate,false,light:skipTips,center:true);
            controls.Button(TipsBack,"ESC","Back",Slate,TipsBack.Contains(menuPointer),center:true);
            Text(-114,109,420,51,"Same starting gear either way.",19,Muted,Right);
        }

        Lesson currentTip, menuTip;
        float tipLeft, quietTime;
        bool moved;
        bool Seen(Lesson lesson) => (career.lessons & lesson)!=0;

        // The district has one optional route per visit. It never consumes the
        // standalone job lessons or writes a waypoint on the player's behalf.
        enum FirstJob { Off, Shop, Take, Exit }
        FirstJob firstJob;
        int FirstShop => district.Spawn==MissionBend.Parking ? 0 : 1;
        bool CanToggleTips => !district || firstJob!=FirstJob.Off;

        void BeginFirstJob()
        {
            if (career.progress.raids!=0 || Seen(Lesson.Home)) return;
            firstJob=FirstJob.Shop;
            RefreshRouteTip();
        }

        void GuideToExit()
        {
            if (firstJob is not (FirstJob.Shop or FirstJob.Take)) return;
            firstJob=FirstJob.Exit;
            RefreshRouteTip();
        }

        void RefreshRouteTip()
        {
            currentTip=!career.tutorialEnabled ? Lesson.None : firstJob switch {
                FirstJob.Shop=>Lesson.Arrival, FirstJob.Exit=>Lesson.Cash, _=>Lesson.None
            };
            tipLeft=7;
        }

        void EnterTutorialScreen(ScreenMode next)
        {
            menuTip=Lesson.None;
            if (district || career==null || !career.tutorialEnabled) return;
            var lesson=next switch {
                ScreenMode.Backpack=>Lesson.Pack, ScreenMode.Stash=>Lesson.Stash,
                ScreenMode.Brief=>Lesson.Brief, ScreenMode.Results=>Lesson.Results,
                _=>Lesson.None
            };
            if (lesson==Lesson.None || Seen(lesson)) return;
            menuTip=lesson;
            career.lessons|=lesson;
        }

        bool ShowTip(Lesson lesson)
        {
            if (Seen(lesson)) return false;
            currentTip=lesson;
            career.lessons|=lesson;
            tipLeft=7;
            return true;
        }

        void TickTutorial(Keyboard key)
        {
            if (mode!=ScreenMode.Playing || FullscreenActivity!=null || Stunned) return;
            if (district)
            {
                if (firstJob==FirstJob.Shop && (enteredShop || store.AtBank && MissionBend.InBank(district.CityPoint(player.transform.position))))
                {
                    firstJob=FirstJob.Take;
                    currentTip=Lesson.None;
                }
                if (currentTip!=Lesson.None && !travel.Arriving && (tipLeft-=Time.deltaTime)<=0)
                    currentTip=Lesson.None;
                return;
            }
            if (!career.tutorialEnabled) return;
            float dt=Time.deltaTime;
            quietTime-=dt;
            tipLeft-=dt;
            moved|=Pad.Move.sqrMagnitude>.01f || key.wKey.isPressed || key.aKey.isPressed || key.sKey.isPressed || key.dKey.isPressed;
            if (currentTip!=Lesson.None && (tipLeft<=0 || TipDone()))
            {
                currentTip=Lesson.None;
                quietTime=1.2f;
            }
            if (store)
            {
                if (Seen(Lesson.Home)) { currentTip=Lesson.None; return; }
                if (store.ExitBlocked && ShowTip(Lesson.Pursuit)) return;
                if (currentTip==Lesson.Pursuit) return;
                if (focused && (opened || targetingPile || targetingSafe) && !LootEmpty && ShowTip(Lesson.Collect)) return;
                if (focused && !opened && !targetingSafe && ShowTip(Lesson.Register)) return;
                if (JobHaul>0 && ShowTip(Lesson.Cash)) return;
                if (tieTarget!=null && ShowTip(Lesson.Tie)) return;
                if (canThreaten && canCompliment && ShowTip(Lesson.Cashier)) return;
                if (!Seen(Lesson.Call) && !store.ExitBlocked && currentTip!=Lesson.Collect)
                    foreach (var witness in store.Witnesses)
                        if (witness.Dialing && ShowTip(Lesson.Call)) return;
            }
            if (weapons.PistolInHand && ShowTip(Lesson.Gun)) return;
            if (weapons.ThreatWeapon==WeaponType.Knife && ShowTip(Lesson.Knife)) return;
            if (currentTip!=Lesson.None || quietTime>0) return;
            if (store)
            {
                if (!enteredShop && JobHaul<=0) ShowTip(Lesson.Arrival);
                return;
            }
            if (Seen(Lesson.Home))
            {
                if (!Seen(Lesson.Stash) && ShowTip(Lesson.Return)) return;
                if (ShowTip(Lesson.Save)) return;
                ShowTip(Lesson.Computer);
                return;
            }
            if (!moved && ShowTip(Lesson.Move)) return;
            if (moved && ShowTip(Lesson.Mobility)) return;
            if (!Seen(Lesson.Pack) && ShowTip(Lesson.Kit)) return;
            ShowTip(Lesson.Door);
        }

        bool TipDone() => currentTip switch {
            Lesson.Move=>moved, Lesson.Mobility=>crouched || sprinting,
            Lesson.Kit=>Seen(Lesson.Pack), Lesson.Door=>Seen(Lesson.Brief),
            Lesson.Gun=>!weapons.PistolInHand,
            Lesson.Knife=>weapons.ThreatWeapon!=WeaponType.Knife,
            Lesson.Register=>opened || !focused,
            Lesson.Collect=>JobHaul>0 || !focused, Lesson.Cashier=>!canThreaten,
            Lesson.Tie=>tieTarget==null, Lesson.Pursuit=>!store.ExitBlocked,
            Lesson.Arrival=>enteredShop, Lesson.Return=>Seen(Lesson.Stash),
            _=>false
        };

        bool DrawControllerTip(float x,float y,string title)
        {
            (string first,string action,string second,string detail) tip=currentTip switch
            {
                Lesson.Move=>("Left stick","Move","Right stick","Look around"),
                Lesson.Mobility=>("L3","Sprint forward","CROUCH","Crouch"),
                Lesson.Kit=>("TAB","Open your backpack","JUMP","Jump"),
                Lesson.Door=>("E","Use the orange garage door","ESC","Back out before leaving"),
                Lesson.Gun=>("RT","Hold to fire","WEST","Reload away from objects"),
                Lesson.Knife=>("RT","Swing","LT","Stab"),
                Lesson.Cashier=>("F","Threaten with a weapon","E","Open the register yourself"),
                Lesson.Tie=>("E","Hold to restrain with a zip tie",null,"Release to cancel."),
                Lesson.Register=>("E","Open the register",null,"You don’t need a weapon."),
                Lesson.Collect=>("E","Hold to collect cash",null,"Release when you’re done."),
                Lesson.Cash=>("TAB","Check capacity",null,"Cash fills duffles first."),
                Lesson.Return=>("E","Open the green chest","WEST","Quick transfer"),
                Lesson.Save=>("E","Use the typewriter",null,"Returning home doesn’t save."),
                Lesson.Computer=>("E","Use the computer","LT/RT","Browse sites"),
                _=>default
            };
            if(tip.first==null)return false;
            Card(x,y,414,153);
            Panel(x,y+12,5,129,Yellow,2);
            Text(x+23,y+8,370,44,title.ToUpperInvariant(),34,Yellow,Left,headline);
            Hint(x+23,y+73,tip.first,tip.action,false,17);
            if(tip.second!=null)Hint(x+23,y+116,tip.second,tip.detail,false,17);
            else Text(x+23,y+98,370,36,tip.detail,18,Paper,Left);
            return true;
        }

        void DrawTutorial(float halfW,float halfH)
        {
            if (!career.tutorialEnabled || currentTip==Lesson.None || Stunned || !hasFocus || district && travel.Arriving) return;
            var (title,bodyText)=currentTip switch {
                Lesson.Move=>("Move around","Use WASD to move and the mouse to look.\nExplore the garage at your own pace."),
                Lesson.Mobility=>("Get moving","Tap Shift while moving forward to sprint.\nC toggles crouch. Space jumps."),
                Lesson.Kit=>("Check your kit","Tab opens your backpack and pauses play.\nYour weapons have their own slots."),
                Lesson.Door=>("Head out","Press E at the orange garage door.\nYou can still back out."),
                Lesson.Arrival when district=>(Landmarks[FirstShop].name,"Try the register or pick another target."),
                Lesson.Cash when district=>(district.ExitName,"Walk here with zero Heat to leave."),
                Lesson.Arrival=>("First job","The timer counts up. Take what you can\nand return to the yellow street marker."),
                Lesson.Gun=>("Pistol","Left click to fire. Hold for more shots.\nR reloads a spare. 3 puts the gun away."),
                Lesson.Knife=>("Knife","Left click to swing. Right click to stab.\n1 and 2 switch slots. 3 puts it away."),
                Lesson.Cashier=>("Threaten","Press F with a weapon drawn to threaten.\nYou can also open the register yourself."),
                Lesson.Tie=>("Restrain","Hold E near a surrendered person to use\na zip tie. Release to cancel."),
                Lesson.Register=>("Open the till","Press E to open the register yourself.\nYou don’t need a weapon."),
                Lesson.Collect=>("Take cash","Aim at the cash and hold E to collect.\nRelease whenever you want to stop."),
                Lesson.Cash=>("Your haul","Cash fills duffles first. Tab shows capacity.\nReach the yellow marker to leave."),
                Lesson.Call=>("Emergency call","Several witnesses can call at once.\nA completed report raises Heat."),
                Lesson.Pursuit=>("Lose the cops","The exit is blocked during pursuit. Break\nline of sight and stay quiet to lose Heat."),
                Lesson.Return=>("Store your gear","Press E at the green chest. Anything in\nthe stash survives a failed job."),
                Lesson.Save=>("Save your career","Press E at the typewriter to save.\nReturning home doesn’t save your game."),
                _=>("Garage computer","Use E at the computer to buy gear, sell\njewelry or read Thief’s Guide.")
            };
            float x=halfW-454,y=168-halfH;
            if(!district && Pad.Active && DrawControllerTip(x,y,title))return;
            Card(x,y,414,141);
            Panel(x,y+12,5,117,Yellow,2);
            Text(x+23,y+8,370,44,title.ToUpperInvariant(),34,Yellow,Left,headline);
            Text(x+23,y+50,382,54,bodyText,19,Paper,Left);
            if(district)Hint(x+23,y+116,"M","Map",false,17);
            else if(Pad.Active)Hint(x+23,y+116,"PAUSE","Controls and tips",false,15);
            else Text(x+23,y+104,370,29,"Esc  /  Pause for controls or to skip tips",16,Muted,Left);
        }

        void DrawMenuTip()
        {
            if (menuTip==Lesson.None || !career.tutorialEnabled) return;
            string text=menuTip switch {
                Lesson.Stash=>"Left travels with you. Right stays safe. Shift + click moves an item across.     F1   Stash guide",
                Lesson.Pack=>"Click to select. Drag to move. R rotates. E uses the selected action.     F1   Backpack guide",
                Lesson.Brief=>"Enter leaves for San Rosario. Esc keeps you in the garage.",
                _=>ResultGrade.Passed?"Your grade is based on the share of loot you brought home. Take it all for an S.":"Get out with a positive haul to pass. Enter returns home. R retries."
            };
            float y=menuTip==Lesson.Brief ? 352 : -398;
            Panel(-565,y,1130,41,Dark,7);
            Text(-546,y,88,41,"TIP",21,Yellow,Left,headline);
            if(!Pad.Active)Text(-489,y,1038,41,text,19,Paper,Left);
            else if(menuTip is Lesson.Pack or Lesson.Stash)
            {
                Hint(-475,y+20,"OK","Pick up or place",false,18);
                Hint(-206,y+20,"RT","Actions",false,18);
                Hint(35,y+20,menuTip==Lesson.Pack?"NORTH":"WEST",menuTip==Lesson.Pack?"Sort":"Quick transfer",false,18);
                Hint(333,y+20,"F1","Help",false,18);
            }
            else if(menuTip==Lesson.Brief)Hint(-475,y+20,"OK","Leave for San Rosario",false,18);
            else Hint(-475,y+20,"OK","Return to the garage",false,18);
        }
    }
}
