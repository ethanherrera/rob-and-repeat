using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Rect GuideTab=new(-186,-395,178,54);
        static readonly Rect OpenManual=new(277,-328,312,56);
        static readonly Rect GuideSwitch=new(395,-305,260,52);
        static readonly Rect ManualBack=new(390,-335,231,52);
        bool browsingGuide,manual;
        int guideIndex,stashPart;
        Texture2D guidePicture;
        string guideImage;
        GuidePages.Page[] Pages => manual ? Pad.Active?ControllerGuide.Pages:GuidePages.Controls : GuidePages.Articles;
        bool StashDiagram => manual && guideIndex==GuidePages.Stash;
        static Rect GuideRow(int i) => new(-660,-206+i*46,221,43);
        static Rect PartRow(int i) => new(178,-166+i*78,474,66);

        // Normalised regions on the stash capture, in reading order.
        readonly Rect[] stashRegions={
            new(.07f,.09f,.31f,.48f), new(.46f,.09f,.47f,.75f), new(.227f,.36f,.068f,.225f),
            new(.08f,.60f,.30f,.18f), new(.08f,.78f,.30f,.065f), new(.065f,.875f,.87f,.08f)
        };
        static readonly Rect[] controllerRegions={
            new(.11f,.19f,.25f,.47f), new(.515f,.19f,.34f,.62f), new(.11f,.19f,.084f,.16f),
            new(.10f,.67f,.27f,.09f), new(.10f,.76f,.27f,.095f), new(.08f,.91f,.84f,.084f)
        };
        Rect DiagramRegion(int index)
        {
            var r=Pad.Active?controllerRegions[index]:stashRegions[index];
            return new Rect(-410+r.x*555,-156+r.y*312,r.width*555,r.height*312);
        }
        Rect Marker(int i)
        {
            var r=DiagramRegion(i);
            return new Rect(r.x-11,r.y-10,29,29);
        }

        void OpenGuide(bool controlsPage)
        {
            manual=controlsPage;
            guideIndex=stashPart=0;
            pressedButton=null;
        }

        void UpdateGuide(Keyboard key,Mouse mouse)
        {
            if (!browsingGuide && ((key.escapeKey.wasPressedThisFrame || Pad.Back) || MenuClick(ManualBack,mouse)))
            {
                manual=false;
                pressedButton=null;
                return;
            }
            if (browsingGuide && (Pad.Triangle || MenuClick(GuideSwitch,mouse))) { OpenGuide(!manual); return; }
            var pages=Pages;
            int step=(key.leftArrowKey.wasPressedThisFrame || Pad.X<0) || (key.upArrowKey.wasPressedThisFrame || Pad.Y<0) ? -1 :
                (key.rightArrowKey.wasPressedThisFrame || Pad.X>0) || (key.downArrowKey.wasPressedThisFrame || Pad.Y>0) ? 1 : 0;
            if(Pad.Tab!=0)step=Pad.Tab;
            int next=(guideIndex+step+pages.Length)%pages.Length;
            for (int i=0;i<pages.Length;i++)
                if (MenuClick(GuideRow(i),mouse)) next=i;
            if (guideIndex!=next)
            {
                guideIndex=next;
                stashPart=0;
                pressedButton=null;
                if (menuClick) menuClick.Play();
                return;
            }
            if (!StashDiagram) return;
            if(Pad.Confirm)stashPart=(stashPart+1)%stashRegions.Length;
            for (int i=0;i<stashRegions.Length;i++)
                if (key[(Key)((int)UnityEngine.InputSystem.Key.Digit1+i)].wasPressedThisFrame ||
                    MenuClick(PartRow(i),mouse) || MenuClick(Marker(i),mouse)) stashPart=i;
        }

        void Wrapped(float x,float y,float w,float h,string value,int size,Color color)
        {
            bool previous=label.wordWrap;
            label.wordWrap=true;
            Text(x,y,w,h,value,size,color,Left);
            label.wordWrap=previous;
        }

        void DrawGuide()
        {
            var pages=Pages;
            var page=pages[guideIndex];
            string picture=Pad.Active?ControllerGuide.Picture(page.Image,Pad.Sony):page.Image;
            if (guideImage!=picture)
            {
                guidePicture=Resources.Load<Texture2D>("JobUI/"+picture);
                guideImage=picture;
            }
            if (browsingGuide)
            {
                Panel(-720,-330,1440,735,Dark);
                Panel(-720,-330,1440,102,Yellow);
                Text(-660,-330,440,102,"THIEF’S GUIDE",58,Dark,Left,headline);
                Text(-253,-330,560,102,manual?"CONTROLS":page.Title.ToUpperInvariant(),23,Dark,Left,heavy);
                controls.Button(GuideSwitch,Pad.Active?"NORTH":null,manual?"Guide articles":"Controls",Dark,GuideSwitch.Contains(menuPointer),center:true);
            }
            else
            {
                Card(-694,-373,1388,746);
                GUI.DrawTexture(new Rect(-656,-338,75,12),stripes);
                Text(-656,-319,780,78,journalGuide?"THIEF’S GUIDE":"CONTROLS",60,Paper,Left,headline);
                controls.Button(ManualBack,"ESC","Back",Slate,ManualBack.Contains(menuPointer),center:true);
            }
            for (int i=0;i<pages.Length;i++)
            {
                var rect=GuideRow(i);
                bool selected=i==guideIndex;
                controls.Button(rect,null,pages[i].Name,selected?Yellow:Slate,rect.Contains(menuPointer),light:selected);
            }
            Text(-409,-219,720,63,(manual?page.Title:page.Name).ToUpperInvariant(),45,Paper,Left,headline);
            var image=new Rect(-410,-156,555,312);
            Panel(image.x,image.y,image.width,image.height,Slate,8);
            if (guidePicture && Pad.Active && ControllerGuide.CropHud(picture))
                GUI.DrawTextureWithTexCoords(image,guidePicture,new Rect(.215f,.235f,.57f,.57f));
            else if (guidePicture) GUI.DrawTexture(image,guidePicture,StashDiagram?ScaleMode.StretchToFill:ScaleMode.ScaleToFit);
            string note=page.Note;
            if (StashDiagram)
            {
                note=page.Rows[stashPart].Detail;
                var r=DiagramRegion(stashPart);
                Panel(r.x,r.y,r.width,3,Yellow);
                Panel(r.x,r.yMax-3,r.width,3,Yellow);
                Panel(r.x,r.y,3,r.height,Yellow);
                Panel(r.xMax-3,r.y,3,r.height,Yellow);
                for (int i=0;i<page.Rows.Length;i++)
                {
                    var button=PartRow(i);
                    bool active=i==stashPart;
                    if(!Pad.Active)controls.Keycap(Marker(i),(i+1).ToString(),active?Yellow:Paper,Dark,17);
                    controls.Button(button,Pad.Active?(active?"OK":null):(i+1).ToString(),page.Rows[i].Key,active?Yellow:Slate,button.Contains(menuPointer),light:active);
                }
            }
            else if (manual)
            {
                for(int i=0;i<page.Rows.Length;i++)
                {
                    var row=page.Rows[i];
                    float y=-198+i*86;
                    controls.Keycap(new Rect(176,y+22,125,36),row.Key,row.Key is "F" or "G" ? Coral : Paper,Dark,17);
                    Wrapped(316,y,349,82,row.Detail,19,Paper);
                    Panel(176,y+83,486,1,Slate);
                }
            }
            else
            {
                for(int i=0;i<page.Rows.Length;i++)
                {
                    float y=-174+i*226;
                    Text(187,y,470,57,page.Rows[i].Key.ToUpperInvariant(),36,Yellow,Left,headline);
                    Wrapped(187,y+51,466,143,Pad.Active?ControllerGuide.Article(page.Rows[i].Key,page.Rows[i].Detail):page.Rows[i].Detail,23,Paper);
                }
            }
            Panel(-410,174,555,131,Slate,8);
            Panel(-410,184,5,111,Yellow,2);
            Wrapped(-386,178,506,122,note,21,Paper);
            if(Pad.Active)
            {
                Hint(-406,338,"D-pad","Change topic",false,18);
                if(StashDiagram)Hint(-82,338,"OK","Inspect next area",false,18);
            }
            else Text(-406,317,1048,41,"←   →    Change topic"+(StashDiagram?"      /      1–6    Inspect the stash":""),18,Muted,Left);
        }
    }
}
