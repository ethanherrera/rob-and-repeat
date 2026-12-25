using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        const float ToastDuration=3f, ToastWidth=336f;
        readonly struct ToastRow
        {
            internal readonly Texture2D Icon;
            internal readonly string Label,Value;
            internal readonly bool? Magazine;
            internal ToastRow(string label,string value,Texture2D icon=null,bool? magazine=null)
            {
                Label=label;
                Value=value;
                Icon=icon;
                Magazine=magazine;
            }
        }

        float toastUntil,toastSeconds;
        string toastTitle,toastDetail,toastFooter;
        Texture2D toastIcon;
        ToastRow[] toastRows;
        bool ToastVisible => Time.unscaledTime<toastUntil;

        // One visible notification. Existing bag and lock alerts use the compact layout.
        void ShowToast(Texture2D icon,string title,string detail,ToastRow[] rows=null,
            string footer=null,float duration=ToastDuration)
        {
            toastIcon=icon;
            toastTitle=title;
            toastDetail=detail;
            toastRows=rows;
            toastFooter=footer;
            toastSeconds=duration;
            toastUntil=Time.unscaledTime+duration;
        }

        void ShowRefill(MinimumLoadout receipt)
        {
            var rows=new ToastRow[receipt.Delivered.Count];
            for(int i=0;i<rows.Length;i++)
            {
                var (id,count)=receipt.Delivered[i];
                string amount="+"+count;
                rows[i]=id switch
                {
                    ItemDefinition.Ibuprofen => new ToastRow("Ibuprofen",amount,MedicineArt(false)),
                    ItemDefinition.Adrenaline => new ToastRow("Adrenaline shot",amount,MedicineArt(true)),
                    ItemDefinition.Duffle => new ToastRow(BagCatalog.Get(id).title,amount,duffleIcon),
                    ItemDefinition.Magazine => new ToastRow("R19 magazine",amount,magazine:true),
                    ItemDefinition.Bullet => new ToastRow("Pistol rounds",amount,magazine:false),
                    _ => new ToastRow(id,amount)
                };
            }
            ShowToast(null,rows.Length>0?"ADDED TO STASH":"STASH FULL",
                "After each job, we top up your\nbasic supplies for free.",rows,
                receipt.Waiting?"Collect the rest in Missions under\nRewards when you have room.":null,5f);
            if (rows.Length>0) PlayItem(Cue.ItemPickup);
        }

        void DrawToast(float x,float y)
        {
            if (!ToastVisible || Event.current.type!=EventType.Repaint) return;
            // A tall receipt belongs below the balances, never over inventory controls.
            if (toastRows!=null && mode!=ScreenMode.Playing) return;
            float remaining=toastUntil-Time.unscaledTime;
            float enter=Mathf.SmoothStep(0,1,(toastSeconds-remaining)/.18f);
            var previous=GUI.color;
            GUI.color=new Color(1,1,1,enter*Mathf.SmoothStep(0,1,remaining/.32f));
            y-=10*(1-enter);
            float header=string.IsNullOrEmpty(toastDetail)?55:101;
            float height=toastRows==null ? 88 : header+11+toastRows.Length*53+(toastFooter==null?0:53);
            Panel(x,y+4,ToastWidth,height,new Color(0,0,0,.22f),9);
            Panel(x,y,ToastWidth,height,Chip,9);
            Panel(x,y,5,height,Mint,3);
            if (toastRows==null)
            {
                Panel(x+16,y+10,68,68,Slate,7);
                GUI.DrawTexture(new Rect(x+17,y+11,66,66),toastIcon,ScaleMode.ScaleToFit);
                Text(x+99,y+9,226,37,toastTitle,29,Paper,Left,headline);
                Text(x+100,y+45,222,32,toastDetail,21,Mint,Left,heavy);
            }
            else
            {
                Text(x+22,y+9,294,40,toastTitle,29,Paper,Left,headline);
                if (header>55) Text(x+22,y+49,294,48,toastDetail,18,Muted,Left);
                y+=header;
                Panel(x+22,y,294,1,Slate);
                foreach(var row in toastRows)
                {
                    Panel(x+21,y+10,42,42,Slate,6);
                    if (row.Magazine.HasValue) InteractionUI.AmmoArt(new Rect(x+18,y+10,48,48),row.Magazine.Value,0);
                    else if (row.Icon) GUI.DrawTexture(new Rect(x+22,y+11,40,40),row.Icon,ScaleMode.ScaleToFit);
                    Text(x+77,y+10,188,42,row.Label,20,Paper,Left);
                    Text(x+263,y+10,51,42,row.Value,22,Mint,Right,heavy);
                    y+=53;
                }
                if (toastFooter!=null) Text(x+22,y+8,294,49,toastFooter,17,Yellow,Left);
            }
            GUI.color=previous;
        }
    }
}
