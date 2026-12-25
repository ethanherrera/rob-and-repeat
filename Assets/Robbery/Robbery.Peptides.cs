using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Rect PeptideTab=new(-338,-395,144,54);
        readonly (string name,string category,string effect,int price,Color32 color)[] Peptides={
            ("Dominance","INTIMIDATION","Successfully intimidate security guards when\nyou threaten them.",2500,new Color32(255,172,71,255)),
            ("Quick Hands","LOOTING","Collect cash and jewelry 20% faster.",1200,new Color32(112,235,187,255)),
            ("Second Wind","STAMINA","Sprint 25% longer before running out of stamina.",1500,new Color32(131,187,255,255)),
            ("Soft Step","STEALTH","Make less noise while walking.",1800,new Color32(214,154,255,255))
        };
        bool browsingPeptides;
        int peptide;
        Texture2D[] vials;
        Texture2D helix;
        static Rect VialTab(int i) => new(-638+151*i,180,142,112);

        // Preview only. Never forward input to a purchase or sale.
        void BrowsePeptides(Keyboard key,System.Func<Rect,bool> click)
        {
            int direction=(key.leftArrowKey.wasPressedThisFrame || Pad.X<0) ? -1 : (key.rightArrowKey.wasPressedThisFrame || Pad.X>0) ? 1 : 0;
            if(Pad.Tab!=0)direction=Pad.Tab;
            peptide=(peptide+direction+Peptides.Length)%Peptides.Length;
            for (int i=0;i<Peptides.Length;i++)
                if (click(VialTab(i))) { peptide=i; pressedButton=null; return; }
        }

        void DrawPeptides()
        {
            vials ??= new Texture2D[Peptides.Length];
            if (!helix) helix=Resources.Load<Texture2D>("JobUI/PeptideHelix");
            for (int i=0;i<vials.Length;i++)
                if (!vials[i]) vials[i]=Resources.Load<Texture2D>("JobUI/Peptide"+Peptides[i].name.Replace(" ",""));
            var item=Peptides[peptide];
            Color mint=new Color32(134,237,186,255), card=new Color32(34,59,55,255);
            Panel(-720,-330,1440,735,new Color32(13,32,31,255));
            Panel(-720,-330,1440,100,new Color32(25,60,56,255));
            GUI.DrawTexture(new Rect(-638,-312,46,64),helix,ScaleMode.ScaleToFit);
            Text(-574,-330,185,100,"PEPTIDES",48,Paper,Left,headline);
            Panel(-382,-296,2,32,Slate);
            Text(-358,-330,420,100,"P E R M A N E N T   P E R K S",17,mint,Left,heavy);
            Text(210,-330,240,100,"STASH CASH",18,Paper,Right,heavy);
            Text(450,-330,188,100,Money(career.inventory.stash.Value),38,mint,Right,headline);
            Panel(-638,-192,596,360,new Color32(30,62,58,255),12);
            Text(-614,-178,150,36,$"{peptide+1:00} / {Peptides.Length:00}",16,Muted,Left,heavy);
            var matrix=GUI.matrix;
            // Apply the tilt inside the computer's centred, scaled coordinate system.
            var pivot=new Vector3(-340,-12,0);
            GUI.matrix=matrix*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,12),Vector3.one)*Matrix4x4.Translate(-pivot);
            GUI.DrawTexture(new Rect(-467,-185,254,346),vials[peptide],ScaleMode.ScaleToFit);
            GUI.matrix=matrix;
            for (int i=0;i<vials.Length;i++)
            {
                var r=VialTab(i);
                bool active=i==peptide;
                Panel(r.x,r.y,r.width,r.height,active ? Yellow : r.Contains(menuPointer) ? Muted : Slate,7);
                Panel(r.x+2,r.y+2,r.width-4,r.height-4,active ? new Color32(56,71,60,255) : card,6);
                GUI.DrawTexture(new Rect(r.x+43,r.y+4,56,76),vials[i],ScaleMode.ScaleToFit);
                Text(r.x,r.y+76,r.width,30,Peptides[i].name,18,Paper,TextAnchor.MiddleCenter,heavy);
            }
            if(Pad.Active)Hint(-483,315,"LB/RB","Choose a peptide",false,18);
            else Text(-638,299,596,34,"Choose a peptide     /     Left and right arrows",18,Muted);
            Text(26,-192,612,36,item.category,18,item.color,Left,heavy);
            Text(26,-158,612,88,item.name.ToUpperInvariant(),76,Paper,Left,headline);
            Text(26,-63,612,74,item.effect,24,Paper,Left);
            Text(26,27,300,72,Money(item.price),52,Paper,Left,headline);
            controls.Button(new Rect(340,27,298,72),null,"Buy permanently",new Color32(69,77,77,255),false,center:true,enabled:false);
            Text(26,104,612,36,"Coming soon — purchases are unavailable.",19,Yellow,Right);
            Panel(26,157,612,2,Slate);
            Text(26,171,265,46,"EQUIPPED    0 / 2",18,Paper,Left,heavy);
            Text(286,171,352,46,"Swap for free in the hideout",18,Muted,Right);
            for (int i=0;i<2;i++)
            {
                int x=26+i*312;
                Panel(x,225,300,84,card,8);
                Text(x+22,225,112,84,"SLOT 0"+(i+1),16,mint,Left,heavy);
                Text(x+135,225,150,84,"Empty",21,Muted,Left);
            }
            Panel(-720,339,1440,66,new Color32(22,47,44,255));
            Text(-638,339,1050,66,"Buy once, keep forever. Only equipped perks are active.",18,Muted,Left);
            Text(420,339,218,66,"Owned    0 / "+Peptides.Length,18,Muted,Right);
        }
    }
}
