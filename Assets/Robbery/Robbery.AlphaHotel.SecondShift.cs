#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        enum HotelBundle { None, Press, Collected, Lift, Laundry, Ready }
        enum HotelCash { Bar, Courier, Lift, Guard, Counter, Taken }

        sealed partial class HotelRoutes
        {
            internal AlphaActor Reader,Pool,Keeper,Clerk;
            internal ItemInstance Emerald,Deposit,TowelChoice;
            internal Pockets Book,Laundry;
            internal string TowelHint;
            internal bool Traced,Read,WaitForWash,CheckWarned,Watched,AtLift;
            internal int Stairs;
            internal HotelBundle Towels;
            internal HotelCash Cash;
            internal float BookTime,LoadTime,DepositTime,Inspection;
            internal Transform JewelModel,CashModel;
        }

        // Physical faces measured on Maravelle's exported shelves and counters.
        static Vector3 HotelBook => new(-7.59f,7.82f,3.79f);
        static Vector3 HotelSpine => new(-11.02f,8.36f,3.8f);
        static Vector3 HotelPress => new(-10.45f,11.92f,14.59f);
        static Vector3 HotelSorter => new(7.32f,4.6f,5.21f);
        static Vector3 HotelCounter => new(-8.03f,1.13f,7.48f);

        void StartHotelSecondShift()
        {
            hotel.Reader=RouteActor("Library guest");
            hotel.Pool=RouteActor("Pool attendant");
            hotel.Clerk=RouteActor("Receptionist");
            hotel.Keeper=RouteActor("Housekeeper");
            hotel.Emerald=AddAlphaToken(hotel.Reader,"Emerald");
            string location=AlphaLevel.Maps[alphaSelection].title;
            hotel.Book=new Pockets(location,"HOLLOW BOOK",ContainerAccess.MonitoredStock);
            hotel.Laundry=new Pockets(location,"LAUNDRY SORTER",ContainerAccess.MonitoredStock);
            var grid=hotel.Pool.Inventory.Grid;
            for (int i=0;i<grid.Count;i++)
                if (grid.IsCash(i)) { hotel.Deposit=grid.ItemAt(i); break; }
        }

        void TickHotelSecondShift(float dt)
        {
            TickHotelLibrary(dt);
            TickHotelTowels(dt);
            TickHotelDeposit(dt);
        }

        bool HotelSecondShift(Ray ray,bool pressed)
        {
            var feet=player.transform.position;
            if (feet.y>9)
                return HotelTowelPress(ray,pressed) || WatchHotelDeposit(ray,pressed);
            if (feet.y>6) return HotelLibrary(ray,pressed);
            if (feet.y>2) return HotelLaundry(ray,pressed);
            return HotelNightCash(ray,pressed);
        }

        // A called-out person must be visible and standing. Rear F/G and weapon
        // threats keep priority even while the person is carrying something.
        bool HotelWatch(Ray ray,AlphaActor person)
        {
            if (!person.OnDuty || weapons.ThreatWeapon!=WeaponType.Fists ||
                (person.Pivot.position-player.transform.position).sqrMagnitude>25) return false;
            return AlphaTarget(ray,4.5f,out var distance)==person &&
                   (distance>AlphaRearReach || !AlphaRear(person,ray.origin));
        }

        static bool HotelRemove(AlphaActor actor,ItemInstance item)
        {
            var grid=actor.Inventory.Grid;
            for (int i=0;i<grid.Count;i++)
                if (grid.ItemAt(i)==item)
                {
                    grid.Discard(i);
                    return true;
                }
            return false;
        }

        // Use the same fitted, non-physical models as the other hotel caches.
        Transform HotelShow(ItemInstance item,Vector3 rest,float span)
        {
            var template=AlphaTemplate(item.definitionId,item);
            var model=Instantiate(template.model,AlphaRoot,false);
            float scale=span/Mathf.Max(template.size.x,Mathf.Max(template.size.y,template.size.z));
            model.localScale=Vector3.one*scale;
            model.position=rest+Vector3.up*(.002f+template.size.y*scale*.5f);
            model.gameObject.SetActive(true);
            return model;
        }

        void HotelHide(ref Transform model)
        {
            if (!model) return;
            model.gameObject.SetActive(false);
            Destroy(model.gameObject);
            model=null;
        }

        bool TakeHotelObject(ItemInstance item,Vector3 at)
        {
            if (!bag.Receive(item)) { Notify("No space in inventory"); return false; }
            SpatialSound.PlayAt(ItemSounds.Resolve(item.definitionId,ItemAction.Collect),at);
            AlphaReport(player.transform.position,"Theft");
            return true;
        }

        void TickHotelLibrary(float dt)
        {
            var reader=hotel.Reader;
            if (hotel.Emerald==null) return;
            if (hotel.Book.Grid.Count>0)
            {
                hotel.BookTime-=dt;
                if (hotel.BookTime<=0 && reader.Inventory.Grid.Receive(hotel.Emerald))
                {
                    HotelHide(ref hotel.JewelModel);
                    hotel.Book.Grid.Discard(0);
                }
                return;
            }
            var at=reader.Pivot.position;
            if (!hotel.Read || !reader.OnDuty || at.x>-10 || at.z>4.72f || reader.Facing.z>0) return;
            // The same emerald can be stolen from the reader or the book, never both.
            if (!HotelRemove(reader,hotel.Emerald)) { hotel.Emerald=null; return; }
            if (!hotel.Book.Grid.PlaceIntact(hotel.Emerald))
            {
                reader.Inventory.Grid.Receive(hotel.Emerald);
                return;
            }
            hotel.BookTime=17;
            reader.Pause=1.1f;
            reader.Face(HotelSpine,1);
            SpatialSound.PlayAt(Cue.PaperDocument,HotelSpine);
            if ((player.transform.position-at).sqrMagnitude<45) Notify("Red spine on the west wall");
        }

        bool HotelLibrary(Ray ray,bool pressed)
        {
            if (hotel.Emerald==null) return false;
            if (!hotel.Traced && HotelWatch(ray,hotel.Reader))
            {
                AlphaHint("Watch the reader");
                if (pressed)
                {
                    hotel.Traced=true;
                    Notify("Red cover on the coffee table");
                }
                return true;
            }
            if (!hotel.Read && HotelAim(ray,HotelBook,"P Espresso table.004",.37f))
            {
                if (!hotel.Traced) AlphaHint("Watch the reader first",enabled:false);
                else
                {
                    AlphaHint("Check the red cover");
                    if (pressed)
                    {
                        hotel.Read=true;
                        SpatialSound.PlayAt(Cue.PaperDocument,HotelBook);
                        Notify("Follow the reader to the shelf");
                    }
                }
                return true;
            }
            if (!hotel.Read || !HotelAim(ray,HotelSpine,"P Lacquered bookcase.008",.45f)) return false;
            if (hotel.Book.Grid.Count==0) { AlphaHint("Wait for the reader",enabled:false); return true; }
            AlphaHint("Open hollow book",danger:true);
            if (pressed)
            {
                SpatialSound.PlayAt(Cue.PaperDocument,HotelSpine);
                if (!hotel.JewelModel)
                    hotel.JewelModel=HotelShow(hotel.Emerald,new Vector3(-10.96f,8.228f,3.8f),.105f);
                OpenSearch(hotel.Book,HotelBookTaken);
            }
            return true;
        }

        // Monitored stock reports a transfer once, when the real stash closes.
        // Browsing, a full bag or backing out leaves the original object in place.
        void HotelBookTaken()
        {
            if (hotel==null) return;
            HotelHide(ref hotel.JewelModel);
            hotel.Emerald=null;
            AlphaReport(player.transform.position,"Theft");
        }

        static int HotelJewel(Backpack grid)
        {
            for (int i=0;i<grid.Count;i++)
                if (grid.ItemAt(i).JewelryValue>0) return i;
            return -1;
        }

        bool HotelTowelPress(Ray ray,bool pressed)
        {
            if (!HotelAim(ray,HotelPress,"R Linen press.007",.58f)) return false;
            if (hotel.Laundry.Grid.Count>0)
            {
                AlphaHint(hotel.Towels==HotelBundle.Press ? "Waiting for collection" : "Check the laundry sorter",enabled:false);
                return true;
            }
            int index=HotelJewel(bag);
            if (index<0) return false; // Preserve the ordinary towel press inspection.
            if (!hotel.Pool.OnDuty || !hotel.Keeper.OnDuty)
            {
                AlphaHint("Towel service paused",enabled:false);
                return true;
            }
            var item=bag.ItemAt(index);
            if (hotel.TowelChoice!=item)
            {
                hotel.TowelChoice=item;
                hotel.TowelHint="Hide "+(item.IsJewelBag ? item.Bag.title : item.UnitName)+" in towels";
            }
            AlphaHint(hotel.TowelHint,danger:true);
            if (pressed)
            {
                if (!hotel.Laundry.Grid.PlaceIntact(item)) { Notify("No space in the sorter"); return true; }
                hotel.TowelChoice=null;
                bag.Discard(index);
                hotel.Towels=HotelBundle.Press;
                SpatialSound.PlayAt(Cue.ClothRustle,HotelPress);
                Notify("Retrieve it at guest floor laundry");
                AlphaReport(player.transform.position,"Theft");
            }
            return true;
        }

        void TickHotelTowels(float dt)
        {
            var staff=hotel.Pool;
            var p=staff.Pivot.position;
            var feet=player.transform.position;
            bool working=staff.OnDuty;
            bool atLift=Mathf.Abs(p.x+4.5f)<1.25f && Mathf.Abs(p.z-9.5f)<.6f;
            if (working && atLift && !hotel.AtLift)
            {
                hotel.Inspection=5;
                staff.Pause=5;
                staff.Face(new Vector3(-4.5f,10.83f,12.7f),1);
            }
            hotel.AtLift=atLift;
            if (hotel.Inspection>0)
            {
                hotel.Inspection-=dt;
                if (working && feet.y>10 && Mathf.Abs(feet.x+4.5f)<3.5f && feet.z>8.5f &&
                    feet.z<12.85f && HotelJewel(bag)>=0)
                {
                    if (!hotel.CheckWarned)
                    {
                        hotel.CheckWarned=true;
                        Notify("Jewelry check ahead. Try the towel press");
                    }
                    if (feet.z>11.25f && Mathf.Abs(feet.x+4.5f)<1.3f && staff.Sees(AlphaChest,player))
                    {
                        hotel.Inspection=0;
                        AlphaReport(feet,"Bag check",true);
                    }
                }
            }
            else hotel.CheckWarned=false;

            // The load moves only after collection and a real pass at the lift.
            // While it is out of the pack it contributes nothing to extraction.
            switch (hotel.Towels)
            {
                case HotelBundle.Press:
                    if (working && p.x<-9.75f && p.z>13.5f)
                    {
                        hotel.Towels=HotelBundle.Collected;
                        SpatialSound.PlayAt(Cue.ClothRustle,HotelPress);
                    }
                    break;
                case HotelBundle.Collected:
                    if (!working) hotel.Towels=HotelBundle.Press;
                    else if (atLift)
                    {
                        hotel.Towels=HotelBundle.Lift;
                        hotel.LoadTime=6;
                    }
                    break;
                case HotelBundle.Lift:
                    hotel.LoadTime-=dt;
                    if (hotel.LoadTime<=0) hotel.Towels=HotelBundle.Laundry;
                    break;
                case HotelBundle.Laundry:
                    var keeper=hotel.Keeper;
                    if (keeper.Pivot.position.z>4) hotel.WaitForWash=false;
                    if (!hotel.WaitForWash && keeper.OnDuty && keeper.Pivot.position.z<3)
                    {
                        hotel.Towels=HotelBundle.Ready;
                        hotel.LoadTime=24;
                        SpatialSound.PlayAt(Cue.ClothRustle,HotelSorter);
                        if (Mathf.Abs(feet.y-3.63f)<1) Notify("Towels on the laundry sorter");
                    }
                    break;
                case HotelBundle.Ready:
                    hotel.LoadTime-=dt;
                    if (hotel.LoadTime>0) break;
                    hotel.Towels=HotelBundle.Laundry;
                    hotel.WaitForWash=true;
                    if (Mathf.Abs(feet.y-3.63f)<1) Notify("Wait for the next wash");
                    break;
            }
        }

        bool HotelLaundry(Ray ray,bool pressed)
        {
            if (hotel.Laundry.Grid.Count==0 || !HotelAim(ray,HotelSorter,"1 Linen sorter.001",.58f)) return false;
            if (hotel.Towels!=HotelBundle.Ready)
            {
                AlphaHint("Wait for the towels",enabled:false);
                return true;
            }
            AlphaHint("Search laundry sorter",danger:true);
            if (pressed)
            {
                PlayItem(Cue.OpenContainer);
                OpenSearch(hotel.Laundry,HotelLaundryTaken);
            }
            return true;
        }

        void HotelLaundryTaken()
        {
            if (hotel==null) return;
            if (hotel.Laundry.Grid.Count==0) hotel.Towels=HotelBundle.None;
            AlphaReport(player.transform.position,"Theft");
        }

        void CarryHotelDeposit(AlphaActor courier)
        {
            if (!hotel.CashModel) hotel.CashModel=HotelShow(hotel.Deposit,HotelCounter,.19f);
            var hand=courier.Rig.Actor.CarryPoint;
            hotel.CashModel.SetParent(hand ? hand : courier.Pivot,true);
            hotel.CashModel.localPosition=hand ? Vector3.zero : new Vector3(-.36f,.88f,-.1f);
            hotel.CashModel.localRotation=Quaternion.identity;
            hotel.CashModel.gameObject.SetActive(true);
        }

        bool WatchHotelDeposit(Ray ray,bool pressed)
        {
            if (hotel.Cash!=HotelCash.Courier || hotel.Watched || !HotelWatch(ray,hotel.Pool)) return false;
            AlphaHint("Watch the cash run");
            if (pressed)
            {
                hotel.Watched=true;
                hotel.Stairs=0;
                Notify("Beat the lift to reception by stairs");
            }
            return true;
        }

        void ReturnHotelDeposit()
        {
            HotelHide(ref hotel.CashModel);
            if (hotel.Cash!=HotelCash.Courier) hotel.Pool.Inventory.Grid.Receive(hotel.Deposit);
            if (hotel.Watched) Notify("Missed the cash run");
            hotel.Watched=false;
            hotel.Cash=HotelCash.Bar;
        }

        void TickHotelDeposit(float dt)
        {
            if (hotel.Deposit==null || hotel.Cash==HotelCash.Taken) return;
            var pool=hotel.Pool;
            var guard=hotel.Guard;
            var feet=player.transform.position;
            // Mark the three intermediate landings on the real service stairs.
            // A ride straight down in the same lift cannot beat the handoff.
            if (hotel.Watched && feet.x>7.4f && feet.x<10.6f && feet.z>14.15f)
            {
                if (Mathf.Abs(feet.y-9.03f)<.58f) hotel.Stairs|=1;
                if (Mathf.Abs(feet.y-5.43f)<.58f) hotel.Stairs|=2;
                if (Mathf.Abs(feet.y-1.83f)<.58f) hotel.Stairs|=4;
            }

            switch (hotel.Cash)
            {
                case HotelCash.Bar:
                    if (pool.Pivot.position.x<9.25f || !pool.OnDuty) return;
                    if (!CarriesToken(pool.Inventory.Grid,hotel.Deposit.uuid)) { hotel.Deposit=null; return; }
                    hotel.Cash=HotelCash.Courier;
                    CarryHotelDeposit(pool);
                    if (feet.y>10 && feet.x>4) Notify("Pool takings bound for reception");
                    break;
                case HotelCash.Courier:
                    if (!pool.OnDuty || !CarriesToken(pool.Inventory.Grid,hotel.Deposit.uuid))
                    {
                        ReturnHotelDeposit();
                        return;
                    }
                    if (!hotel.AtLift) return;
                    if (!hotel.Watched || !HotelRemove(pool,hotel.Deposit))
                    {
                        ReturnHotelDeposit();
                        return;
                    }
                    hotel.CashModel.gameObject.SetActive(false);
                    hotel.Cash=HotelCash.Lift;
                    hotel.DepositTime=14;
                    break;
                case HotelCash.Lift:
                    hotel.DepositTime-=dt;
                    if (hotel.DepositTime>0) return;
                    if (hotel.Stairs!=7 || feet.y>1.25f || feet.x>-5.5f ||
                        !guard.OnDuty || !hotel.Clerk.OnDuty)
                    {
                        ReturnHotelDeposit();
                        return;
                    }
                    if (guard.Pivot.position.z<10.15f)
                    {
                        if (hotel.DepositTime< -42) ReturnHotelDeposit();
                        return;
                    }
                    hotel.Cash=HotelCash.Guard;
                    hotel.DepositTime=18;
                    CarryHotelDeposit(guard);
                    Notify("Security has the cash");
                    break;
                case HotelCash.Guard:
                    hotel.DepositTime-=dt;
                    if (!guard.OnDuty || !hotel.Clerk.OnDuty || hotel.DepositTime<=0)
                    {
                        ReturnHotelDeposit();
                        return;
                    }
                    if (guard.Pivot.position.x> -7.05f) return;
                    hotel.Cash=HotelCash.Counter;
                    hotel.DepositTime=12;
                    guard.Pause=1;
                    guard.Face(HotelCounter,1);
                    hotel.Clerk.Pause=2;
                    hotel.Clerk.Face(HotelCounter,1);
                    HotelHide(ref hotel.CashModel);
                    hotel.CashModel=HotelShow(hotel.Deposit,HotelCounter,.2f);
                    SpatialSound.PlayAt(Cue.PaperDocument,HotelCounter);
                    break;
                case HotelCash.Counter:
                    hotel.DepositTime-=dt;
                    if (hotel.DepositTime<=0) ReturnHotelDeposit();
                    break;
            }
        }

        bool HotelNightCash(Ray ray,bool pressed)
        {
            if (hotel.Cash!=HotelCash.Counter || !HotelAim(ray,HotelCounter,"G Concierge desk",.32f)) return false;
            AlphaHint("Take cash",danger:true);
            if (pressed && TakeHotelObject(hotel.Deposit,HotelCounter))
            {
                HotelHide(ref hotel.CashModel);
                hotel.Cash=HotelCash.Taken;
                hotel.Deposit=null;
            }
            return true;
        }
    }
}
#endif
