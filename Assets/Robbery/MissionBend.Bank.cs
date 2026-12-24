using UnityEngine;
using System.Collections.Generic;

namespace RobAndRepeat
{
    internal sealed partial class MissionBend
    {
        internal enum Fixture { Kit,Relay,Seal,Door,Drawer,Cart,Bullion,Safe }
        internal sealed class Station
        {
            internal Fixture kind;
            internal BoxCollider target;
            internal Transform moving,stock;
            internal Transform[] layers;
            internal bool opened;
            internal int left,barValue;
            internal LockPuzzle puzzle;
            internal Vector3 Origin=>target.transform.position;
        }
        internal readonly BankVault Vault=new(new System.Random());
        internal readonly List<Station> Stations=new();
        internal int BankValue { get; private set; }
        readonly Transform[] intact=new Transform[4],snipped=new Transform[4];
        internal bool CutLead()
        {
            int wire=Vault.Wire;
            if(!Vault.Cut()) return false;
            intact[wire].gameObject.SetActive(false);
            snipped[wire].gameObject.SetActive(true);
            return true;
        }

        Material sealInk;
        Transform reserve;
        BoxCollider barrier;
        Vector3 closedPosition;
        float opening;
        AudioSource bankAlarm;
        float alarmUntil;
        void BuildBank(Transform model)
        {
            var bank=new GameObject("Royale Bank").transform;
            bank.SetParent(streets,false);
            bank.localPosition=BankEntrance+Vector3.up*.036f;
            Transform Part(string id)
            {
                var mesh=model.Find(id);
                mesh.SetParent(bank,false);
                return mesh;
            }
            for(int lead=0;lead<4;lead++)
            {
                intact[lead]=Part("Intact"+"ABCD"[lead]);
                snipped[lead]=Part("Cut"+"ABCD"[lead]);
                snipped[lead].gameObject.SetActive(false);
            }
            Transform[] Layers(string name,int count)
            {
                var layers=new Transform[count];
                for(int k=0;k<count;k++) layers[k]=Part(name+k);
                return layers;
            }
            Station Add(Fixture kind,float x,float depth,float h,float w,float d,float height,int left=0)
            {
                var box=new GameObject("Bank "+kind).AddComponent<BoxCollider>();
                box.transform.SetParent(bank,false);
                box.transform.localPosition=new Vector3(-x,h,-depth);
                box.size=new Vector3(w,height,d);
                box.isTrigger=true;
                var item=new Station{kind=kind,target=box,left=left};
                Stations.Add(item);
                if(kind==Fixture.Bullion)item.barValue=new System.Random(System.Guid.NewGuid().GetHashCode()).Next(10,16)*100;
                BankValue+=left*(kind==Fixture.Bullion?item.barValue:ItemInstance.CashLimit);
                return item;
            }
            Part("Cutters").gameObject.SetActive(false);
            Add(Fixture.Kit,-5.79f,15.97f,1.13f,.71f,.5f,.49f);
            Add(Fixture.Relay,-.42f,16.56f,1.29f,1.24f,.21f,.93f);
            Add(Fixture.Seal,-.87f,21.26f,1.49f,.38f,.14f,.37f);
            // Print the same raid code directly on the paper. The close-up is optional.
            var digits=new GameObject("Daily seal digits").AddComponent<TextMesh>();
            digits.transform.SetParent(bank,false);
            digits.transform.localPosition=new Vector3(.87f,1.467f,-21.294f);
            digits.transform.localRotation=Quaternion.Euler(0,180,4);
            digits.anchor=TextAnchor.MiddleCenter;
            digits.font=Resources.Load<Font>("JobUI/Barlow-ExtraBold");
            digits.fontSize=96;
            digits.characterSize=.009f;
            digits.text=Vault.Seal;
            digits.color=new Color32(26,44,78,255);
            sealInk=new Material(Resources.Load<Shader>("WorldText"));
            sealInk.mainTexture=digits.font.material.mainTexture;
            digits.GetComponent<Renderer>().sharedMaterial=sealInk;
            reserve=Part("ReserveDoor");
            barrier=Add(Fixture.Door,-7.2f,24.15f,1.32f,2.25f,.89f,2.64f).target;
            barrier.isTrigger=false;
            closedPosition=barrier.transform.localPosition;
            int i=0;
            foreach(float x in new[]{-7.28f,-5.08f,-2.88f,2.88f,5.08f,7.28f})
            {
                var tray=Add(Fixture.Drawer,x,9.05f,.94f,.98f,.39f,.52f,1);
                string suffix=(++i).ToString("D2");
                tray.moving=Part("Tray"+suffix);
                tray.stock=Part("Notes"+suffix);
                tray.stock.SetParent(tray.moving,true);
            }
            Add(Fixture.Cart,-9.19f,25.74f,1.03f,1.29f,.84f,.55f,5).layers=Layers("WestCash",5);
            Add(Fixture.Cart,-5.21f,25.74f,1.03f,1.29f,.84f,.55f,5).layers=Layers("EastCash",5);
            Add(Fixture.Bullion,-7.2f,26.49f,1.04f,1.3f,.58f,.47f,4).layers=Layers("ReserveGold",4);
            Add(Fixture.Cart,-9.67f,21.51f,1.08f,1.3f,.78f,.32f,2).layers=Layers("OfficeCash",2);
            void Safe(string name,float x,float depth,float h,float edge,int stacks)
            {
                var safe=Add(Fixture.Safe,x,depth,h,.82f,.32f,.79f,stacks);
                safe.puzzle=LockPuzzle.Roll();
                safe.layers=Layers(name+"Cash",stacks);
                safe.moving=new GameObject(name+" hinge").transform;
                safe.moving.SetParent(bank,false);
                safe.moving.localPosition=new Vector3(-edge,h,-depth);
                Part(name+"Door").SetParent(safe.moving,true);
            }
            Safe("Manager",7.32f,16.84f,.76f,7.62f,2);
            Safe("Courier",8.2f,25.82f,.48f,8.58f,3);
            bankAlarm=SpatialSound.Attach(bank.gameObject,Cue.BuildingAlarm);
        }

