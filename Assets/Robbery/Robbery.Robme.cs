using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Rect BuyArea = new(320,196,316,72);
        static readonly Rect LeaveComputer = new(504,-394,196,54);
        Texture2D robmePage, tiePage;
        bool shoppingTies;
        static readonly Rect BagsTab=new(-92,-308,210,56), TiesTab=new(130,-308,190,56);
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
            if (key.digit1Key.wasPressedThisFrame || Click(BagsTab)) { shoppingTies=false; deliveredUntil=0; return; }
            if (key.digit2Key.wasPressedThisFrame || Click(TiesTab)) { shoppingTies=true; deliveredUntil=0; return; }
            if (!Click(BuyArea) && !key.enterKey.wasPressedThisFrame && !key.numpadEnterKey.wasPressedThisFrame) return;
            pressedButton = null;
            if (!(shoppingTies ? career.inventory.BuyZipTie() : career.inventory.BuyDuffle())) return;
            PlayPickup(transform.position);
            deliveredUntil = Time.unscaledTime + ToastDuration;
        }

        void DrawRobme(float halfW,float halfH)
        {
            if (!robmePage) robmePage = Resources.Load<Texture2D>("JobUI/RobmeShop");
            Panel(-halfW,-halfH,halfW*2,halfH*2,Dark);
            if (!tiePage) tiePage=Resources.Load<Texture2D>("JobUI/RobmeZipTie");
            GUI.DrawTexture(new Rect(-720,-405,1440,810),shoppingTies ? tiePage : robmePage);
            controls.Button(BagsTab,"1","Cash duffle",shoppingTies?Slate:Yellow,BagsTab.Contains(menuPointer),light:!shoppingTies,center:true);
            controls.Button(TiesTab,"2","Zip tie",shoppingTies?Yellow:Slate,TiesTab.Contains(menuPointer),light:shoppingTies,center:true);
            var inventory = career.inventory;
            int price = shoppingTies ? GarageInventory.ZipTiePrice : inventory.DufflePrice;
            var status = shoppingTies ? inventory.QuoteZipTie(out _,out _) : inventory.QuoteDuffle(out _);
            bool available = status == GarageInventory.PurchaseStatus.Ready;
            Text(526,-329,110,100,Money(inventory.stash.Value),32,Paper,Right,headline);
            Text(36,196,264,72,price==0 ? "FREE" : Money(price),58,Dark,Left,headline);
            controls.Button(BuyArea,available ? "ENTER" : null,"Buy now",
                available ? Yellow : new Color32(69,77,77,255),
                BuyArea.Contains(menuPointer),true,false,true,available);
            string hint = status switch
            {
                GarageInventory.PurchaseStatus.InsufficientCash => "You need "+Money(price-inventory.stash.Value)+" more in your stash.",
                GarageInventory.PurchaseStatus.NoSpace => shoppingTies ? "Make room for a zip tie in your stash." : "Make room for a 2 × 2 duffle in your stash.",
                _ => shoppingTies ? "Stacks up to 10 per slot. Delivered to your stash." : price==0 ? "No duffles in your backpack or stash? This one’s free." : "Pay with stash cash. Delivery to your stash is instant."
            };
            Text(36,273,600,42,hint,20,available ? Dark : new Color32(164,54,39,255),Left);
            if (Time.unscaledTime < deliveredUntil)
            {
                Panel(36,155,600,36,new Color32(210,235,211,255),5);
                Text(48,155,570,36,shoppingTies ? "Zip tie added to stash" : "Cash duffle added to stash",19,Dark,Left,heavy);
            }
        }
    }
}
