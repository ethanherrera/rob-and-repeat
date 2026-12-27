using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobAndRepeat.Tests
{
    public sealed class MissionBendTests : DesktopInputTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;

        // Count actual searchable fixtures, including empty ones. Counter unit zero
        // becomes the loose prop. A cyclic start offset does not change occupancy.
        static void MeasureStock(Store store,string site)
        {
            const int trials=5000;
            int before=0,after=0,spots=0;
            foreach(var source in Merchandise.All.sources)
            {
                if(source.site!=site)continue;
                int racks=0;
                foreach(var row in store.stock)if(row.Key.name==source.fixture)racks++;
                Assert.Positive(racks);
                spots+=racks;
                int first=source.fixture=="Counter"?1:0;
                before+=Mathf.Min(source.count-first,racks);
                var filled=new bool[racks];
                for(int seed=0;seed<trials;seed++)
                {
                    System.Array.Clear(filled,0,racks);
                    var random=new System.Random(seed);
                    for(int i=0;i<source.count;i++)
                    {
                        if(!source.Stock(random,i))continue;
                        source.Roll(random,i);
                        if(i<first || filled[i%racks])continue;
                        filled[i%racks]=true;
                        after++;
                    }
                }
            }
            TestContext.WriteLine($"{site} occupied fixtures {before}/{spots} to {(double)after/trials}/{spots}");
            Assert.Less(after,before*trials);
        }

        static void Unlock(LockPuzzle puzzle, Backpack pack)
        {
            Assert.True(pack.Receive(ItemInstance.Create(ItemDefinition.Lockpick)));
            puzzle.Begin();
            for (int i=0;i<3000 && !puzzle.Solved;i++)
            {
                puzzle.Advance(.01f);
                if (!puzzle.Ready) continue;
                bool memory=puzzle.Kind==LockPuzzle.Game.Memory;
                if (memory ? puzzle.Light==puzzle.Target : puzzle.Close) puzzle.Press(pack);
                else puzzle.Move(memory || puzzle.Angle<puzzle.Target ? 1 : -1,.01f);
            }
            Assert.True(puzzle.Solved);
        }

        [UnityTest]
        public IEnumerator StorefrontPanesFollowTheDistrictWithoutBlockingEntrances()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Selected;
            try
            {
                GameSession.Selected=GameSession.Job.MissionBend;
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var city=Object.FindAnyObjectByType<MissionBend>();
                var player=city.GetComponentInParent<CharacterController>();
                MeshRenderer brokenCorner=null;
                foreach(var site in new[]{"corner","market","jewelry","corner"})
                {
                    var point=city.DebugPoint(site,out float yaw);
                    player.enabled=false;
                    player.transform.position=point;
                    player.enabled=true;
                    city.Approach(player,ref yaw);
                    Physics.SyncTransforms();
                    var root=(Transform)typeof(Store).GetField("root",Private).GetValue(city.Active);
                    var panes=new List<(MeshRenderer surface,Collider wall,Ray shot)>();
                    foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        if(renderer.name!="Storefront glass" && !renderer.name.StartsWith("StreetPane")) continue;
                        Assert.True(renderer.sharedMaterial.shader.isSupported);
                        Assert.IsNull(renderer.GetComponent<Collider>());
                        Assert.Greater(renderer.bounds.size.y,.15f);
                        var normal=renderer.name.StartsWith("StreetPane") ? Vector3.forward : renderer.transform.forward;
                        Assert.True(Physics.Raycast(renderer.bounds.center-normal*.4f,normal,out var hit,.8f));
                        Assert.That(hit.collider.name,Is.EqualTo("Window").Or.EqualTo("Wall"));
                        Assert.True(GlassPane.Passes(hit,out var panel),renderer.name);
                        Assert.AreSame(renderer,panel.Surface);
                        panes.Add((renderer,hit.collider,new Ray(renderer.bounds.center-normal*.4f,normal)));
                        foreach(var direction in new[]{normal,-normal})
                        {
                            var origin=renderer.bounds.center-direction*.4f;
                            city.Active.FirstSurface(new Ray(origin,direction),StrikeKind.Bullet,out bool stopped,out _,out var impact);
                            Assert.True(!stopped || impact.distance>.8f,site);
                            Assert.AreNotSame(hit.collider,impact.collider,site);
                            Assert.True((bool)typeof(Store).GetMethod("ClearShot",Private).Invoke(city.Active,
                                new object[]{city.Roster[0],origin,origin+direction*.8f}),site);
                        }
                    }
                    Assert.AreEqual(site=="corner" ? 20 : site=="market" ? 14 : 8,panes.Count,site);
                    Assert.False(Physics.Raycast(new Vector3(0,1.5f,-5.3f),Vector3.forward,1),site);
                    if (site=="corner" && brokenCorner)
                    {
                        Assert.False(brokenCorner.enabled,"The pane stays broken on returning to the shop");
                        continue;
                    }

                    var target=panes[0];
                    Assert.Greater(panes.FindAll(p=>p.wall==target.wall).Count,1);
                    city.Active.Strike(target.shot,StrikeKind.Bullet,out _);
                    foreach (var pane in panes)
                        Assert.AreEqual(pane.surface!=target.surface,pane.surface.enabled,site);
                    if (site=="corner") brokenCorner=target.surface;
                }
            }
            finally { GameSession.Selected=previous; }
        }

        [UnityTest]
        public IEnumerator FirstJobCanIgnoreTheShopAndLeaveAfterTakingFromTheBank()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Current;
            var selected=GameSession.Selected;
            var data=GameSaveData.NewCareer();
            data.tutorialEnabled=true;
            GameSession.Reattach(data);
            GameSession.Selected=GameSession.Job.MissionBend;
            try
            {
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                var game=Object.FindAnyObjectByType<Robbery>();
                var city=game.GetComponent<MissionBend>();
                var player=game.GetComponentInParent<CharacterController>();
                object Read(string field)=>typeof(Robbery).GetField(field,Private).GetValue(game);
                ((JobTravel)Read("travel")).Release();
                var shop=city.Spawn==MissionBend.Parking ? new Vector2(46,67.2f) : new Vector2(163.5f,64.4f);
                Assert.AreEqual(shop,game.MapTarget);
                Assert.AreEqual(Lesson.Arrival,Read("currentTip"));
                Assert.IsNull(Read("waypoint"));

                // Use the same street collision grid as the district, up to each public entrance.
                void CheckRoute(Vector3 from,Vector3 entrance)
                {
                    for(int i=0;i<200 && Vector3.Distance(from,entrance)>.5f;i++)
                    {
                        var step=city.Routes.Next(from,entrance);
                        Assert.True(city.Routes.Clear(from,step));
                        Assert.AreNotEqual(from,step,"Blocked approach from "+from);
                        from=step;
                    }
                    Assert.Less(Vector3.Distance(from,entrance),.51f);
                }
                CheckRoute(MissionBend.Parking,Vector3.back*6.6f);
                CheckRoute(MissionBend.Garden,MissionBend.Offset+new Vector3(164.5f,0,-55));

                void MoveTo(Vector3 point)
                {
                    player.enabled=false;
                    player.transform.position=city.WorldPoint(point)+Vector3.up*.05f;
                    player.enabled=true;
                    Physics.SyncTransforms();
                }
                MoveTo(MissionBend.BankEntrance+Vector3.back*3);
                float yaw=0;
                city.Approach(player,ref yaw);
                typeof(Robbery).GetMethod("TickTutorial",Private).Invoke(game,new object[]{Keyboard.current});
                Assert.IsNull(game.MapTarget,"Entering another business retires the suggestion");
                var drawer=city.Stations.Find(s=>s.kind==MissionBend.Fixture.Drawer);
                game.UseBank(drawer);
                Assert.IsNull(game.MapTarget,"Opening the drawer is not taking cash");
                int start=((Backpack)Read("bag")).Value;
                game.UseBank(drawer);
                Assert.Greater(((Backpack)Read("bag")).Value,start);
                Assert.AreEqual(Robbery.Plan(city.Extraction),game.MapTarget);
                Assert.AreEqual(Lesson.Cash,Read("currentTip"));
                Assert.Zero((int)data.lessons,"Transient route tips must not consume lesson bits");
                Assert.IsNull(Read("waypoint"));
                MoveTo(city.Extraction);
                city.Approach(player,ref yaw);
                typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
                var lateUpdate=typeof(Robbery).GetMethod("LateUpdate",Private);
                lateUpdate.Invoke(game,null);
                Assert.AreEqual("Playing",Read("mode").ToString(),"Heat blocks automatic extraction");
                for(int i=0;i<800 && city.Dispatch.Heat!=Crime.None;i++)
                    city.Active.ObserveWeapon(WeaponType.Fists,game.transform.position,.05f);
                Assert.AreEqual(Crime.None,city.Dispatch.Heat);
                lateUpdate.Invoke(game,null);
                Assert.AreEqual("Results",Read("mode").ToString());
                Assert.AreEqual(1,data.progress.raids);
                yield return SceneManager.LoadSceneAsync("Prototype");
                yield return null;
                game=Object.FindAnyObjectByType<Robbery>();
                Assert.IsNull(game.MapTarget,"No automatic pin on the second visit");
                Assert.AreEqual(Lesson.None,Read("currentTip"));
            }
            finally
            {
                Time.timeScale=1;
                GameSession.Selected=selected;
                GameSession.Reattach(previous);
            }
        }

        [UnityTest]
        public IEnumerator SanRosarioCombinesShopsBlocksBothHotExitsAndCommitsOnlyOnSuccess()
        {
            if (Application.productName!="RobAndRepeatRegression") Assert.Ignore("Use isolated Play Mode.");
            var previous=GameSession.Current;
            var selected=GameSession.Selected;
            var data=GameSaveData.NewCareer();
            GameSession.Reattach(data);
            var background=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                yield return SceneManager.LoadSceneAsync("Garage");
                yield return null;
                foreach (var exit in new[]{MissionBend.Parking,MissionBend.Garden,Vector3.zero})
                {
                    var before=JsonUtility.ToJson(data);
                    var game=Object.FindAnyObjectByType<Robbery>();
                    object Read(string field)=>typeof(Robbery).GetField(field,Private).GetValue(game);
                    void Invoke(string method,params object[] args)=>typeof(Robbery).GetMethod(method,Private).Invoke(game,args);
                    void Press(Key key)
                    {
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                        InputSystem.Update();
                        Pad.Poll(keyboard,mouse,false);
                        Invoke("HandleInput",keyboard,mouse);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        InputSystem.Update();
                    }
                    ((JobTravel)Read("travel")).Release();
                    Press(Key.M);
                    Assert.AreEqual("Playing",Read("mode").ToString());
                    Invoke("SetMode",System.Enum.Parse(Read("mode").GetType(),"Brief"));
                    foreach(var digit in new[]{Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4})
                    {
                        Press(digit);
                        Assert.AreEqual("Brief",Read("mode").ToString());
                        Assert.AreEqual(GameSession.Job.MissionBend,GameSession.Selected);
                    }
                    Press(Key.Escape);
                    Assert.AreEqual("Playing",Read("mode").ToString());
                    Invoke("SetMode",System.Enum.Parse(Read("mode").GetType(),"Brief"));
                    Press(Key.Enter);
                    yield return Arrive("Prototype");
                    game=Object.FindAnyObjectByType<Robbery>();
                    Assert.IsNotNull(game.GetComponent<MissionBend>());
                    var shop=game.GetComponent<Store>();
                    Assert.True(shop.CityShop && shop.HasRegister && shop.Ready);
                    Assert.IsNotNull(shop.Cashier);
                    Assert.AreEqual(3,shop.Witnesses.Length);
                    Assert.That(shop.PotentialLoot,Is.InRange(900,1500));
                    Assert.IsNotNull(GameObject.Find("Back office camera"));
                    Assert.IsNotNull(GameObject.Find("Sales floor camera"));
                    var weapons=Object.FindAnyObjectByType<WeaponView>();
                    Assert.IsNotNull(weapons);
                    var player=game.GetComponentInParent<CharacterController>();
                    var run=game.GetComponent<MissionBend>();
                    Assert.That(run.Spawn,Is.EqualTo(MissionBend.Parking).Or.EqualTo(MissionBend.Garden));
                    Assert.Less(Vector3.Distance(run.CityPoint(player.transform.position),run.Spawn),.35f);
                    Assert.False(run.AtExit(run.Spawn));
                    Assert.True(run.AtExit(run.Spawn==MissionBend.Parking ? MissionBend.Garden : MissionBend.Parking));
                    Assert.AreEqual(run.Extraction==MissionBend.Parking,GameObject.Find("Parking Exit")!=null);
                    Assert.AreEqual(run.Extraction==MissionBend.Garden,GameObject.Find("Garden Exit")!=null);
                    ((JobTravel)Read("travel")).Release();
                    typeof(Robbery).GetField("hasFocus",Private).SetValue(game,true);
                    Assert.IsNull(Read("waypoint"));
                    Assert.IsNull(game.MapTarget,"Skipping tips leaves the compass free");
                    if (exit==MissionBend.Parking)
                    {
                        void Pointer(Vector2 point,MouseState state)
                        {
                            typeof(Robbery).GetField("menuPointer",Private).SetValue(game,point);
                            InputSystem.QueueStateEvent(mouse,state);
                            InputSystem.Update();
                            Pad.Poll(keyboard,mouse,false);
                            Invoke("HandleInput",keyboard,mouse);
                        }
                        Press(Key.Escape);
                        Press(Key.F1);
                        Assert.True(data.tutorialEnabled);
                        Assert.NotNull(game.MapTarget);
                        Press(Key.Escape);
                        Press(Key.M);
                        Assert.AreEqual("Map",Read("mode").ToString());
                        Assert.AreEqual(0,Time.timeScale);
                        Press(Key.Tab);
                        Assert.AreEqual("Map",Read("mode").ToString());
                        var left=new MouseState().WithButton(MouseButton.Left);
                        Pointer(Vector2.zero,new MouseState().WithButton(MouseButton.Right));
                        Pointer(Vector2.zero,new MouseState());
                        Assert.Null(game.MapTarget);
                        data.tutorialEnabled=false;
                        var bank=new Vector2(-490,66);
                        Pointer(bank,left);
                        Pointer(bank,new MouseState());
                        Assert.AreEqual(Robbery.Plan(MissionBend.BankEntrance),Read("waypoint"));
                        Pointer(Vector2.zero,new MouseState().WithButton(MouseButton.Right));
                        Pointer(Vector2.zero,new MouseState());
                        var parking=new Vector2(-490,45);
                        Pointer(parking,left);
                        Pointer(Vector2.zero,new MouseState());
                        Assert.IsNull(Read("waypoint"),"Release outside the pressed row must cancel.");
                        Pointer(parking,left);
                        Pointer(parking,new MouseState());
                        Assert.AreEqual(Robbery.Plan(run.Extraction),Read("waypoint"));
                        Press(Key.Escape);
                        Assert.AreEqual("Playing",Read("mode").ToString());
                        Assert.AreEqual(1,Time.timeScale);
                        Press(Key.M);
                        Assert.IsNotNull(Read("waypoint"));
                        Pointer(Vector2.zero,new MouseState().WithButton(MouseButton.Right));
                        Pointer(Vector2.zero,new MouseState());
                        Assert.IsNull(Read("waypoint"));
                        var custom=new Vector2(77,90);
                        Pointer(custom,left);
                        Pointer(custom,new MouseState());
                        Assert.AreEqual(new Vector2(100,100),Read("waypoint"));
                        Press(Key.M);
                        Assert.AreEqual("Playing",Read("mode").ToString());
                        Assert.IsTrue(weapons.Unarmed);
                        Press(Key.Digit1);
                        Assert.AreEqual(WeaponType.Knife,weapons.SelectedSlot);
                        yield return new WaitForSeconds(.6f);
                        Assert.True(weapons.Attack(false));
                        Press(Key.Digit2);
                        yield return new WaitForSeconds(.6f);
                        Assert.IsTrue(weapons.PistolInHand);
                        Assert.True(weapons.TryFire());
                        Assert.AreEqual(14,weapons.Ammo.Loaded);
                        yield return new WaitForSeconds(.5f);
                        Press(Key.R);
                        yield return new WaitForSeconds(1.6f);
                        Assert.AreEqual(15,weapons.Ammo.Loaded);
                        Assert.AreEqual(29,weapons.Ammo.Total);
                        Press(Key.Digit3);
                        Assert.True(weapons.Unarmed);
                        Press(Key.Tab);
                        Assert.AreEqual("Backpack",Read("mode").ToString());
                        Press(Key.M);
                        Assert.AreEqual("Backpack",Read("mode").ToString());
                        var pack=(Backpack)Read("bag");
                        int count=pack.Count;
                        var droppedId=pack.ItemAt(0).uuid;
                        Invoke("DropItem",0);
                        Assert.AreEqual(count-1,pack.Count);
                        Press(Key.Tab);
                        Assert.AreEqual("Playing",Read("mode").ToString());
                        var pickups=Object.FindObjectsByType<DroppedItem>();
                        int expectedLoose=0;
                        foreach(var site in game.GetComponents<Store>())if(site.looseCounter)expectedLoose++;
                        Assert.AreEqual(expectedLoose,System.Array.FindAll(pickups,x=>x.ShelfStock).Length);
                        var drop=System.Array.Find(pickups,x=>x.Content.uuid==droppedId);
                        Assert.IsNotNull(drop);
                        game.transform.LookAt(drop.transform);
                        game.Tick(.01f,true,false);
                        Assert.AreEqual(count,pack.Count);
                        Assert.IsTrue(weapons.Loadout.SwapBindings(1,2));
                        Assert.AreEqual(before,JsonUtility.ToJson(data));
                    }
                    if (exit==MissionBend.Garden)
                    {
                        Physics.SyncTransforms();
                        Assert.False(Physics.CheckCapsule(new Vector3(0,.4f,-4.8f),new Vector3(0,1.5f,-4.8f),.29f));
                        Assert.False(Physics.CapsuleCast(new Vector3(0,.4f,-7),new Vector3(0,1.5f,-7),
                            .29f,Vector3.forward,5),"Front sidewalk must connect to the sales floor.");
                        BoxCollider Part(string field)=>(BoxCollider)typeof(Store).GetField(field,Private).GetValue(shop);
                        var pack=(Backpack)Read("bag");
                        foreach (var target in new[]{("staffDoor",Store.OfficeTarget.PickDoor),("safeDoor",Store.OfficeTarget.PickSafe)})
                        {
                            var origin=Part(target.Item1).bounds.center-Vector3.forward;
                            var aim=new Ray(origin,Vector3.forward);
                            Assert.AreEqual(target.Item2,shop.UpdateOffice(aim,false,0,player));
                            Unlock(shop.Puzzle(target.Item2),pack);
                            Assert.AreEqual(target.Item2==Store.OfficeTarget.PickDoor ?
                                Store.OfficeTarget.CloseDoor : Store.OfficeTarget.CloseSafe,
                                shop.UpdateOffice(aim,true,0,player));
                            for (int step=0;step<12;step++) shop.UpdateOffice(aim,false,.05f,player);
                        }
                        var cash=Part("safeCash").bounds.center;
                        Assert.AreEqual(Store.OfficeTarget.Cash,shop.UpdateOffice(
                            new Ray(cash-Vector3.forward,Vector3.forward),false,0,player));
                        var advanceAlarm=typeof(Store).GetMethod("AdvanceAlarm",Private);
                        advanceAlarm.Invoke(shop,new object[]{9.9f});
                        Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                        advanceAlarm.Invoke(shop,new object[]{.2f});
                        Assert.AreEqual(Crime.Robbery,shop.Dispatch.Heat);
                        player.enabled=false;
                        player.transform.position=new Vector3(1.53f,.01f,1.66f);
                        player.enabled=true;
                        Physics.SyncTransforms();
                        game.transform.LookAt(Part("registerBody").bounds.center);
                        game.Tick(.3f,true,false);
                        Assert.True((bool)Read("opened"));
                        Physics.SyncTransforms();
                        game.transform.LookAt(Part("cashTray").bounds.center);
                        int initial=((Backpack)Read("bag")).Value;
                        for(int i=0;i<20;i++)
                        {
                            game.Tick(.03f,true,true);
                            game.Tick(.04f,false,true);
                            game.Tick(.02f,false,false);
                        }
                        Assert.AreEqual(initial,pack.Value,"Tapping cannot collect register cash");
                        game.Tick(.7f,false,true);
                        game.Tick(.01f,false,false);
                        game.Tick(.1f,false,true);
                        Assert.AreEqual(initial,pack.Value,"Release cancels an incomplete stack");
                        game.Tick(.7f,false,true);
                        Assert.AreEqual(initial+shop.CashAmount(false,false,0),pack.Value);

                        var district=game.GetComponent<MissionBend>();
                        Store Enter(Vector2 plan)
                        {
                            var city=MissionBend.Offset+new Vector3(plan.x,.02f,-plan.y);
                            player.enabled=false;
                            player.transform.position=district.WorldPoint(city);
                            player.enabled=true;
                            var heading=district.Heading((float)Read("yaw"));
                            Press(Key.Digit3);
                            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(heading,district.Heading((float)Read("yaw")))),.01f);
                            Assert.Less(Vector2.Distance(plan,Robbery.Plan(district.CityPoint(player.transform.position))),.05f);
                            Assert.AreSame(district.Active,Read("store"));
                            return district.Active;
                        }
                        void CheckEntrance()
                        {
                            Assert.False(Physics.CapsuleCast(new Vector3(0,.4f,-6.6f),new Vector3(0,1.5f,-6.6f),
                                .29f,Vector3.forward,3.3f),"The sidewalk must lead into the sales floor.");
                            Assert.False((bool)Read("opened"));
                            Assert.AreEqual(0,(int)Read("taken"));
                        }
                        var market=Enter(new Vector2(164.5f,47));
                        CheckEntrance();
                        Assert.True(market.Market && !market.Royale && market.HasRegister);
                        Assert.AreEqual(4,market.Witnesses.Length);
                        int AisleStock(Store site)
                        {
                            int count=0;
                            foreach(var rack in site.stock)
                                if(rack.Key.name=="Shelves")count+=rack.Value.Grid.UnitsOf("cigarettes");
                            return count;
                        }
                        Assert.GreaterOrEqual(AisleStock(shop),1);
                        Assert.GreaterOrEqual(AisleStock(market),2);
                        int units=0;
                        foreach(var rack in market.stock.Values)
                            for(int i=0;i<rack.Grid.Count;i++)units+=rack.Grid.ItemAt(i).Quantity;
                        Assert.That(units,Is.InRange(2,18),"The loose checkout draw is separate from the 18 container draws");
                        Assert.That(market.PotentialLoot,Is.InRange(1800,2600));
                        Assert.AreSame(shop.Dispatch,market.Dispatch);
                        Assert.AreEqual(Crime.Robbery,market.Dispatch.Heat);
                        typeof(Store).GetMethod("TriggerAlarm",Private).Invoke(market,new object[]{Vector3.zero});
                        var royale=Enter(new Vector2(121,64));
                        MeasureStock(shop,"Corner");
                        MeasureStock(market,"Market");
                        MeasureStock(royale,"Royale");
                        CheckEntrance();
                        Assert.True(royale.Royale && royale.HasRegister && royale.Security.Ready);
                        Assert.AreEqual(5,royale.Witnesses.Length);
                        Assert.IsTrue(System.Linq.Enumerable.Any(royale.stock.Values,r=>r.Title=="DROP-OFF"));
                        var ray=new Ray(new Vector3(2.48f,1.9f,-2.6f),Vector3.down);
                        Assert.AreEqual(Store.OfficeTarget.Glass,royale.UpdateOffice(ray,false,0,player,dangerPressed:true));
                        Assert.AreEqual(Store.OfficeTarget.Jewelry,royale.UpdateOffice(ray,false,0,player));
                        var tray=royale.TargetTray;
                        Assert.True(tray.Take(pack));
                        Assert.AreEqual(Crime.Robbery,royale.Dispatch.Heat);
                        Assert.AreSame(shop.Dispatch,market.Dispatch);
                        Assert.AreEqual(Crime.Robbery,market.Dispatch.Heat);
                        district.TickOtherAlarms(10.1f);
                        Assert.AreSame(market,Enter(new Vector2(164.5f,47)));
                        Assert.AreEqual(Crime.Robbery,market.Dispatch.Heat);
                        Assert.AreSame(royale,Enter(new Vector2(121,64)));
                        Assert.IsNull(tray.Next);
                        Assert.AreSame(shop,Enter(new Vector2(46,78)));
                        Assert.True((bool)Read("opened"));
                        Assert.AreEqual(1,(int)Read("taken"));
                        Assert.AreEqual(GameSession.Job.MissionBend,GameSession.Selected);
                        Assert.AreSame(royale,Enter(new Vector2(121,64)));
                        Assert.AreEqual(before,JsonUtility.ToJson(data));
                    }
                    if (exit==Vector3.zero)
                    {
                        Press(Key.Escape);
                        Press(Key.DownArrow);
                        Press(Key.Enter);
                        Assert.IsTrue((bool)Read("journal"));
                        Assert.AreEqual(0,Time.timeScale);
                        Press(Key.Escape);
                        for(int i=0;i<3;i++) Press(Key.DownArrow);
                        Press(Key.Enter);
                        Assert.IsTrue((bool)Read("confirmingLeave"));
                        Press(Key.Enter);
                    }
                    else
                    {
                        if (exit==MissionBend.Parking)
                            typeof(Store).GetMethod("SoundAlarm",Private).Invoke(shop,new object[]{Vector3.zero});
                        player.enabled=false;
                        player.transform.position=run.WorldPoint(run.Extraction)+Vector3.up*.13f;
                        player.enabled=true;
                        Physics.SyncTransforms();
                        Assert.AreNotEqual(Crime.None,shop.Dispatch.Heat);
                        Invoke("LateUpdate");
                        Assert.AreEqual("Playing",Read("mode").ToString());
                        Assert.AreEqual(before,JsonUtility.ToJson(data));
                        var active=game.GetComponent<MissionBend>().Active;
                        for(int i=0;i<800 && shop.Dispatch.Heat!=Crime.None;i++)
                        {
                            Physics.SyncTransforms();
                            active.ObserveWeapon(WeaponType.Fists,game.transform.position,.05f);
                        }
                        Assert.AreEqual(Crime.None,shop.Dispatch.Heat);
                        Invoke("LateUpdate");
                        Assert.AreEqual("Results",Read("mode").ToString());
                        Assert.AreSame(Read("bag"),data.inventory.pack);
                        if (exit==MissionBend.Garden) Assert.Greater((int)typeof(Robbery).GetProperty("JobHaul",Private).GetValue(game),0);
                        Press(Key.Enter);
                    }
                    yield return Arrive("Garage");
                    Assert.AreSame(data,GameSession.Current);
                    if (exit==Vector3.zero)
                    {
                        Assert.Zero(data.inventory.pack.Count);
                        Assert.IsNull(data.equippedMagazine);
                        Assert.AreEqual(1,data.progress.abandons);
                        Assert.AreEqual(2,data.progress.escapes);
                        Assert.AreEqual(4,data.inventory.stash.UnitsOf(ItemDefinition.Ibuprofen));
                        Assert.AreEqual(1,data.inventory.stash.UnitsOf(ItemDefinition.Adrenaline));
                    }
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
#endif
                GameSession.Selected=selected;
                GameSession.Reattach(previous);
                Time.timeScale=1;
            }
        }

        static IEnumerator Arrive(string scene)
        {
            double end=Time.realtimeSinceStartupAsDouble+15;
            while (SceneManager.GetActiveScene().name!=scene && Time.realtimeSinceStartupAsDouble<end)
                yield return null;
            Assert.AreEqual(scene,SceneManager.GetActiveScene().name);
            yield return null;
        }
    }
}
