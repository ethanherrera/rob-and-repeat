using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Rect BuyArea = new(320,196,316,72);
        static readonly Rect LeaveComputer = new(504,-394,196,54);
        Texture2D robmePage, tiePage;
        int product;
        Texture2D pickPage;
        bool shoppingTools => product!=0;
        bool shoppingPicks => product==2;
        static readonly Rect BagsTab=new(-165,-308,200,56), TiesTab=new(45,-308,155,56), PicksTab=new(210,-308,178,56);
        float deliveredUntil;

        void UpdateRobme(Keyboard key, Mouse mouse)
        {
            var button = mouse.leftButton;
            bool Click(Rect area)
            {
                if (!area.Contains(menuPointer)) return false;
                if (button.wasPressedThisFrame) pressedButton = area;
                return button.wasReleasedThisFrame && pressedButton == area;
            }
            if (key.escapeKey.wasPressedThisFrame || Click(LeaveComputer))
            {
                ResumeGarage();
                return;
            }
            if (key.digit1Key.wasPressedThisFrame || Click(BagsTab)) { product=0; deliveredUntil=0; return; }
            if (key.digit2Key.wasPressedThisFrame || Click(TiesTab)) { product=1; deliveredUntil=0; return; }
            if (key.digit3Key.wasPressedThisFrame || Click(PicksTab)) { product=2; deliveredUntil=0; return; }
            if (!Click(BuyArea) && !key.enterKey.wasPressedThisFrame && !key.numpadEnterKey.wasPressedThisFrame) return;
            pressedButton = null;
            if (!(shoppingPicks ? career.inventory.BuyLockpick() : shoppingTools ? career.inventory.BuyZipTie() : career.inventory.BuyDuffle())) return;
            PlayPickup(transform.position);
            deliveredUntil = Time.unscaledTime + ToastDuration;
        }

        void DrawRobme(float halfW,float halfH)
        {
            if (!robmePage) robmePage = Resources.Load<Texture2D>("JobUI/RobmeShop");
            Panel(-halfW,-halfH,halfW*2,halfH*2,Dark);
            if (!tiePage) tiePage=Resources.Load<Texture2D>("JobUI/RobmeZipTie");
            if (!pickPage) pickPage=Resources.Load<Texture2D>("JobUI/RobmeLockpick");
            GUI.DrawTexture(new Rect(-720,-405,1440,810),shoppingPicks ? pickPage : shoppingTools ? tiePage : robmePage);
            controls.Button(BagsTab,"1","Cash duffle",shoppingTools?Slate:Yellow,BagsTab.Contains(menuPointer),light:!shoppingTools,center:true);
            controls.Button(TiesTab,"2","Zip tie",product==1?Yellow:Slate,TiesTab.Contains(menuPointer),light:product==1,center:true);
            controls.Button(PicksTab,"3","Lockpick",shoppingPicks?Yellow:Slate,PicksTab.Contains(menuPointer),light:shoppingPicks,center:true);
            var inventory = career.inventory;
            int price = shoppingTools ? GarageInventory.ToolPrice : inventory.DufflePrice;
            var status = shoppingTools ? inventory.QuoteTool(shoppingPicks,out _,out _) : inventory.QuoteDuffle(out _);
            bool available = status == GarageInventory.PurchaseStatus.Ready;
            Text(526,-329,110,100,Money(inventory.stash.Value),32,Paper,Right,headline);
            Text(36,196,264,72,price==0 ? "FREE" : Money(price),58,Dark,Left,headline);
            controls.Button(BuyArea,available ? "ENTER" : null,"Buy now",
                available ? Yellow : new Color32(69,77,77,255),
                BuyArea.Contains(menuPointer),true,false,true,available);
            string hint = status switch
            {
                GarageInventory.PurchaseStatus.InsufficientCash => "You need "+Money(price-inventory.stash.Value)+" more in your stash.",
                GarageInventory.PurchaseStatus.NoSpace => shoppingPicks ? "Make room for a lockpick in your stash." : shoppingTools ? "Make room for a zip tie in your stash." : "Make room for a 2 × 2 duffle in your stash.",
                _ => shoppingTools ? "Stacks up to 10 per slot. Delivered to your stash." : price==0 ? "No duffles in your backpack or stash? This one’s free." : "Pay with stash cash. Delivery to your stash is instant."
            };
            Text(36,273,600,42,hint,20,available ? Dark : new Color32(164,54,39,255),Left);
            if (Time.unscaledTime < deliveredUntil)
            {
                Panel(36,155,600,36,new Color32(210,235,211,255),5);
                Text(48,155,570,36,shoppingPicks ? "Lockpick added to stash" : shoppingTools ? "Zip tie added to stash" : "Cash duffle added to stash",19,Dark,Left,heavy);
            }
        }
    }
}