        internal Station AimBank(Ray ray,float limit)
        {
            Vector3 pos=CityPoint(ray.origin)-BankEntrance;
            if(Mathf.Abs(pos.x)>13 || pos.z>1 || pos.z< -29) return null;
            Station closest=null;
            foreach(var s in Stations)
            {
                if(s.kind==Fixture.Door && Vault.Open) continue;
                if(!s.target.enabled || !s.target.Raycast(ray,out var hit,limit)) continue;
                if(s.kind==Fixture.Drawer && pos.z> -8.98f) continue;
                if(s.kind is Fixture.Cart or Fixture.Bullion && s.target.transform.localPosition.z< -24 && !Vault.Open) continue;
                closest=s;
                limit=hit.distance;
            }
            return closest;
        }
        internal void TripBank(Station station)
        {
            if(Vault.Isolated || Time.time<alarmUntil) return;
            alarmUntil=Time.time+12;
            if(bankAlarm.clip) bankAlarm.Play();
            Active.CityReport(Crime.Robbery,CityPoint(station.Origin));
        }
        internal void AdvanceBank(float dt)
        {
            if(bankAlarm && bankAlarm.isPlaying && (Time.time>=alarmUntil || Vault.Isolated)) bankAlarm.Stop();
            if(Vault.Open && opening<1)
            {
                opening=Mathf.Min(1,opening+dt*.6f);
                reserve.localPosition=new Vector3(Mathf.SmoothStep(0,2.2f,(opening-.33f)/.67f),0,
                    -Mathf.SmoothStep(0,.55f,opening/.33f));
                // Slide the solid leaf with its mesh. It remains solid in its parking pocket.
                barrier.transform.localPosition=closedPosition+reserve.localPosition;
                if(opening>=1) Routes.Refresh(force:true);
            }
            foreach(var s in Stations)
                if(s.opened && s.kind==Fixture.Safe)
                    s.moving.localRotation=Quaternion.RotateTowards(s.moving.localRotation,Quaternion.Euler(0,-108,0),dt*145);
                else if(s.opened && s.kind==Fixture.Drawer)
                {
                    s.moving.localPosition=Vector3.MoveTowards(s.moving.localPosition,Vector3.back*.495f,dt*1.8f);
                    var p=s.target.transform.localPosition;
                    p.z=-9.05f+s.moving.localPosition.z;
                    s.target.transform.localPosition=p;
                }
        }
    }
}
