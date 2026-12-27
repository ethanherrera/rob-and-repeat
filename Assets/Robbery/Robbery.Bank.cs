using UnityEngine;
using UnityEngine.InputSystem;
using Fixture=RobAndRepeat.MissionBend.Fixture;
using Station=RobAndRepeat.MissionBend.Station;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        Station bankFocus,bankView;
        readonly BankActivity bankActivity=new();
        string bankError;
        BankVault Vault=>district.Vault;
        static bool BankCash(Station s)=>s.left>0 && (s.kind==Fixture.Cart ||
            s.opened && s.kind is Fixture.Drawer or Fixture.Safe);
        string BankHint(Station s)=>s.kind switch
        {
            Fixture.Kit=>"Search toolbox",
            Fixture.Relay=>Vault.Isolated?"Alarm disabled":!Vault.Tools?"Search Supplies first":Vault.CanTrace(bag)?"Trace wires":"Needs reserve cutters",
            Fixture.Seal=>"Read daily seal",
            Fixture.Door=>!Vault.Isolated?"Disable security":"Turn vault dial",
            Fixture.Drawer when !s.opened=>"Open teller drawer",
            Fixture.Safe when !s.opened=>bag.PickCount==0?"Needs lockpick":"Pick safe",
            Fixture.Bullion=>"Take gold bar",
            _=>"Hold to take $"+ItemInstance.CashLimit
        };

        string BankTask(Station s)
        {
            if(facts==null)return null;
            if(s.kind==Fixture.Seal && facts.Open(Objective.Records) && !facts.Issued("records"))return "Take bank records";
            if(s.kind is Fixture.Drawer or Fixture.Relay or Fixture.Door && facts.Open(Objective.Track) && !facts.marked.Contains(s.kind))
                return bag.SmallestStack("tracker")<0?"Tracker required":"Place tracker";
            return null;
        }
        internal void DoBankTask(Station s)
        {
            if(BankTask(s)==null)return;
            if(s.kind==Fixture.Seal)
            {
                var item=ItemInstance.Create("records");
                if(!bag.Receive(item)){Notify("No space in inventory");return;}
                facts.Issue(item);
                GuideToExit();
                SpatialSound.PlayAt(Cue.PaperDocument,s.Origin);
            }
            else if(bag.UseTool(bag.SmallestStack("tracker")))
            {
                facts.marked.Add(s.kind);
                Tracking?.Record("bank.tracker");
                SpatialSound.PlayAt(Cue.TrackerPlacement,s.Origin);
                SpatialSound.PlayAt(Cue.TrackerActivation,s.Origin);
                Notify("Tracker placed   "+facts.marked.Count+" / 3");
            }
        }

        internal void UseBank(Station s)
        {
            switch(s.kind)
            {
                case Fixture.Relay when !Vault.CanTrace(bag):
                case Fixture.Door when !Vault.Isolated || Vault.Open:
                case Fixture.Kit when Vault.Tools:
                    return;
                case Fixture.Kit: case Fixture.Relay: case Fixture.Seal: case Fixture.Door:
                    bankView=s;
                    Tracking?.Record("bank.inspect."+s.kind);
                    bankError=null;
                    menuPointer=new Vector2(0,270);
                    pressedButton=null;
                    sprinting=false;
                    motion.ClearJump();
                    return;
                case Fixture.Drawer when !s.opened:
                    s.opened=true;
                    Tracking?.Record("bank.drawer");
                    SpatialSound.PlayAt(Cue.RegisterOpen,s.Origin);
                    district.TripBank(s);
                    return;
                case Fixture.Safe when !s.opened:
                    if(bag.PickCount>0) BeginPick(s.puzzle);
                    return;
            }
            if(s.left<=0) return;

            bool gold=s.kind==Fixture.Bullion;
            var loot=gold?ItemInstance.Loot("GoldBar",s.barValue):ItemInstance.Loot(ItemDefinition.Cash,ItemInstance.CashLimit);
            if(!(gold?bag.Receive(loot):facts.ReceiveCash(bag,loot,district,RaidFacts.Source.Bank)))
            {
                Notify("No space in inventory");
                return;
            }
            GuideToExit();
            if(s.kind==Fixture.Cart) district.TripBank(s);
            if(gold) facts.Register(loot,district,RaidFacts.Source.Bullion);
            PlayItem(ItemSounds.Resolve(loot.definitionId,ItemAction.Collect),s.Origin);
            s.left--;
            if(s.layers!=null) s.layers[s.left].gameObject.SetActive(false);
            if(s.left==0)
            {
                if(s.stock) s.stock.gameObject.SetActive(false);
                s.target.enabled=false;
            }
        }
        void OpenBankSafe(Station s)
        {
            s.opened=true;
            facts.OpenSafe(s.target);
            SpatialSound.PlayAt(Cue.SafeDoorOpen,s.Origin);
            district.TripBank(s);
        }
        void CloseBank()
        {
            Pad.Barrier();
            bankView=null;
            waitForInteractRelease=waitForMouseRelease=true;
            ignoreLookUntil=Time.frameCount+1;
            pressedButton=null;
        }
        internal void ConfirmBank()
        {
            var s=bankView;
            switch(s.kind)
            {
                case Fixture.Kit:
                    Vault.Tools=true;
                    Tracking?.Record("bank.tools");
                    s.target.enabled=false;
                    PlayItem(Cue.ItemPickup,s.Origin);
                    break;
                case Fixture.Seal: break;
                case Fixture.Relay:
                    if(!Vault.CommitKit(bag)) { CloseBank(); return; }
                    Pad.Pulse();
                    if(!district.CutLead())
                    {
                        bankError="Wrong wire";
                        Tracking?.Record("bank.wrongWire");
                        district.TripBank(s);
                        LockClick(.55f);
                        return;
                    }
                    PlayDigit(Vault.Isolated);
                    if(!Vault.Isolated) return;
                    Tracking?.Record("bank.isolated");
                    SpatialSound.PlayAt(Cue.SecurityBypass,bankView.Origin);
                    break;
                case Fixture.Door:
                    if(Vault.Ring<3)
                    {
                        if(!Vault.SetRing()) { Tracking?.Record("bank.wrongDial"); bankError="Wrong combination"; LockClick(.55f); }
                        else PlayDigit(Vault.Ring==3);
                        return;
                    }
                    Vault.Open=true;
                    Tracking?.Record("bank.vault");
                    SpatialSound.PlayAt(Cue.SafeDoorOpen,s.Origin);
                    break;
            }
            CloseBank();
        }

        static readonly Rect BankConfirm=new(-168,313,336,64), BankBack=new(-692,-382,142,52);
        static Rect Arrow(int d)=>new(d<0?-270:182,313,88,64);
        static Rect Lead(int i)=>new(-482,-201+134*i,72,62);
        void UpdateBank(Keyboard key,Mouse mouse)
        {
            motion.Move(player,Vector3.zero,false,Time.deltaTime,this,crouched,false);
            Tick(Time.deltaTime,false,false);
            UpdateMenuPointer(mouse);
            if(bankView==null || bankFocus!=bankView || (key.escapeKey.wasPressedThisFrame || Pad.Back) || MenuClick(BankBack,mouse))
            { CloseBank(); return; }
            if(bankView.kind==Fixture.Door)
                for(int j=0;j<3;j++)
                    dialAngles[j]=Mathf.MoveTowardsAngle(dialAngles[j],Vault.Digits[j]*36f,Time.deltaTime*300);
            bool wire=bankView.kind==Fixture.Relay;
            if(wire || bankView.kind==Fixture.Door && Vault.Ring<3)
            {
                int dir=key.dKey.wasPressedThisFrame||MenuClick(Arrow(1),mouse)?1:
                    key.aKey.wasPressedThisFrame||MenuClick(Arrow(-1),mouse)?-1:0;
                if(Pad.Active)dir=wire?Pad.Y:Pad.X;
                if(dir!=0) { Vault.Move(dir); bankError=null; LockClick(1.2f); }
                if(wire) for(int i=0;i<4;i++)
                    if(!Vault.Used(i)&&MenuClick(Lead(i),mouse)) { Vault.Wire=i; bankError=null; }
            }
            if(Pad.Confirm && bankView.kind!=Fixture.Seal || (wire?key.fKey:key.eKey).wasPressedThisFrame || (bankView.kind!=Fixture.Seal && MenuClick(BankConfirm,mouse)))
            { bankError=null; ConfirmBank(); }
        }

        sealed class BankActivity : IFullscreenActivity
        {
            readonly System.Collections.Generic.Dictionary<string,Texture> plates=new();
            Material decode;
            internal void Release()
            {
                foreach(var entry in plates.Values)
                    if(entry is RenderTexture rt) { rt.Release(); Object.Destroy(rt); }
                plates.Clear();
                if(decode) Object.Destroy(decode);
            }
            Texture Plate(string name)
            {
                if(plates.TryGetValue(name,out var image)) return image;
                var original=Resources.Load<Texture2D>("JobUI/Bank"+name);
                image=original;
                if(QualitySettings.activeColorSpace==ColorSpace.Linear)
                {
                    // IMGUI displays texture bytes as linear. Decode the Blender sRGB plate once.
                    var frame=new RenderTexture(original.width,original.height,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
                    var previous=RenderTexture.active;
                    if(!decode) decode=new Material(Resources.Load<Shader>("BankPlate"));
                    Graphics.Blit(original,frame,decode);
                    RenderTexture.active=previous;
                    image=frame;
                }
                plates.Add(name,image);
                return image;
            }
            public void Draw(Robbery g,float w,float h)
            {
                if(Event.current.type!=EventType.Repaint) return;
                var v=g.Vault;
                var kind=g.bankView.kind;
                bool wire=kind==Fixture.Relay,dial=kind==Fixture.Door&&v.Ring<3;
                Panel(-w,-h,w*2,h*2,Dark);
                GUI.DrawTexture(new Rect(-720,-405,1440,810),Plate(kind switch {
                    Fixture.Kit=>"Relay",Fixture.Seal=>"Seal",Fixture.Relay=>"Relay",_=>"WheelClose"}));
                if(kind==Fixture.Kit)
                {
                    Panel(-275,-133,550,266,Dark,12);
                    g.Text(-240,-114,480,60,"SECURITY RELAY",28,Paper,TextAnchor.MiddleCenter,g.heavy);
                    g.Text(-240,-54,480,94,$"{v.Terminal(0)}   ›   {v.Terminal(1)}   ›   {v.Terminal(2)}",58,Yellow,TextAnchor.MiddleCenter,g.heavy);
                    g.Text(-240,46,480,56,"Bring reserve cutters to Security",22,Paper);
                }
                if(kind==Fixture.Seal)
                {
                    var matrix=GUI.matrix;
                    GUIUtility.RotateAroundPivot(-4,Vector2.zero);
                    g.Text(-260,-8,520,180,string.Join("  ",v.Seal.ToCharArray()),110,new Color32(26,44,78,255),TextAnchor.MiddleCenter,g.heavy);
                    GUI.matrix=matrix;
                }
                if(wire)
                {
                    Panel(-248,-380,496,58,Dark,10);
                    g.Text(-230,-380,222,58,"Trace and cut in order",22,Paper,Left,g.heavy);
                    for(int j=0;j<3;j++)
                    {
                        float x=15+j*77;
                        Panel(x,-372,42,42,j==v.Cuts?Yellow:Slate,21);
                        g.Text(x,-372,42,42,j<v.Cuts?"✓":v.Terminal(j).ToString(),24,j==v.Cuts?Dark:Paper);
                        if(j<2) g.Text(x+43,-372,34,42,"›",25,Paper);
                    }
                    for(int i=0;i<4;i++)
                    {
                        var r=Lead(i);
                        if(v.Used(i))
                        {
                            float y=r.center.y-62;
                            GUI.DrawTextureWithTexCoords(new Rect(-410,y,158,124),Plate("Cut"+"ABCD"[i]),
                                new Rect(310/1440f,(405-y-124)/810,158/1440f,124/810f));
                        }
                        bool chosen=v.Wire==i;
                        Panel(r.x,r.y,r.width,r.height,chosen?Yellow:Dark,9);
                        g.Text(r.x,r.y,r.width,r.height,v.Used(i)?"✓":"ABCD"[i].ToString(),30,chosen?Dark:Paper,TextAnchor.MiddleCenter,g.heavy);
                    }
                    float top=Lead(v.Terminal(v.Cuts)-1).center.y;
                    Panel(414,top-29,58,58,Yellow,29);
                    g.Text(414,top-29,58,58,v.Terminal(v.Cuts).ToString(),30,Dark,TextAnchor.MiddleCenter,g.heavy);
                }
                if(dial) g.DrawReserveDial();
                if(g.bankError!=null)
                {
                    Panel(-158,241,316,54,Dark,9);
                    g.Text(-158,241,316,54,g.bankError,23,Coral);
                }
                if(wire||dial)
                {
                    g.ActionButton(Arrow(-1),Pad.Active?(wire?"↑":"←"):"A",wire?"↑":"‹",Dark);
                    g.ActionButton(Arrow(1),Pad.Active?(wire?"↓":"→"):"D",wire?"↓":"›",Dark);
                }
                g.ActionButton(BankBack,"ESC","Back",Dark);
                if(kind!=Fixture.Seal) g.ActionButton(BankConfirm,Pad.Active?"OK":wire?"F":"E",kind switch {
                    Fixture.Kit=>"Take relay order",Fixture.Relay=>"Cut wire "+"ABCD"[v.Wire],
                    _=>dial?(v.Ring==2?"Try combination":"Set ring"):"Turn wheel"},Yellow,true);
                g.DrawMenuPointer();
            }
        }
        readonly float[] dialAngles=new float[3];
        static readonly string[] DialNumbers={"0","1","2","3","4","5","6","7","8","9"};
        void DrawReserveDial()
        {
            void Disk(float radius,Color color)=>Panel(-radius,-radius,2*radius,2*radius,color,radius);
            Disk(272,Dark);
            for(int j=0;j<3;j++)
            {
                int radius=265-j*69;
                bool active=Vault.Ring==j;
                Disk(radius,active?Yellow:Muted);
                Disk(radius-3,active?Slate:Dark);
                if(active) Panel(-24,-radius+13,48,44,Yellow,8);
                for(int i=0;i<10;i++)
                {
                    float angle=i*36-dialAngles[j];
                    float a=angle*Mathf.Deg2Rad,x=Mathf.Sin(a)*(radius-35),y=-Mathf.Cos(a)*(radius-35);
                    bool selected=Mathf.Abs(Mathf.DeltaAngle(angle,0))<11;
                    Text(x-22,y-21,44,42,DialNumbers[i],active?32:26,
                        selected?(active?Dark:Yellow):active?Paper:Muted,TextAnchor.MiddleCenter,heavy);
                    float tick=a+18*Mathf.Deg2Rad;
                    Panel(Mathf.Sin(tick)*(radius-35)-2, -Mathf.Cos(tick)*(radius-35)-2,4,4,Muted,2);
                }
            }
            Disk(56,Yellow); Disk(50,Dark);
            Text(-42,-42,84,84,"R",56,Yellow,TextAnchor.MiddleCenter,headline);
            Text(-36,-312,72,56,"▼",32,Yellow);
        }
    }
}
