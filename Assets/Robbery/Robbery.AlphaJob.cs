#if UNITY_EDITOR || RR_ALPHA_LEVELS
using System;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        AlphaJob alphaJob;
        int alphaSeed;
        bool AlphaLive => alphaJob!=null;
        internal AlphaJob LiveJob => alphaJob;
        internal Backpack AlphaBag => bag;
        internal Transform AlphaRoot => alphaWorld ? alphaWorld.transform : null;
        string alphaHintText,alphaBinding,alphaSecondary,alphaOtherKey;
        bool alphaDanger,alphaEnabled,alphaExitRequested;
        float alphaProgress;
        int alphaSecuredGoods;

        // The title owns this world. No garage, global session, slot, mission or dispatcher.
        internal void EnterAlphaJob(int index,int seed)
        {
            if (alphaWorld || !titleScreen) return;
            EnterAlphaLevel(index);
            if (!alphaWorld) return;
            var map=AlphaLevel.Maps[index];
            alphaJob=AlphaJob.Read(map,alpha);
            alphaSeed=seed;
            alphaPicker=titleScreen=false;
            career=GameSaveData.NewCareer();
            bag=career.inventory.pack;
            pockets=career.inventory.Pockets;
            pockets.IsProtected=true;
            foreach(var tool in new[]{ItemDefinition.Cutters,ItemDefinition.ZipTie,ItemDefinition.Lockpick})
                if (!bag.Receive(ItemInstance.Create(tool))) throw new InvalidOperationException("Starter equipment: "+tool);
            startingCash=CarriedValue;
            bag.DuffleFilled+=PlayDuffleFull;
            inventoryActions=new InventoryActions(cue=>PlayItem(cue));
            duffleIcon=Resources.Load<Texture2D>("JobUI/Duffle");
            ammo=new PistolAmmo(bag,career.equippedMagazine);
            var sounds=new GameObject("Item sounds");
            sounds.transform.SetParent(AlphaRoot,false);
            pickupSound=SpatialSound.Attach(sounds);
            medicine=new MedicineHold(this);
            stash=new StashScreen(controls??=new InteractionUI(),Drop,inventoryActions,PlayDuffleFull,medicine)
                { Inspect=InspectJewelry, PlayerPockets=pockets, ShowPocketRetention=false };
            // This camera is already active. Do not initiate scene travel on entry or return.
            travel=new JobTravel(null,false);
            var hand=new GameObject("Weapon View");
            hand.SetActive(false);
            hand.transform.SetParent(transform,false);
            weapons=hand.AddComponent<WeaponView>();
            weapons.UseLoadout(career);
            weapons.Ammo=ammo;
            weapons.Impact+=ResolveImpact;
            hand.SetActive(true);
            health=MaxHealth;
            previousFill=previousTrail=1;
            lastHit=float.NegativeInfinity;
            stamina=new PlayerStamina();
            robberySeconds=0;
            waitForInteractRelease=waitForMouseRelease=true;
            alphaExitRequested=false;
            alphaSecuredGoods=0;
            StartAlphaLoot();
            StartAlphaPeople();
            StartAlphaPockets();
            StartAlphaSecurity();
            StartAlphaMap();
            StartAlphaRoutes();
            SetMode(ScreenMode.Playing);
            Physics.SyncTransforms();
        }

        void StopAlphaJob()
        {
            alphaRoutes?.Stop();
            alphaRoutes=null;
            StopAlphaMap();
            StopAlphaSecurity();
            StopAlphaPockets();
            StopAlphaPeople();
            StopAlphaLoot();
            stash?.Close();
            stash=null;
            medicine?.Cancel();
            medicine=null;
            StopHealthAudio();
            if (weapons)
            {
                weapons.Impact-=ResolveImpact;
                weapons.gameObject.SetActive(false);
                Destroy(weapons.gameObject);
                weapons=null;
            }
            travel?.Release();
            travel=null;
            backdrop.Release();
            bag.DuffleFilled-=PlayDuffleFull;
            bag=new Backpack();
            pockets=Backpack.Protected();
            ammo=null;
            career=null;
            pickup=null;
            pickupSound=null;
            exitDrops=null;
            alphaJob=null;
            alphaHintText=alphaSecondary=null;
            toastUntil=noticeUntil=0;
            waitForInteractRelease=manual=false;
            recoil=recoilVelocity=0;
            mode=ScreenMode.Playing;
            Time.timeScale=1;
            stamina=new PlayerStamina();
            SyncAdrenalineBlur();
            CloseJewelry();
            ResetBodyAction();
            ResetPauseMenu();
            titleScreen=true;
            Pad.Barrier();
        }

        void AlphaSearch(ISearchContainer container)
        {
            stash.ShowPockets(bag,container,()=>AlphaReport(player.transform.position,"Theft"));
            SetMode(ScreenMode.Stash);
        }

        void AlphaHint(string text,string binding="E",bool danger=false,float progress=0f,bool enabled=true)
        {
            alphaHintText=text;
            alphaBinding=binding;
            alphaDanger=danger;
            alphaProgress=progress;
            alphaEnabled=enabled;
        }

        void AlphaSecondHint(string text,string binding)
        {
            alphaSecondary=text;
            alphaOtherKey=binding;
        }

        bool NearAlphaExit(out AlphaJob.Point exit)
        {
            var feet=player.transform.position;
            foreach(var goal in alphaJob.exits)
            {
                var delta=goal.at-feet;
                if (Mathf.Abs(delta.y)>.85f || delta.sqrMagnitude>1.55f*1.55f) continue;
                if (goal.outward!=Vector3.zero && Vector3.Dot(player.transform.forward,goal.outward)<=0) continue;
                if (Physics.Linecast(feet+Vector3.up,goal.at+Vector3.up,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) continue;
                exit=goal;
                return true;
            }
            exit=null;
            return false;
        }

        void TickAlphaJob(float dt,bool pressed,bool held,bool hostile,bool grab,bool grabbing)
        {
            robberySeconds+=dt;
            warning-=dt;
            alphaHintText=alphaSecondary=null;
            alphaFocus=null;
            pickup=null;
            alpha.Advance(dt,player);
            if(player.transform.position.y<resetBelow) PlaceVisitor(alpha.spawn,alpha.yaw);
            var ray=new Ray(transform.position,transform.forward);
            alphaRoutes?.Tick(dt);
            bool occupied=alphaRoutes!=null && !weapons.Bashing && alphaRoutes.Interact(ray,pressed);
            if(!occupied) occupied=TickAlphaPockets(ray,dt,pressed,held,hostile,grab,grabbing);
            if(!occupied) occupied=AlphaPanel(ray,pressed);
            if(!occupied && Physics.Raycast(ray,out var hit,2.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out pickup))
            {
                if(pressed) CollectPickup();
                occupied=true;
            }
            // A nearby exit is a fallback, never a substitute for an aimed interaction.
            if(!occupied) alphaFocus=alpha.Focus(player.transform.position,transform);
            if(!occupied && alphaFocus==null && NearAlphaExit(out var exit))
            {
                AlphaHint("Extract at "+exit.name);
                alphaExitRequested=pressed;
                occupied=true;
            }
            if(alphaFocus!=reading) reading=null;
            var mechanism=alphaFocus as AlphaLevel.Mechanism;
            TickAlphaLoot(mechanism,dt,pressed,held);
            if(occupied || mechanism!=null) return;
            if(alphaFocus==null)
            {
                if(Pad.Square && !weapons.Bashing) weapons.Reload();
                return;
            }
            if(alphaFocus.Travel)
            {
                AlphaHint(alphaFocus.label);
                if(pressed) PlaceVisitor(alphaFocus.to,alphaFocus.yaw);
            }
            else
            {
                AlphaHint("Inspect "+alphaFocus.label);
                if(pressed) reading=reading==alphaFocus ? null : alphaFocus;
            }
        }

        void AdvanceAlphaJob(float dt)
        {
            TickAlphaSecurity(dt);
            TickAlphaPeople(dt);
            // Security resolves on the same frame before departure.
            if(!alphaExitRequested) return;
            alphaExitRequested=false;
            if(mode==ScreenMode.Playing && NearAlphaExit(out _)) RequestExit();
        }

        void FinishAlphaJob(JobOutcome result)
        {
            if(mode==ScreenMode.Results) return;
            outcome=result;
            weapons.InterruptAttack();
            if(result==JobOutcome.Abandoned) { LeaveAlphaLevel(); return; }
            if(result==JobOutcome.Escaped)
                foreach(var grid in new[]{bag,pockets})
                    for(int i=0;i<grid.Count;i++)
                    {
                        var item=grid.ItemAt(i);
                        if(item.Goods!=null) alphaSecuredGoods+=item.Quantity;
                    }
            StopHealthAudio();
            PlayItem(result==JobOutcome.Escaped && JobHaul>0 ? Cue.ExitWithCash : Cue.ExitEmpty);
            SetMode(ScreenMode.Results);
        }

        void DrawAlphaAction(float y)
        {
            if (reading!=null)
            {
                DrawInspection(y+83);
                return;
            }
            if (alphaHintText==null) return;
            if (alphaSecondary!=null)
            {
                Panel(-210,y-36,420,72,Chip,9);
                Hint(-187,y,alphaBinding,alphaHintText,alphaDanger,21);
                Panel(0,y-16,1,32,Slate);
                Hint(22,y,alphaOtherKey,alphaSecondary,true,21);
            }
            else controls.Prompt(y,alphaHintText,alphaDanger,alphaBinding,alphaEnabled);
            if(alphaProgress>0) Panel(-105,y+30,210*Mathf.Clamp01(alphaProgress),6,Mint,3);
        }
    }
}
#endif
