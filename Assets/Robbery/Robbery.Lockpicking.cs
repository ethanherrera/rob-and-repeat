using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        LockPuzzle activeLock;
        Texture2D lockFace,lockCore;
        float coreRotation;
        float missUntil;
        AudioSource lockSound, unlockSound, pinSound;
        AudioClip lockTone;
        AudioSource codeSuccess;
        AudioSource digitSound, breakSound;

        void PlayBrokenPick()
        {
            if (!breakSound)
            {
                breakSound=SpatialSound.Attach(gameObject, Cue.LockpickBreak);
            }
            if (breakSound.clip) breakSound.PlayOneShot(breakSound.clip);
        }

        void PlayDigit(bool completed)
        {
            if (!digitSound)
            {
                digitSound=SpatialSound.Attach(gameObject, Cue.LockDigit);
                codeSuccess=SpatialSound.Attach(gameObject, Cue.LockCodeSuccess);
            }
            if (digitSound.clip)
            {
                digitSound.Stop();
                digitSound.PlayOneShot(digitSound.clip);
            }
            if (completed && codeSuccess.clip) codeSuccess.Play();
        }
        float nextTick;
        int lastLight=-1;

        AudioSource pickTurn;

        void SetPickTurning(bool moving)
        {
            if (!moving)
            {
                if (pickTurn && pickTurn.isPlaying) pickTurn.Stop();
                return;
            }
            if (!pickTurn)
            {
                pickTurn=SpatialSound.Attach(gameObject, Cue.LockpickTurn);
            }
            if (pickTurn.clip && !pickTurn.isPlaying)
            {
                pickTurn.Play();
            }
        }

        void LockClick(float pitch)
        {
            if (!lockSound)
            {
                lockSound=SpatialSound.Attach(gameObject, AudioRoute.Hud);
                var samples=new float[4410];
                for (int i=0;i<samples.Length;i++)
                    samples[i]=.24f*Mathf.Sin(i*2*Mathf.PI*440/44100)*Mathf.Exp(-i/950f);
                lockTone=AudioClip.Create("Pin click",samples.Length,1,44100,false);
                lockTone.SetData(samples,0);
                lockSound.clip=lockTone;
            }
            lockSound.pitch=pitch;
            lockSound.Play();
        }

        void OnDestroy()
        {
            bankActivity.Release();
            if (lockTone) Destroy(lockTone);
        }

        void EndLock()
        {
            Pad.Barrier();
            SetPickTurning(false);
            activeLock=null;
            waitForMouseRelease=true;
            motion.ClearJump();
        }

        void UpdateLock(Keyboard key,Mouse mouse)
        {
            float dt=Time.deltaTime;
            motion.Move(player,Vector3.zero,false,dt,this,crouched,false);
            // Run the regular robbery simulation without forwarding gameplay actions.
            Tick(dt,false,false);
            var puzzle=activeLock;
            if (puzzle==null) return;
            float previousAngle=puzzle.Angle;
            bool bankSafe=bankFocus?.puzzle==puzzle;
            if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || !bankSafe && (office is not (Store.OfficeTarget.PickDoor or Store.OfficeTarget.PickSafe)
                || store.Puzzle(office)!=puzzle))
            {
                EndLock();
                return;
            }
            if (waitForMouseRelease && !mouse.leftButton.isPressed) waitForMouseRelease=false;
            bool memory=puzzle.Kind==LockPuzzle.Game.Memory;
            bool left=memory ? key.aKey.wasPressedThisFrame : key.aKey.isPressed;
            bool right=memory ? key.dKey.wasPressedThisFrame : key.dKey.isPressed;
            int direction=(right?1:0)-(left?1:0);
            if(Pad.Active)direction=memory?Pad.X:Pad.HorizontalDirection;
            if (memory) puzzle.Move(direction,dt);
            // Judge the marker the player saw before advancing the dial.
            if (Pad.Confirm || key.spaceKey.wasPressedThisFrame || (!waitForMouseRelease && mouse.leftButton.wasPressedThisFrame))
            {
                int picksBefore=bag.PickCount;
                bool enteringDigit=puzzle.Kind==LockPuzzle.Game.Memory && puzzle.Ready && picksBefore>0;
                var result=puzzle.Press(bag);
                if (result==LockPuzzle.Result.Miss || (result==LockPuzzle.Result.Empty && picksBefore>0))
                {
                    Tracking.Record("brokenPick");
                    PlayBrokenPick();
                }
                if (enteringDigit) PlayDigit(result==LockPuzzle.Result.Unlocked);
                bool pinSet=puzzle.Kind!=LockPuzzle.Game.Memory &&
                    result is LockPuzzle.Result.Set or LockPuzzle.Result.Unlocked;
                if (pinSet)
                {
                    if (!pinSound)
                    {
                        pinSound=SpatialSound.Attach(gameObject, Cue.LockpickPin);
                    }
                    if (pinSound.clip) pinSound.Play();
                }
                if (result is LockPuzzle.Result.Empty or LockPuzzle.Result.Unlocked)
                {
                    bool won=result==LockPuzzle.Result.Unlocked;
                    EndLock();
                    if (won)
                    {
                        facts?.Pick(store,!bankSafe && office==Store.OfficeTarget.PickDoor);
                        if (!unlockSound)
                        {
                            unlockSound=SpatialSound.Attach(gameObject, Cue.LockpickSuccess);
                        }
                        if (lockSound) lockSound.Stop();
                        if (unlockSound.clip) unlockSound.Play();
                        if(bankSafe) OpenBankSafe(bankFocus);
                        else office=store.UpdateOffice(new Ray(transform.position,transform.forward),true,0,player,fromLockpick:true);
                        ShowToast(cylinderIcon,"UNLOCKED",bag.PickCount==1?"1 pick left":bag.PickCount+" picks left");
                    }
                    else
                    {
                        Notify("Out of lockpicks");
                        if (picksBefore==0) LockClick(.29f);
                    }
                    return;
                }
                if (result!=LockPuzzle.Result.None)
                {
                    missUntil=result==LockPuzzle.Result.Miss ? Time.time+.85f : 0;
                    nextTick=Time.time+.24f;
                }
            }
            if (!memory) puzzle.Move(direction,dt);
            puzzle.Advance(dt);
            SetPickTurning(puzzle.Kind==LockPuzzle.Game.SweetSpot && puzzle.Angle!=previousAngle &&
                direction!=0);
            coreRotation=Mathf.MoveTowards(coreRotation,90f*puzzle.Step/puzzle.Length,dt*140);
            if (puzzle.Kind==LockPuzzle.Game.SweetSpot && Time.time>=nextTick)
            {
                LockClick(puzzle.Close?1.75f:.55f+.7f*puzzle.Heat);
                nextTick=Time.time+.55f-.46f*puzzle.Heat;
            }
            if (puzzle.Watching && puzzle.Light>=0 && puzzle.Light!=lastLight) LockClick(.7f+.24f*puzzle.Light);
            lastLight=puzzle.Light;
        }

        static readonly string[] LockTitles={"CATCH THE CLICK","FIND THE SWEET SPOT","ECHO THE CLICKS"};
        static readonly string[] LockHelp={
            "Set each pin as the white marker crosses\nthe yellow zone.",
            "Hold A or D to rotate. Set each pin\nwhen the dial turns green.",
            "Watch the four-digit code. Use A and D\nto select each number in order."};

        sealed class LockpickingActivity : IFullscreenActivity
        {
            public void Draw(Robbery game,float halfW,float halfH)
            {
                if (Event.current.type==EventType.Repaint) game.DrawLock(halfW,halfH);
            }
        }

        void DrawLock(float halfW,float halfH)
        {
            var puzzle=activeLock;
            int kind=(int)puzzle.Kind;
            bool memory=puzzle.Kind==LockPuzzle.Game.Memory;
            bool sweet=puzzle.Kind==LockPuzzle.Game.SweetSpot;
            Panel(-halfW,-halfH,halfW*2,halfH*2,new Color32(5,16,19,196));
            Panel(-halfW,-halfH,halfW*2,88,Dark);
            Text(44-halfW,-halfH,360,88,"ROB & REPEAT",37,Paper,Left,headline);
            Text(halfW-340,-halfH,295,88,bankFocus?.puzzle==puzzle?"BANK SAFE":office==Store.OfficeTarget.PickSafe?"OFFICE SAFE":"STAFF DOOR",32,Paper,Right,headline);
            DrawDial(puzzle);
            Card(30,-235,565,470);
            Panel(30,-235,565,6,Yellow,3);
            Text(70,-207,330,36,kind==0?"01    TIMING":sweet?"02    SWEET SPOT":"03    MEMORY",19,Yellow,Left,heavy);
            Text(410,-207,145,36,puzzle.Step+" / "+puzzle.Length,22,Mint,Right,heavy);
            Text(70,-166,490,74,LockTitles[kind],sweet?48:56,Paper,Left,headline);
            Text(70,-89,490,76,Pad.Active && kind!=0?(sweet?"Hold left or right to turn. Set each pin\nwhen the dial turns green.":"Watch the code. Move left or right\nto select each digit."):LockHelp[kind],23,Paper,Left);
            float segment=493f/puzzle.Length;
            for (int i=0;i<puzzle.Length;i++)
                Panel(70+i*segment,10,segment-8,11,i<puzzle.Step?Mint:i==puzzle.Step?Yellow:Slate,3);
            bool missed=Time.time<missUntil;
            string feedback=missed ? (puzzle.Watching?"Pick broke. Watch again.":"Pick broke. Try again.") :
                puzzle.Watching?"Watch the pattern.":memory?"Your turn. Match the order.":
                sweet && puzzle.Close?"Set now!":puzzle.Step>0?"Click! Pin "+puzzle.Step+" set.":Pad.Active?"Time your first press.":"Time your first click.";
            Text(70,30,490,55,feedback,23,missed?Coral:puzzle.Step>0?Mint:Yellow,Left,heavy);
            Panel(70,103,485,82,puzzle.Watching?Slate:Yellow,7);
            if (puzzle.Watching) Text(70,103,485,82,"WATCH THE LIGHTS",32,Paper,TextAnchor.MiddleCenter,headline);
            else
            {
                if(Pad.Active)controls.Key(249,144,"OK",true);
                else { controls.Key(100,144,"SPACE",true);
                Text(204,120,26,48,"/",23,Dark);
                controls.Key(240,144,"LMB",true); }
                Text(325,103,210,82,memory?"ENTER DIGIT":"SET PIN",30,Dark,TextAnchor.MiddleCenter,headline);
            }
            Panel(-halfW,halfH-88,halfW*2,88,Dark);
            GUI.DrawTexture(new Rect(34-halfW,halfH-80,70,72),picksIcon,ScaleMode.ScaleToFit);
            Text(114-halfW,halfH-88,300,88,"Lockpicks  × "+bag.PickCount,24,Paper,Left,heavy);
            Text(-320,halfH-88,640,88,"One pick per miss  •  One pick to unlock",21,Muted);
            Hint(halfW-216,halfH-44,"ESC","Back out");
        }

        void DrawDial(LockPuzzle puzzle)
        {
            var prior=GUI.matrix;
            var center=prior*Matrix4x4.Translate(new Vector3(-320,0,0));
            GUI.matrix=center;
            Panel(-266,-266,532,532,new Color32(82,104,104,255),266);
            Panel(-263,-263,526,526,Dark,263);
            Panel(-250,-250,500,500,Slate,250);
            Panel(-230,-230,460,460,Dark,230);
            bool memory=puzzle.Kind==LockPuzzle.Game.Memory;
            bool sweet=puzzle.Kind==LockPuzzle.Game.SweetSpot;
            for (int i=0;i<60;i++)
            {
                GUI.matrix=center*Matrix4x4.Rotate(Quaternion.Euler(0,0,i*6));
                Panel(-1.5f,-218,3,i%5==0?17:8,i%5==0?Muted:Slate);
            }
            if (!memory)
            {
                float start=sweet?-120:puzzle.Target-22;
                float span=sweet?240*Mathf.Max(.025f,puzzle.Heat):44;
                for (int i=0;i<=Mathf.CeilToInt(span/2);i++)
                {
                    GUI.matrix=center*Matrix4x4.Rotate(Quaternion.Euler(0,0,start+Mathf.Min(span,i*2)));
                    Panel(-5,-250,10,20,sweet && puzzle.Close?Mint:Yellow);
                }
                GUI.matrix=center*Matrix4x4.Rotate(Quaternion.Euler(0,0,puzzle.Angle));
                Panel(-6,-260,12,94,Dark,4);
                Panel(-4,-259,8,90,Paper,4);
                Panel(-10,-259,20,15,Paper,5);
            }
            GUI.matrix=center;
            if (memory)
                for (int i=0;i<4;i++)
                {
                    float angle=(-84+i*56)*Mathf.Deg2Rad;
                    float x=231*Mathf.Sin(angle),y=-231*Mathf.Cos(angle);
                    bool lit=i==puzzle.Light;
                    Panel(x-34,y-34,68,68,Dark,34);
                    Panel(x-30,y-30,60,60,lit?Yellow:Slate,30);
                    Text(x-30,y-30,60,60,(i+1).ToString(),31,lit?Dark:Paper,TextAnchor.MiddleCenter,heavy);
                }
            if (!lockFace) lockFace=Resources.Load<Texture2D>("JobUI/LockFace");
            if (!lockCore) lockCore=Resources.Load<Texture2D>("JobUI/LockCore");
            var faceRect=new Rect(-174,-174,348,348);
            GUI.DrawTexture(faceRect,lockFace);
            GUI.matrix=center*Matrix4x4.Rotate(Quaternion.Euler(0,0,coreRotation));
            GUI.DrawTexture(faceRect,lockCore);
            GUI.matrix=center;
            string caption=memory?(puzzle.Watching?"WATCH":Pad.Active?"<   "+(puzzle.Light+1)+"   >":"A  <   "+(puzzle.Light+1)+"   >  D"):sweet?(puzzle.Close?"SET NOW":puzzle.Heat>.65f?"WARM":"COLD"):"PIN 0"+(puzzle.Step+1);
            Panel(-103,206,206,49,Dark,8);
            Text(-103,206,206,49,caption,23,sweet && puzzle.Close?Mint:Paper,TextAnchor.MiddleCenter,heavy);
            GUI.matrix=prior;
        }
    }
}
