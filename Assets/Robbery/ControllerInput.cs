using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace RobAndRepeat
{
    // One local player. Sample once in Update, including while a menu has paused game time.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class Pad
    {
        static Gamepad device;
        static bool active, blocked;
        static int count;
        static float nextRepeat, repeatStart, pulseEnd, northStart, bumperStart;
        static Vector2Int direction;
        internal static bool Active => active && device!=null && device.added && device.enabled;
        internal static bool Sony => Icons==1 || Icons==0 && device is DualShockGamepad;
        internal static bool Changed {get; private set;}
        internal static bool Busy {get; private set;}
        internal static Vector2 Move,Look;
        internal static int X,Y;
        internal static int StickY {get; private set;}
        internal static bool UsingDpad=>Active && device.dpad.ReadValue()!=Vector2.zero;
        internal static int HorizontalDirection=>Active?direction.x:0;
        internal static int Tab => Right ? 1 : Left ? -1 : 0;
        internal static bool Confirm,Back,Square,Triangle,Left,Right,L3,R3,Pause,Map,Pack,Fire,Stab,Actions;
        internal static bool ConfirmHeld,SquareHeld,LeftHeld,FireHeld,SprintHeld,CrouchHeld;
        internal static bool Slot1,Slot2,Holster,Discard,TriangleHold;
        internal static float Horizontal,Vertical,MenuSpeed,MapSpeed;
        internal static bool Invert,HoldSprint,HoldCrouch,Vibration,Assist;
        internal static int Icons;
        internal static bool InActions;
        const string Prefix="Controller.";
        internal static void Load(bool reset=false)
        {
            float Read(string key,float fallback)=>reset?fallback:Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+key,fallback));
            bool Flag(string key,bool fallback=false)=>reset?fallback:PlayerPrefs.GetInt(Prefix+key,fallback?1:0)!=0;
            Horizontal=Read("Horizontal",.5f);
            Vertical=Read("Vertical",.4f);
            MenuSpeed=Read("Menu",.5f);
            MapSpeed=Read("Map",.5f);
            Invert=Flag("Invert");
            HoldSprint=Flag("HoldSprint");
            HoldCrouch=Flag("HoldCrouch");
            Vibration=Flag("Vibration",true);
            Assist=Flag("Assist",true);
            Icons=reset?0:Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"Icons",0),0,2);
        }
        internal static void Save()
        {
            PlayerPrefs.SetFloat(Prefix+"Horizontal",Horizontal);
            PlayerPrefs.SetFloat(Prefix+"Vertical",Vertical);
            PlayerPrefs.SetFloat(Prefix+"Menu",MenuSpeed);
            PlayerPrefs.SetFloat(Prefix+"Map",MapSpeed);
            PlayerPrefs.SetInt(Prefix+"Invert",Invert?1:0);
            PlayerPrefs.SetInt(Prefix+"HoldSprint",HoldSprint?1:0);
            PlayerPrefs.SetInt(Prefix+"HoldCrouch",HoldCrouch?1:0);
            PlayerPrefs.SetInt(Prefix+"Vibration",Vibration?1:0);
            PlayerPrefs.SetInt(Prefix+"Assist",Assist?1:0);
            PlayerPrefs.SetInt(Prefix+"Icons",Icons);
        }
        internal static void Stop()
        {
            if(pulseEnd>0 && device!=null && device.added)device.ResetHaptics();
            pulseEnd=0;
        }
        internal static void Pulse()
        {
            if(!Active || !Vibration)return;
            device.SetMotorSpeeds(.17f,.34f);
            pulseEnd=Time.unscaledTime+.075f;
        }
        static void Clear()
        {
            Confirm=Back=Square=Triangle=Left=Right=L3=R3=Pause=Map=Pack=Fire=Stab=Actions=false;
            ConfirmHeld=SquareHeld=LeftHeld=FireHeld=SprintHeld=CrouchHeld=false;
            Slot1=Slot2=Holster=Discard=TriangleHold=Busy=false;
            Move=Look=Vector2.zero;
            X=Y=StickY=0;
        }
        internal static bool Jump=>Confirm || Right;
        internal static bool Crouch=>R3 || Back;
        internal static bool Interact=>Square;
        internal static bool InteractHeld=>SquareHeld;
        internal static bool Hostile=>Triangle;
        internal static void RestartHold()=>bumperStart=-1;
        internal static void CancelNorthHold()=>northStart=-1;
        static bool PollNorthHold(Gamepad pad,float now)
        {
            if(pad.buttonNorth.wasPressedThisFrame)northStart=now;
            if(!pad.buttonNorth.isPressed)northStart=-1;
            if(northStart<0 || now-northStart<.35f)return false;
            northStart=-1;
            return true;
        }

        // The typewriter can accept a fresh hold before the first neutral frame.
        // Barrier cleared the timer, so a carried button cannot arm deletion.
        internal static bool PollDeleteHold() =>
            blocked && Active ? PollNorthHold(device,Time.unscaledTime) : TriangleHold;

        internal static void Barrier()
        {
            blocked=true;
            direction=default;
            northStart=bumperStart=-1;
            InActions=false;
            Stop();
        }
        // Play Mode can restart with domain reload disabled. Drop the previous
        // device here, but preserve the player's input choice between scenes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            device=null;
            active=Changed=false;
            count=0;
            pulseEnd=repeatStart=nextRepeat=0;
            Clear();
            Barrier();
        }
        internal static void Begin()
        {
            Load();
            Clear();
            Barrier();
            var current=Gamepad.current;
            if(device==null || !device.added || current==null)
            {
                device=current;
                active=current!=null;
            }
            count=Gamepad.all.Count;
        }
        static bool Button(Gamepad p) => p.buttonSouth.isPressed || p.buttonEast.isPressed ||
            p.buttonWest.isPressed || p.buttonNorth.isPressed || p.leftShoulder.isPressed || p.rightShoulder.isPressed ||
            p.leftTrigger.isPressed || p.rightTrigger.isPressed || p.startButton.isPressed || p.selectButton.isPressed ||
            p.leftStickButton.isPressed || p.rightStickButton.isPressed || p.dpad.ReadValue().sqrMagnitude>.25f ||
            p is DualShockGamepad ds && ds.touchpadButton.isPressed;
        internal static bool Poll(Keyboard key,Mouse mouse,bool scroll)
        {
            Clear();
            bool was=active;
            var previous=device;
            bool lost=was && (device==null || !device.added || !device.enabled);
            float now=Time.unscaledTime;
            if(now>=pulseEnd || !Vibration)Stop();
            bool desktop=key!=null && key.anyKey.wasPressedThisFrame || mouse!=null &&
                (mouse.delta.ReadValue().sqrMagnitude>4 || mouse.leftButton.wasPressedThisFrame ||
                 mouse.rightButton.wasPressedThisFrame || mouse.scroll.ReadValue()!=Vector2.zero);
            if(lost || desktop) active=false;
            var pads=Gamepad.all;
            for(int i=0;i<pads.Count;i++)
            {
                var p=pads[i];
                if(!p.enabled)continue;
                if(!desktop && (Button(p) || p.leftStick.ReadValue().sqrMagnitude>.04f ||
                    p.rightStick.ReadValue().sqrMagnitude>.04f || i>=count))
                {
                    if(p!=device)Stop();
                    device=p;
                    active=true;
                    break;
                }
            }
            count=pads.Count;
            Changed=active!=was || previous!=device || lost;
            if(Changed) { Barrier(); blocked=lost || !active; }
            if(!Active)return lost;
            var d=device;
            bool pressed=Button(d);
            if(blocked && pressed)return lost;
            blocked=false;
            Move=d.leftStick.ReadValue();
            Look=d.rightStick.ReadValue();
            Busy=pressed || Move.sqrMagnitude>.01f || Look.sqrMagnitude>.01f;
            Confirm=d.buttonSouth.wasPressedThisFrame;
            ConfirmHeld=d.buttonSouth.isPressed;
            Square=d.buttonWest.wasPressedThisFrame;
            SquareHeld=d.buttonWest.isPressed;
            Back=d.buttonEast.wasPressedThisFrame;
            Triangle=d.buttonNorth.wasPressedThisFrame;
            Left=d.leftShoulder.wasPressedThisFrame;
            Right=d.rightShoulder.wasPressedThisFrame;
            LeftHeld=d.leftShoulder.isPressed;
            L3=d.leftStickButton.wasPressedThisFrame;
            R3=d.rightStickButton.wasPressedThisFrame;
            SprintHeld=d.leftStickButton.isPressed;
            CrouchHeld=d.rightStickButton.isPressed || d.buttonEast.isPressed;
            Pause=d.startButton.wasPressedThisFrame;
            Map=d.selectButton.wasPressedThisFrame || d is DualShockGamepad ds && ds.touchpadButton.wasPressedThisFrame;
            Pack=d.dpad.down.wasPressedThisFrame;
            Slot1=d.dpad.left.wasPressedThisFrame;
            Slot2=d.dpad.right.wasPressedThisFrame;
            Holster=d.dpad.up.wasPressedThisFrame;
            Actions=Fire=d.rightTrigger.wasPressedThisFrame;
            FireHeld=d.rightTrigger.isPressed;
            Stab=d.leftTrigger.wasPressedThisFrame;
            TriangleHold=PollNorthHold(d,now);
            if(Left)bumperStart=now;
            if(!d.leftShoulder.isPressed)bumperStart=-1;
            if(bumperStart>=0 && now-bumperStart>=.55f){Discard=true;bumperStart=-1;}
            var v=d.dpad.ReadValue();
            // Right-stick scrolling can override a held D-pad direction.
            bool fromStick=v==Vector2.zero;
            if(fromStick)v=Move;
            if(scroll && Mathf.Abs(Look.y)>.5f)
            {
                v=new Vector2(0,Look.y);
                fromStick=true;
            }
            Vector2Int step=default;
            if(Mathf.Abs(v.x)>Mathf.Abs(v.y) && Mathf.Abs(v.x)>.5f)step.x=v.x>0?1:-1;
            else if(Mathf.Abs(v.y)>.5f)step.y=v.y>0?-1:1;
            if(step!=direction || now>=nextRepeat)
            {
                bool first=step!=direction;
                if(first)repeatStart=now;
                direction=step;
                X=step.x;Y=step.y;
                if(fromStick)StickY=step.y;
                float interval=first?.34f:Mathf.Lerp(.14f,.055f,now-repeatStart);
                nextRepeat=now+interval/Mathf.Pow(2,2*MenuSpeed);
            }
            return lost;
        }
        internal static Vector2 Rotation(Vector2 stick,float delta,float friction)
        {
            float gain=(.28f+.72f*stick.magnitude)*delta*friction;
            return new Vector2(stick.x*230*Mathf.Pow(2,2*Horizontal-1),
                stick.y*(Invert?-180:180)*Mathf.Pow(2,2*Vertical-1))*gain;
        }
    }
}
