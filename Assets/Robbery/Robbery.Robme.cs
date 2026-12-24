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
        bool ProLocked=>product==0 && SelectedBag.id=="duffle_pro" && !career.progress.Done(Objective.Office);
        bool shoppingTools => product!=0;
        bool shoppingPicks => product==2;
        bool shoppingAmmo => product is 3 or 4;
        bool shoppingMeds => product==5;
        bool shotChoice;
        bool shoppingMagazine => product==4;
        static readonly string[] ProductNames={"Bags","Zip tie","Lockpick","Bullets","Magazine","Meds","Cutters"};
        static readonly string[] ProductIds={ItemDefinition.Duffle,ItemDefinition.ZipTie,ItemDefinition.Lockpick,ItemDefinition.Bullet,ItemDefinition.Magazine};
        static Rect ProductTab(int index) => new(-411+index*132,-307,127,54);
        float deliveredUntil;
        bool mixed;
        bool RollSelected=>product==0 && SelectedBag.id==Barter.Roll.Product;
        Barter Trade=>product==6 ? Barter.Cutters : RollSelected && mixed ? Barter.Roll : null;
        static readonly Rect PaymentToggle=new(36,78,600,56);
        Barter quoted;
        Backpack quotedStash;
        int owned;
        GarageInventory.PurchaseStatus tradeStatus;
        void ResetOffer()
        {
            mixed=false;
            quoted=null;
            quotedStash=null;
            pressedButton=null;
            deliveredUntil=0;
        }

        void UpdateRobme(Keyboard key, Mouse mouse)
        {
            if(journal) { UpdateJournal(key,mouse);return; }
            var button = mouse.leftButton;
            bool Click(Rect area)
            {
                if (!area.Contains(menuPointer)) return false;
                if (button.wasPressedThisFrame) pressedButton = area;
                return button.wasReleasedThisFrame && pressedButton == area;
            }
            if(fence?.Confirming==true)
            {
                if(key.escapeKey.wasPressedThisFrame) fence.Confirming=false;
                else UpdateFence(key,Click);
                return;
            }
            if (key.escapeKey.wasPressedThisFrame || Click(LeaveComputer))
            {
                ResumeGarage();
                return;
            }
            if(Click(CareerTab)) { OpenJournal(Journal.Career);return; }
            var current=browsingGuide ? GuideTab : browsingPeptides ? PeptideTab : fence!=null ? FenceTab : ShopTab;
            var next=key.tabKey.wasPressedThisFrame
                ? (current==ShopTab ? FenceTab : current==FenceTab ? PeptideTab : current==PeptideTab ? GuideTab : ShopTab)
                : Click(ShopTab) ? ShopTab : Click(FenceTab) ? FenceTab : Click(PeptideTab) ? PeptideTab : Click(GuideTab) ? GuideTab : current;
            if (next!=current)
            {
                browsingGuide=next==GuideTab;
                OpenGuide(false);
                browsingPeptides=next==PeptideTab;
                fence=next==FenceTab ? new FenceMarket(career) : null;
                fenceReceipt=null;
                ResetOffer();
                pressedButton=null;
                if (menuClick) menuClick.Play();
                return;
            }
            if (browsingGuide) { UpdateGuide(key,mouse); return; }
            if (browsingPeptides) { BrowsePeptides(key,Click); return; }
            if (fence!=null) { UpdateFence(key,Click); return; }
            for (int i=0;i<ProductNames.Length;i++)
                if (key[(Key)((int)UnityEngine.InputSystem.Key.Digit1+i)].wasPressedThisFrame || Click(ProductTab(i)))
                {
                    product=i;
                    ResetOffer();
                    return;
                }
            if (shoppingMeds)
            {
                if (key.leftArrowKey.wasPressedThisFrame || key.rightArrowKey.wasPressedThisFrame ||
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
                int direction=key.leftArrowKey.wasPressedThisFrame ? -1 : key.rightArrowKey.wasPressedThisFrame ? 1 : 0;
                if (direction!=0)
                {
                    bagChoice=(bagChoice+direction+BagCatalog.All.Length)%BagCatalog.All.Length;
                    ResetOffer();
                    return;
                }
                for (int i=0;i<BagCatalog.All.Length;i++)
                    if (Click(BagTab(i))) { bagChoice=i; ResetOffer(); pressedButton=null; return; }
            }
            if (RollSelected && (key.spaceKey.wasPressedThisFrame || Click(PaymentToggle)))
            {
                mixed=!mixed;
                deliveredUntil=0;
                pressedButton=null;
                return;
            }
            if (!Click(BuyArea) && !key.enterKey.wasPressedThisFrame && !key.numpadEnterKey.wasPressedThisFrame) return;
            pressedButton = null;
            if (ProLocked) { PlayItem(Cue.TradeDenied); return; }
            int beforePurchase=career.inventory.stash.Value;
            if (!(Trade!=null ? Trade.Buy(career.inventory) : shoppingMeds ? career.inventory.BuyMedicine(shotChoice) : shoppingAmmo ? career.inventory.BuyAmmo(shoppingMagazine) : shoppingPicks ? career.inventory.BuyLockpick() : shoppingTools ? career.inventory.BuyZipTie() : career.inventory.BuyBag(SelectedBag))) { PlayItem(Cue.TradeDenied); return; }
            career.progress.spent+=beforePurchase-career.inventory.stash.Value;
            career.progress.AppraiseCareer(career);
            quoted=null;
            var definition = Trade!=null ? Trade.Product : shoppingMeds ? GarageInventory.MedicineId(shotChoice) : product==0 ? SelectedBag.id : ProductIds[product];
            PlayItem(Trade!=null ? Cue.TradeComplete : ItemSounds.Resolve(definition, ItemAction.Collect));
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
            Text(-634,282,598,35,"Choose a bag     /     Left and right arrows",18,Dark,TextAnchor.MiddleCenter);
            Text(36,-165,600,40,spec.jewelry?"J E W E L R Y    /    R O B M E":"C A S H    /    R O B M E",17,new Color32(144,30,17,255),Left,heavy);
            Text(36,-130,615,95,spec.title.ToUpperInvariant(),64,Dark,Left,headline);
            if(!RollSelected) Text(36,-28,605,96,spec.jewelry ? "Stores jewelry only. Each piece keeps its value.\nPress E to open the bag and choose a piece." :
                "Stores cash only. Bundles fill this bag automatically.\nHold E in your inventory to withdraw a bundle.",23,Dark,Left);
            if(RollSelected)
            {
                Text(36,-28,600,96,spec.capacity+" pieces     "+spec.width+" × "+spec.height+" cells",22,Dark,Left,heavy);
                controls.Button(PaymentToggle,"SPACE",mixed?"Switch to cash   "+Money(spec.price):"Use ruby earrings + "+Money(Barter.Roll.Cash),Slate,PaymentToggle.Contains(menuPointer),center:true);
                return;
            }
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
            Text(36,99,600,48,"Hold F to use in your inventory",23,Dark,Left,heavy);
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
            Text(36,-28,605,96,shoppingMagazine ? "Holds 15 pistol rounds. Sold empty.\nDrag bullets onto it to load." :
                "Drag these 10 loose rounds onto a magazine\nto load it.",25,Dark,Left);
            Panel(36,88,600,2,new Color32(202,180,142,255));
            Text(36,99,600,48,shoppingMagazine?"0 / 15 EMPTY      •      1 × 1":"10 PER STACK      •      1 × 1",23,Dark,Left,heavy);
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
            if(journal) { DrawJournal();return; }
            if (!tiePage) tiePage=Resources.Load<Texture2D>("JobUI/RobmeZipTie");
            if (!pickPage) pickPage=Resources.Load<Texture2D>("JobUI/RobmeLockpick");
            GUI.DrawTexture(new Rect(-720,-405,1440,810),shoppingPicks ? pickPage : shoppingTools ? tiePage : robmePage);
            if (browsingGuide) { DrawGuide(); DrawBrowser(); return; }
            if (browsingPeptides) { DrawPeptides(); DrawBrowser(); return; }
            if (fence!=null) { DrawFence(); DrawBrowser(); return; }
            if (shoppingMeds) DrawMedicinePage();
            if (shoppingAmmo) DrawAmmoPage();
            if (product==0) DrawBagPage();
            if (product==6)
            {
                Panel(-466,-391,925,48,new Color32(8,18,17,255),4);
                Text(-438,-391,830,48,"www.robme.shop / gear / cutters",18,Muted,Left);
                Panel(-720,-219,1440,551,new Color32(255,236,197,255));
                Panel(-634,-176,598,456,new Color32(224,202,159,255),12);
                GUI.DrawTexture(new Rect(-606,-158,542,420),Barter.Art,ScaleMode.ScaleToFit);
                Text(36,-165,600,40,"B A N K    /    R O B M E",17,Dark,Left,heavy);
                Text(36,-130,615,95,"RESERVE CUTTERS",62,Dark,Left,headline);
                Text(36,-28,600,96,"Pack these for the bank vault. Your first cut uses\nthe kit for the whole relay, even on a wrong wire.",23,Dark,Left);
                Text(36,88,600,46,"Find diamond rings at Royale Jewelry.",22,Dark,Left,heavy);
            }
            DrawBrowser();
            // Cover the baked-in tagline behind the extended product row.
            Panel(-421,-308,966,56,new Color32(198,61,0,255));
            for (int i=0;i<ProductNames.Length;i++)
            {
                var tab=ProductTab(i);
                controls.Button(tab,(i+1).ToString(),ProductNames[i],product==i ? Yellow : Slate,
                    tab.Contains(menuPointer),light:product==i,center:true);
            }
            var inventory = career.inventory;
            Text(517,-329,123,100,Money(inventory.stash.Value),30,Paper,Right,headline);
            if(Trade is Barter trade)
            {
                if(quoted!=trade || quotedStash!=inventory.stash)
                {
                    quoted=trade;
                    quotedStash=inventory.stash;
                    tradeStatus=trade.Quote(inventory,out owned,out _);
                }
                bool ready=tradeStatus==GarageInventory.PurchaseStatus.Ready;
                Panel(36,200,60,60,Dark,8);
                GUI.DrawTexture(new Rect(40,204,52,52),Jewelry.Icon(trade.Payment),ScaleMode.ScaleToFit);
                Text(108,192,209,40,(trade.Cash>0?Money(trade.Cash)+" + ":"")+Jewelry.Name(trade.Payment),trade.Cash>0?19:22,Dark,Left,heavy);
                Text(108,229,209,36,owned+" / 1 in stash",18,Dark,Left);
                controls.Button(BuyArea,ready?"ENTER":null,"Trade",ready?Yellow:Slate,BuyArea.Contains(menuPointer),light:ready,center:true,enabled:ready);
                string note=tradeStatus switch {
                    GarageInventory.PurchaseStatus.MissingItem=>"Missing from stash: "+Jewelry.Name(trade.Payment),
                    GarageInventory.PurchaseStatus.InsufficientCash=>"You need "+Money(trade.Cash-inventory.stash.Value)+" more in your stash.",
                    GarageInventory.PurchaseStatus.NoSpace=>"Make room in your stash.",
                    _=>"Trade from your stash."
                };
                Text(36,273,600,42,note,20,ready?Dark:new Color32(164,54,39,255),Left);
                if(Time.unscaledTime<deliveredUntil) Text(36,145,600,44,trade.Title+" added to stash",20,Dark,Left,heavy);
                return;
            }
            int price = shoppingMeds ? GarageInventory.MedicinePrice(shotChoice) : shoppingMagazine ? GarageInventory.MagazinePrice : shoppingAmmo ? GarageInventory.BulletPrice : shoppingTools ? GarageInventory.ToolPrice : inventory.Price(SelectedBag);
            var status = shoppingMeds ? inventory.QuoteMedicine(shotChoice) : shoppingAmmo ? inventory.QuoteAmmo(shoppingMagazine) : shoppingTools ? inventory.QuoteTool(shoppingPicks,out _,out _) : inventory.QuoteBag(SelectedBag,out _);
            bool available = !ProLocked && status == GarageInventory.PurchaseStatus.Ready;

            Text(36,196,264,72,price==0 ? "FREE" : Money(price),58,Dark,Left,headline);
            controls.Button(BuyArea,available ? "ENTER" : null,"Buy now",
                available ? Yellow : new Color32(69,77,77,255),
                BuyArea.Contains(menuPointer),true,false,true,available);
            string hint = ProLocked ? "Complete Inside Job to unlock this bag." : status switch
            {
                GarageInventory.PurchaseStatus.InsufficientCash => "You need "+Money(price-inventory.stash.Value)+" more in your stash.",
                GarageInventory.PurchaseStatus.NoSpace => shoppingMeds || shoppingAmmo ? "Make room in your stash." : shoppingPicks ? "Make room for a lockpick in your stash." : shoppingTools ? "Make room for a zip tie in your stash." : "Make room for a "+SelectedBag.width+" × "+SelectedBag.height+" bag in your stash.",
                _ => shoppingMagazine ? "Bullets sold separately. Delivered to your stash." : shoppingTools ? "Stacks up to 10 per slot. Delivered to your stash." : price==0 ? "No duffles in your backpack or stash? This one’s free." : "Pay with stash cash. Delivery to your stash is instant."
            };
            Text(36,273,600,42,hint,20,available ? Dark : new Color32(164,54,39,255),Left);
            if (Time.unscaledTime < deliveredUntil)
            {
                Panel(36,155,600,36,new Color32(210,235,211,255),5);
                Text(48,155,570,36,shoppingMeds ? (shotChoice ? "Adrenaline shot added to stash" : "Ibuprofen added to stash") : shoppingMagazine ? "Empty magazine added to stash" : shoppingAmmo ? "10 bullets added to stash" : shoppingPicks ? "Lockpick added to stash" : shoppingTools ? "Zip tie added to stash" : SelectedBag.title+" added to stash",19,Dark,Left,heavy);
            }
        }
    }
}
