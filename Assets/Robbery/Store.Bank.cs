using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        // The unrotated district frame is also used for the bank. Keep the bank
        // roster separate so a job in the corner shop never simulates the branch.
        Witness[] regularRoster,branchRoster;
        internal bool AtBank=>branchRoster!=null && Witnesses==branchRoster;
        internal void EnterBank(bool inside)
        {
            if(inside==AtBank) return;
            if(visitor!=null) EndChat();
            Witnesses=inside?branchRoster:regularRoster;
        }

        internal void BuildBankRoster()
        {
            regularRoster=Witnesses;
            branchRoster=new Witness[regularRoster.Length+14];
            regularRoster.CopyTo(branchRoster,0);
            var wing=new GameObject("Royale Bank roster").transform;
            wing.SetParent(root,false);
            int slot=regularRoster.Length;
            var uniforms=new System.Collections.Generic.Dictionary<Transform,string>();
            string[] guests={"B94E33","3D638A","D19738","643652","417C77","B65B72"};
            int guest=0;
            void Place(string role,string model,float x,float depth,float yaw,bool armed=false,float patrol=0)
            {
                var actor=Instantiate(Resources.Load<GameObject>(model),wing,false).GetComponent<CashierReactions>();
                var point=MissionBend.BankEntrance-new Vector3(x,0,depth);
                var start=new Vector3(point.x,yaw,point.z);
                var path=patrol==0 ? new[]{start} : new[]{start,start+Vector3.back*patrol};
                var w=SpawnCustomer(actor,role,path,patrol!=0,bankGuard:armed);
                uniforms[w.Pivot]=role switch
                {
                    "Teller"=>"176052","Manager"=>"143D39","Operations" or "Records"=>"ECE3CF",
                    "Client"=>guests[guest++],_=>"2F6159"
                };
                w.Pivot.SetParent(wing,true);
                w.home=this;
                w.Bank=true;
                w.Inventory=new Pockets(role);
                w.Inventory.Give(ItemDefinition.Change);
                if(armed)
                {
                    w.AssignResistance(WeaponType.Pistol);
                    guards.Register(w);
                }
                branchRoster[slot++]=w;
            }
            Place("Teller","RoyaleAssociateWomanA",-7.66f,9.55f,180);
            Place("Teller","RoyaleAssociateA",-4.36f,9.55f,180);
            Place("Teller","RoyaleAssociateWomanB",5.85f,9.55f,180);
            Place("Manager","RoyaleAssociateB",1.4f,6.55f,145,patrol:-1.45f);
            Place("Operations","CustomerWomanC",-1.65f,24.85f,110,patrol:1.1f);
            Place("Records","RoyaleAssociateA",-2.26f,20.9f,100);
            Place("Lobby guard","RoyaleAssociateB",-1.58f,5.38f,165,true,-1.65f);
            Place("Reserve guard","RoyaleAssociateWomanB",-5.67f,23.18f,132,true);
            Place("Client","CustomerWomanA",-5.18f,7.63f,0);
            Place("Client","CashierActor",-7.27f,7.61f,10);
            Place("Client","CustomerWomanB",-6.18f,6.27f,20);
            Place("Client","CashierWoman",5.13f,7.63f,0);
            Place("Client","CustomerWomanC",3.5f,5.6f,12,patrol:1.1f);
            Place("Client","CashierActor",9.1f,4.66f,-90,patrol:1.6f);
            string Wardrobe(MeshRenderer renderer,string swatch)
            {
                if(swatch is "Swatch_152438" or "Swatch_462436" or "Swatch_205451" or "Swatch_101C29" or "Swatch_4D2538")
                    for(var t=renderer.transform;t && t!=wing;t=t.parent)
                        if(uniforms.TryGetValue(t,out var color))
                            return color=="176052" && renderer.name.StartsWith("Sleeve") ? "Swatch_F8E9CF" : "Swatch_"+color;
                return swatch;
            }
            var extra=ApplyPaints(wing,wardrobe:Wardrobe);
            int n=materialsToRelease.Length;
            System.Array.Resize(ref materialsToRelease,n+extra.Length);
            extra.CopyTo(materialsToRelease,n);
        }

        internal sealed partial class Witness : ISecurityMember
        {
            bool ISecurityMember.Available => BankGuard && !Gone && !Health.Incapacitated &&
                !BeingTied && !Restrained && Call.Compliance<=0;
            internal bool RecognizedSuspect => identified && Vision.Confirmed;
            internal void SecurePost(Store shop,Vector3 point,float dt)
            {
                var delta=Floor(point-Pivot.position);
                if (delta.sqrMagnitude<1 || Health.Disarmed || Resistance==null) return;
                Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-delta),280*dt);
                Pursue(shop,delta,dt);
            }
            internal bool Bank;
            internal readonly bool BankGuard;
            bool Walkable(Store shop,Vector3 a,Vector3 b)=>AllowedInRoom(shop,b) &&
                (Bank ? (!BankGuard || MissionBend.InBank(b)) && shop.city.Routes.Clear(a,b) : shop.map.Clear(a,b));
            Vector3 Waypoint(Store shop,Vector3 a,Vector3 b)=>Bank ? shop.city.Routes.Next(a,b) : shop.map.Next(a,b);
        }
    }
}
