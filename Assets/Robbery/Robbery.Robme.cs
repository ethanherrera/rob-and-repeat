using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Rect BuyArea = new(320,196,316,72);
        static readonly Rect LeaveComputer = new(504,-394,196,54);
        Texture2D robmePage, tiePage;
        int product,bagChoice;
        BagSpec SelectedBag => BagCatalog.All[bagChoice];
        static Rect BagTab(int index) => new(-634+index*100,188,93,92);
        Texture2D pickPage;
        bool shoppingTools => product!=0;
        bool shoppingPicks => product==2;
        bool shoppingAmmo => product is 3 or 4;
        bool shoppingMeds => product==5;
        bool shotChoice;
        bool shoppingMagazine => product==4;
        static readonly string[] ProductNames={"Bags","Zip ties","Lockpicks","Bullets","Magazine","Meds","Cutters"};
        static readonly string[] ProductIds={ItemDefinition.Duffle,ItemDefinition.ZipTie,ItemDefinition.Lockpick,ItemDefinition.Bullet,ItemDefinition.Magazine};
        static Rect ProductTab(int index) => new(-411+index*132,-307,127,54);
        float deliveredUntil;
        string ProductId=>product==0 ? SelectedBag.id : shoppingMeds ? GarageInventory.MedicineId(shotChoice) :
            product==6 ? ItemDefinition.Cutters : ProductIds[product];
        SupplyRequest Trade=>Barter.For(ProductId);
        SupplyRequest quoted;
        Backpack quotedStash;
        int[] owned;
        string tradeError;
        void ResetOffer()
        {
            quoted=null;
            quotedStash=null;
            pressedButton=null;
            deliveredUntil=0;
        }

        void UpdateRobme(Keyboard key, Mouse mouse)
        {
            var button = mouse.leftButton;
            bool Click(Rect area)
            {
                if (!area.Contains(menuPointer)) return false;
                if (button.wasPressedThisFrame) pressedButton = area;
                return button.wasReleasedThisFrame && pressedButton == area;
            }
            if(fence?.Confirming==true)
            {
                if((key.escapeKey.wasPressedThisFrame || Pad.Back)) fence.Confirming=false;
                else UpdateFence(key,Click);
                return;
            }
            if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || Click(LeaveComputer))
            {
                ResumeGarage();
                return;
            }
            var current=browsingGuide ? GuideTab : browsingPeptides ? PeptideTab : fence!=null ? FenceTab : ShopTab;
            var next=Pad.Stab?(current==ShopTab?GuideTab:current==GuideTab?PeptideTab:current==PeptideTab?FenceTab:ShopTab):
                key.tabKey.wasPressedThisFrame || Pad.Fire
                ? (current==ShopTab ? FenceTab : current==FenceTab ? PeptideTab : current==PeptideTab ? GuideTab : ShopTab)
                : Click(ShopTab) ? ShopTab : Click(FenceTab) ? FenceTab : Click(PeptideTab) ? PeptideTab : Click(GuideTab) ? GuideTab : current;
            if (next!=current)
            {
                browsingGuide=next==GuideTab;
                OpenGuide(false);
                browsingPeptides=next==PeptideTab;
                fence=next==FenceTab ? new FenceMarket(career) : null;
                fenceReceipt=null;
                fenceCell=0;
                ResetOffer();
                pressedButton=null;
                if (menuClick) menuClick.Play();
                return;
            }
            if (browsingGuide) { UpdateGuide(key,mouse); return; }
            if (browsingPeptides) { BrowsePeptides(key,Click); return; }
            if (fence!=null) { UpdateFence(key,Click); return; }
            int category=Pad.Tab!=0?Pad.Tab:Pad.StickY;
            for (int i=0;i<ProductNames.Length;i++)
                if (category!=0 && i==(product+category+ProductNames.Length)%ProductNames.Length || key[(Key)((int)UnityEngine.InputSystem.Key.Digit1+i)].wasPressedThisFrame || Click(ProductTab(i)))
                {
                    product=i;
                    ResetOffer();
                    return;
                }
            if (shoppingMeds)
            {
                if ((key.leftArrowKey.wasPressedThisFrame || Pad.X<0) || (key.rightArrowKey.wasPressedThisFrame || Pad.X>0) ||
                    Click(BagTab(shotChoice ? 0 : 1)))
                {
                    shotChoice=!shotChoice;
                    ResetOffer();
                    pressedButton=null;
                    return;
                }
            }
            if (product==0)
            {
                int direction=(key.leftArrowKey.wasPressedThisFrame || Pad.X<0) ? -1 : (key.rightArrowKey.wasPressedThisFrame || Pad.X>0) ? 1 : 0;
                if (direction!=0)
                {
                    bagChoice=(bagChoice+direction+BagCatalog.All.Length)%BagCatalog.All.Length;
                    ResetOffer();
                    return;
                }
                for (int i=0;i<BagCatalog.All.Length;i++)
                    if (Click(BagTab(i))) { bagChoice=i; ResetOffer(); pressedButton=null; return; }
            }
            if (!Click(BuyArea) && !Enter(key)) return;
            pressedButton = null;
            var inventory=career.inventory;
            var trade=Trade;
            int before=inventory.stash.Value;
            bool success=trade!=null ? trade.Exchange(career)==null :
                shoppingMeds ? inventory.BuyMedicine(shotChoice) :
                product==3 ? inventory.BuyBullets() : product==0 && inventory.BuyBag(SelectedBag);
            quoted=null;
            if(!success) { deliveredUntil=0; PlayItem(Cue.TradeDenied); return; }
            if(trade==null)
            {
                career.progress.spent+=before-inventory.stash.Value;
                career.progress.statistics.Record("buy."+ProductId,before-inventory.stash.Value);
                career.progress.AppraiseCareer(career);
            }
            PlayItem(trade!=null ? Cue.TradeComplete : ItemSounds.Resolve(ProductId,ItemAction.Collect));
            deliveredUntil = Time.unscaledTime + ToastDuration;
        }

        void DrawBagPage()
        {
            var spec=SelectedBag;
            var cream=new Color32(255,236,197,255);
            var sand=new Color32(224,202,159,255);
            Panel(-466,-391,925,48,new Color32(8,18,17,255),4);
            Text(-438,-391,830,48,"www.robme.shop / gear / bags",18,Muted,Left);
            Panel(-720,-219,1440,551,cream);
            Panel(-634,-176,598,350,sand,12);
            GUI.DrawTexture(new Rect(-600,-173,530,338),spec.Art,ScaleMode.ScaleToFit);
            for (int i=0;i<BagCatalog.All.Length;i++)
            {
                var r=BagTab(i);
                Panel(r.x,r.y,r.width,r.height,i==bagChoice ? Dark : r.Contains(menuPointer)?Yellow:sand,7);
                GUI.DrawTexture(new Rect(r.x+5,r.y+4,r.width-10,r.height-8),BagCatalog.All[i].Art,ScaleMode.ScaleToFit);
            }
            if(Pad.Active)
            {
                controls.Key(-435,300,"← / →",true);
                Text(-387,282,175,35,"Choose a bag",18,Dark,Left);
            }
            else Text(-634,282,598,35,"Choose a bag     /     Left and right arrows",18,Dark,TextAnchor.MiddleCenter);
            Text(36,-165,600,40,spec.jewelry?"J E W E L R Y    /    R O B M E":"C A S H    /    R O B M E",17,new Color32(144,30,17,255),Left,heavy);
            Text(36,-130,615,95,spec.title.ToUpperInvariant(),64,Dark,Left,headline);
            if(Trade!=null) return;
            Text(36,-28,605,96,Pad.Active?(spec.jewelry?"Stores jewelry. Open it through item actions.":"Stores cash. Withdraw bundles through item actions."):spec.jewelry ? "Stores jewelry only. Each piece keeps its value.\nPress E to open the bag and choose a piece." :
                "Stores cash only. Bundles fill this bag automatically.\nHold E in your inventory to withdraw a bundle.",23,Dark,Left);
            Panel(36,88,600,2,sand);
            Text(36,99,600,48,(spec.jewelry ? spec.capacity+" PIECES" : Money(spec.capacity)+" CAPACITY")+"      "+spec.width+" × "+spec.height+" CELLS",23,Dark,Left,heavy);
        }

        void DrawMedicinePage()
        {
            var sand=new Color32(224,202,159,255);
            Panel(-466,-391,925,48,new Color32(8,18,17,255),4);
            Text(-438,-391,830,48,"www.robme.shop / meds",18,Muted,Left);
            Panel(-720,-219,1440,551,new Color32(255,236,197,255));
            Panel(-634,-176,598,350,sand,12);
            GUI.DrawTexture(new Rect(-600,-170,530,338),MedicineArt(shotChoice),ScaleMode.ScaleToFit);
            for (int i=0;i<2;i++)
            {
                var r=BagTab(i);
                Panel(r.x,r.y,r.width,r.height,(i==1)==shotChoice ? Yellow : sand,7);
                GUI.DrawTexture(r,MedicineArt(i==1),ScaleMode.ScaleToFit);
            }
            Text(36,-165,600,42,"ReVita",28,new Color32(12,108,95,255),Left,heavy);
            Text(36,-130,615,95,shotChoice ? "ADRENALINE SHOT" : "IBUPROFEN",64,Dark,Left,headline);
            Text(36,-28,605,96,shotChoice ? "Sprint 25% faster without using stamina.\nCosts 10% of maximum health and can be lethal." :
                "Restore half your maximum health.",23,Dark,Left);
            Panel(36,88,600,2,sand);
            Text(36,99,600,48,Pad.Active?"Hold Use in item actions":"Hold F to use in your inventory",23,Dark,Left,heavy);
        }

        void DrawAmmoPage()
        {
            var cream=new Color32(255,236,197,255);
            Panel(-466,-391,925,48,new Color32(8,18,17,255),4);
            Text(-438,-391,830,48,"www.robme.shop / gear / "+(shoppingMagazine?"magazine":"bullets"),18,Muted,Left);
            Panel(-720,-219,1440,551,cream);
            Panel(-634,-176,598,467,new Color32(224,202,159,255),12);
            for (int i=0;i<3 && !shoppingMagazine;i++)
                InteractionUI.AmmoArt(new Rect(-651+i*140,-96,350,350),false,1);
            if (shoppingMagazine) InteractionUI.AmmoArt(new Rect(-573,-157,475,475),true,0);
            Text(-606,240,520,50,shoppingMagazine?"R-19   /   EMPTY":"R-19   /   10 ROUNDS",18,Dark,Left,heavy);
            Text(36,-165,600,40,"P I S T O L    /    R - 1 9",17,new Color32(144,30,17,255),Left,heavy);
            Text(36,-130,615,95,shoppingMagazine?"PISTOL MAGAZINE":"PISTOL BULLETS",68,Dark,Left,headline);
            if(shoppingMagazine) return;
            Text(36,-28,605,96,
                Pad.Active?"Place these rounds on a magazine to load it.":"Drag these 10 loose rounds onto a magazine\nto load it.",25,Dark,Left);
            Panel(36,88,600,2,new Color32(202,180,142,255));
            Text(36,99,600,48,"10 PER STACK      •      1 × 1",23,Dark,Left,heavy);
        }

        sealed class ComputerActivity : IFullscreenActivity
        {
            public void Draw(Robbery game,float halfW,float halfH)
            {
                game.DrawRobme(halfW,halfH);
                game.DrawMenuPointer();
            }
        }

        void DrawRobme(float halfW,float halfH)
        {
            if (!robmePage) robmePage = Resources.Load<Texture2D>("JobUI/RobmeShop");
            Panel(-halfW,-halfH,halfW*2,halfH*2,Dark);
            if (!tiePage) tiePage=Resources.Load<Texture2D>("JobUI/RobmeZipTie");
            if (!pickPage) pickPage=Resources.Load<Texture2D>("JobUI/RobmeLockpick");
            GUI.DrawTexture(new Rect(-720,-405,1440,810),shoppingPicks ? pickPage : shoppingTools ? tiePage : robmePage);
            if (browsingGuide) { DrawGuide(); DrawBrowser(); return; }
            if (browsingPeptides) { DrawPeptides(); DrawBrowser(); return; }
            if (fence!=null) { DrawFence(); DrawBrowser(); return; }
            if (shoppingMeds) DrawMedicinePage();
            if (shoppingAmmo) DrawAmmoPage();
            if (product==0) DrawBagPage();
            if(product is 1 or 2 or 6)
            {
                Panel(-466,-391,925,48,new Color32(8,18,17,255),4);
                Text(-438,-391,830,48,"www.robme.shop / gear / "+ProductNames[product].ToLowerInvariant(),18,Muted,Left);
                Panel(-720,-219,1440,551,new Color32(255,236,197,255));
                Panel(-634,-176,598,456,new Color32(224,202,159,255),12);
                GUI.DrawTexture(new Rect(-578,-154,486,386),product==6 ? Barter.Art : shoppingPicks ? picksIcon : bundleIcon,ScaleMode.ScaleToFit);
                Text(36,-165,600,40,"T O O L S    /    R O B M E",17,new Color32(144,30,17,255),Left,heavy);
                Text(36,-130,615,95,Trade.reward.ToUpperInvariant(),64,Dark,Left,headline);
            }
            DrawBrowser();
            // Cover the baked-in tagline behind the extended product row.
            Panel(-421,-308,966,56,new Color32(198,61,0,255));
            for (int i=0;i<ProductNames.Length;i++)
            {
                var tab=ProductTab(i);
                if(i==0)tab=DrawTabPrompt(tab,"LB",left:true);
                else if(i==ProductNames.Length-1)tab=DrawTabPrompt(tab,"RB",left:false);
                controls.Button(tab,Pad.Active?null:(i+1).ToString(),ProductNames[i],product==i ? Yellow : Slate,
                    tab.Contains(menuPointer),light:product==i,center:true);
            }
            var inventory = career.inventory;
            Text(517,-329,123,100,Money(inventory.stash.Value),30,Paper,Right,headline);
            Text(423,-165,213,40,inventory.stash.UnitsOf(ProductId)+" in stash",22,Dark,Right,heavy);
            if(Trade is SupplyRequest trade)
            {
                DrawTrade(trade,inventory);
                return;
            }
            int price = shoppingMeds ? GarageInventory.MedicinePrice(shotChoice) : shoppingAmmo ? GarageInventory.BulletPrice : SelectedBag.price;
            var status = shoppingMeds ? inventory.QuoteMedicine(shotChoice) : shoppingAmmo ? inventory.QuoteBullets() : inventory.QuoteBag(SelectedBag,out _);
            bool available = status == GarageInventory.PurchaseStatus.Ready;

            Text(36,196,264,72,Money(price),58,Dark,Left,headline);
            controls.Button(BuyArea,available ? "ENTER" : null,"Buy now",
                available ? Yellow : new Color32(69,77,77,255),
                BuyArea.Contains(menuPointer),true,false,true,available);
            string hint = status switch
            {
                GarageInventory.PurchaseStatus.InsufficientCash => "You need "+Money(price-inventory.stash.Value)+" more in your stash.",
                GarageInventory.PurchaseStatus.NoSpace => shoppingMeds || shoppingAmmo ? "Make room in your stash." : "Make room for a "+SelectedBag.width+" × "+SelectedBag.height+" bag in your stash.",
                _ => shoppingTools ? "Stacks up to 10 per slot. Delivered to your stash." : "Pay with stash cash. Delivery to your stash is instant."
            };
            Text(36,273,600,42,hint,20,available ? Dark : new Color32(164,54,39,255),Left);
            if (Time.unscaledTime < deliveredUntil)
            {
                Panel(36,155,600,36,new Color32(210,235,211,255),5);
                Text(48,155,570,36,shoppingMeds ? (shotChoice ? "Adrenaline shot added to stash" : "Ibuprofen added to stash") : shoppingAmmo ? "10 bullets added to stash" : SelectedBag.title+" added to stash",19,Dark,Left,heavy);
            }
        }

        void DrawTrade(SupplyRequest trade,GarageInventory inventory)
        {
            if(quoted!=trade || quotedStash!=inventory.stash)
            {
                quoted=trade;
                quotedStash=inventory.stash;
                owned=new int[trade.costs.Length];
                tradeError=trade.Quote(career,owned,out _);
            }
            var green=new Color32(12,103,79,255);
            var red=new Color32(155,45,28,255);
            string info=product switch {
                0 => (SelectedBag.jewelry ? SelectedBag.capacity+" jewelry pieces" : Money(SelectedBag.capacity)+" capacity")+
                    "     /     "+SelectedBag.width+" × "+SelectedBag.height+" cells",
                1 => "Restrain surrendered people. Stacks up to 10.",
                2 => "Pick standard locks. Stacks up to 10.",
                4 => "Delivered empty. Load up to 15 pistol rounds.",
                _ => "The first cut consumes one kit, even on a wrong wire."
            };
            Text(36,-40,610,38,info,22,Dark,Left);
            Text(36,6,600,32,"REQUIRED FROM STASH",17,Dark,Left,heavy);
            for(int i=0;i<trade.costs.Length;i++)
            {
                var cost=trade.costs[i];
                var goods=Merchandise.Find(cost.id);
                float x=36+i*204;
                bool enough=owned[i]>=cost.count;
                Panel(x,45,192,105,new Color32(235,214,174,255),7);
                GUI.DrawTexture(new Rect(x+8,50,65,54),goods?.Icon??Jewelry.Icon(cost.id),ScaleMode.ScaleToFit);
                Text(x+76,50,108,54,owned[i]+" / "+cost.count,26,enough?green:red,TextAnchor.MiddleCenter,heavy);
                Text(x+2,104,188,38,goods?.name??Jewelry.Name(cost.id),19,Dark,TextAnchor.MiddleCenter,heavy);
            }
            bool ready=tradeError==null;
            Text(36,196,265,72,"BARTER",45,Dark,Left,headline);
            controls.Button(BuyArea,ready?"ENTER":null,"Trade",ready?Yellow:Slate,BuyArea.Contains(menuPointer),light:ready,center:true,enabled:ready);
            if(Time.unscaledTime<deliveredUntil)
                Text(36,273,605,42,trade.reward+" added to stash",20,green,Left,heavy);
            else Text(36,273,605,42,tradeError??"Trade from your stash.",20,ready?green:red,Left);
        }
    }
}
