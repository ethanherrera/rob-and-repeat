using UnityEngine;
using static RobAndRepeat.Robbery;

namespace RobAndRepeat
{
    // Positions are in the shared 1440 × 810 reference space, relative to screen centre.
    internal sealed class InteractionUI
    {
        readonly Font body = Resources.Load<Font>("JobUI/Barlow-SemiBold");
        readonly Font heavy = Resources.Load<Font>("JobUI/Barlow-ExtraBold");
        GUIStyle label;

        GUIStyle Style(Font font, int size, Color color, TextAnchor alignment)
        {
            label ??= new GUIStyle { clipping = TextClipping.Clip };
            label.font = font;
            label.fontSize = size;
            label.alignment = alignment;
            label.normal.textColor = label.hover.textColor = Tint(color);
            return label;
        }

        internal static void Crosshair()
        {
            Panel(-6,-6,12,12,new Color(0,0,0,.42f),6);
            Panel(-4,-4,8,8,Paper,4);
        }

        internal static float PromptY(float halfHeight) => halfHeight - 112;
        static int KeyWidth(string key) => Mathf.Max(32,16+key.Length*11);

        internal void Key(float x,float y,string key,bool dark=false,bool danger=false)
        {
            Keycap(new Rect(x,y-16,KeyWidth(key),32),key,dark ? Dark : danger ? Coral : Paper,dark ? Paper : Dark,17);
        }

        internal void Keycap(Rect rect,string key,Color face,Color ink,int size)
        {
            Panel(rect.x,rect.y+3,rect.width,rect.height,new Color(0,0,0,.4f),5);
            Panel(rect.x,rect.y,rect.width,rect.height,face,5);
            GUI.Label(rect,key,Style(heavy,size,ink,TextAnchor.MiddleCenter));
        }

        internal void HoldButton(Rect r,IInventoryItemControls item,bool hover)
        {
            Panel(r.x,r.y,r.width,r.height,hover ? Color.Lerp(Slate,Paper,.15f) : Slate,6);
            bool compact=r.width<240;
            float center=r.x+(compact ? 25 : 33);
            float inset=compact ? 49 : 66;
            GUI.Label(new Rect(center-31,r.y+1,62,17),item.Primary==InventoryPrimary.Separate ? "TAP / HOLD" : "HOLD",Style(heavy,10,Yellow,TextAnchor.MiddleCenter));
            Keycap(new Rect(center-16,r.y+18,32,26),"E",Paper,Dark,16);
            GUI.Label(new Rect(r.x+inset,r.y,r.width-inset-6,r.height),item.SeparateLabel,Style(body,compact ? 17 : 18,Paper,TextAnchor.MiddleLeft));
        }

        internal void AmmoIcon(Rect r,ItemInstance item)
        {
            AmmoArt(r,item.IsMagazine,item.Rounds);
            var badge=new Rect(r.xMax-62,r.yMax-31,54,23);
            Panel(badge.x,badge.y,54,23,Chip,4);
            GUI.Label(badge,item.IsMagazine ? item.Rounds+"/15" : "×"+item.Quantity,Style(heavy,15,Paper,TextAnchor.MiddleCenter));
        }

        internal static void AmmoArt(Rect r,bool magazine,int rounds)
        {
            float s=r.width/100f;
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(r.center+Vector2.down*5*s,Quaternion.Euler(0,0,25),new Vector3(s,s,1));
            Color brass=new Color32(241,184,77,255);
            if (magazine)
            {
                Panel(-16,-32,32,62,Chip,4);
                Panel(-14,-30,24,58,Muted,3);
                Panel(-10,-27,18,53,Slate,2);
                Panel(-18,25,36,8,Chip,2);
                if (rounds>0) Panel(-13,-36,26,7,brass,3);
                for (int i=0;i<5;i++) Panel(-4,-22+i*9,5,5,rounds>i*3 ? brass : Chip,2);
            }
            else
            {
                Panel(-9,-32,18,31,new Color32(208,114,62,255),9);
                Panel(-11,-12,22,34,brass,1);
                Panel(-7,-11,4,32,Paper,1);
                Panel(-12,24,24,5,brass,1);
            }
            GUI.matrix=old;
        }

        internal void Hint(float x,float y,string key,string title,bool danger=false,int size=21)
        {
            Key(x,y,key,false,danger);
            GUI.Label(new Rect(x+KeyWidth(key)+12,y-19,250,38),title,
                Style(body,size,danger ? Coral : Paper,TextAnchor.MiddleLeft));
        }

        float ContentWidth(string key,string title,int size)
        {
            float text = Style(body,size,Paper,TextAnchor.MiddleLeft).CalcSize(new GUIContent(title)).x;
            return Mathf.Ceil(text) + (key == null ? 0 : KeyWidth(key)+12);
        }

        readonly Texture2D staffKey=Resources.Load<Texture2D>("JobUI/StaffKey");
        readonly Texture2D staffCard=Resources.Load<Texture2D>("JobUI/StaffKeycard");
        internal void EquipmentIcon(Rect r,ItemInstance item)
        {
            var image=item.MissionItem ? Resources.Load<Texture2D>("JobUI/"+item.definitionId) : item.IsWeapon ? item.WeaponInfo.Icon : item.definitionId==ItemDefinition.StaffKey ? staffKey : staffCard;
            GUI.DrawTexture(new Rect(r.x+8,r.y+8,r.width-16,r.height-16),image,ScaleMode.ScaleToFit);
        }

        internal void Prompt(float y,string title,bool danger=false,string binding=null,bool enabled=true)
        {
            string key=binding ?? (danger ? "F" : "E");
            int size=danger ? 23 : 21;
            float width = ContentWidth(key,title,size);
            float panel = Mathf.Max(220,width+52);
            Panel(-panel/2,y-36,panel,72,Chip,9);
            Hint(-width/2,y,key,title,danger,size);
            if (!enabled) Disabled(-panel/2,y-36,panel,72);
        }

        internal void Disabled(float x,float y,float w,float h) => Panel(x,y,w,h,new Color32(93,100,100,144),9);

        internal void Button(Rect r,string key,string title,Color fill,bool hover,
            bool light=false,bool danger=false,bool center=false,bool enabled=true)
        {
            Panel(r.x,r.y,r.width,r.height,hover && enabled ? Color.Lerp(fill,Paper,.15f) : fill,6);
            int size = r.height<56 ? 18 : 21;
            float x = center ? r.center.x-ContentWidth(key,title,size)/2 : r.x+16;
            if (key!=null)
            {
                Key(x,r.center.y,key,light);
                x+=KeyWidth(key)+12;
            }
            Color color = !enabled ? Muted : light ? Dark : danger ? Coral : Paper;
            GUI.Label(new Rect(x,r.y,r.xMax-x,r.height),title,Style(body,size,color,TextAnchor.MiddleLeft));
        }

        internal static void CashIcon(Rect slot, Texture2D bill)
        {
            // Compose in grid space. RotateAroundPivot interprets the pivot in screen space.
            var prior = GUI.matrix;
            if (slot.height > slot.width)
                GUI.matrix = prior * Matrix4x4.Translate(slot.center) *
                    Matrix4x4.Rotate(Quaternion.Euler(0,0,90)) * Matrix4x4.Translate(-slot.center);
            float width = Mathf.Max(slot.width,slot.height)*.78f;
            GUI.DrawTexture(new Rect(slot.center.x-width*.5f,slot.center.y-width*.28f,width,width*.56f),bill);
            GUI.matrix = prior;
        }

        // Clamp only the visual. The real pointer decides if the drop is legal.
        internal static Rect VisibleDrag(Rect rect, float offsetX = 0)
        {
            float scale = Mathf.Min(Screen.width/1440f,Screen.height/810f);
            float w = Screen.width/(2*scale), h = Screen.height/(2*scale);
            rect.x = Mathf.Clamp(rect.x,-w-offsetX,w-offsetX-rect.width);
            rect.y = Mathf.Clamp(rect.y,-h,h-rect.height);
            return rect;
        }

        internal void Jewel(Rect r,string id,int value,bool selected,int count=1,bool valid=true)
        {
            var def=Jewelry.Get(id);
            Color color=def.Color;
            Panel(r.x+3,r.y+3,r.width-6,r.height-6,!valid ? Coral : selected ? Yellow : Color.Lerp(Dark,color,.57f),7);
            Panel(r.x+5,r.y+5,r.width-10,r.height-10,Color.Lerp(Chip,color,.21f),5);
            Panel(r.x+10,r.y+10,8,8,color,4);
            bool small=r.width<75;
            GUI.DrawTexture(new Rect(r.x+7,r.y+7,r.width-14,r.height-(small?14:30)),def.Icon,ScaleMode.ScaleToFit);
            if (small) return;
            float w=Mathf.Min(67,r.width-16);
            var price=new Rect(r.xMax-w-8,r.yMax-28,w,21);
            Panel(price.x,price.y,w,21,Chip,4);
            GUI.Label(price,count>1?"×"+count:Money(value),Style(heavy,r.width<90?13:16,Paper,TextAnchor.MiddleCenter));
        }

        internal void Cell(float x,float y,float size)
        {
            Panel(x,y,size,size,Slate,7);
            Panel(x+1,y+1,size-2,size-2,new Color32(28,43,45,255),6);
            GUI.Label(new Rect(x,y,size,size),"+",Style(body,24,new Color(1,1,1,.18f),TextAnchor.MiddleCenter));
        }

        internal static void UpdatePointer(ref Vector2 menuPointer,UnityEngine.InputSystem.Mouse mouse,float scale,bool allowMotion,float sensitivity)
        {
            if (allowMotion)
            {
                Vector2 delta=mouse.delta.ReadValue();
                menuPointer+=new Vector2(delta.x,-delta.y)*(sensitivity/scale);
            }
            var limit=new Vector2(Screen.width,Screen.height)/(2*scale);
            menuPointer=Vector2.Max(-limit,Vector2.Min(limit-Vector2.one,menuPointer));
        }

        internal static void Pointer(Vector2 menuPointer,ref Texture2D pointerIcon)
        {
            if (!pointerIcon)
            {
                pointerIcon=new Texture2D(20,26,TextureFormat.RGBA32,false)
                    { hideFlags=HideFlags.HideAndDontSave, filterMode=FilterMode.Point };
                for (int y=0;y<26;y++)
                    for (int x=0;x<20;x++)
                    {
                        bool Inside(int i,int j) => i>=0 && j>=0 &&
                            ((j<=18 && i<=j && (i<=5 || j<=14-i/3+2)) ||
                             (j>=11 && j<=22 && i>=j/2-2 && i<=j/2+2));
                        bool fill=Inside(x-2,y-2);
                        bool edge=Inside(x-3,y-2)||Inside(x-1,y-2)||Inside(x-2,y-3)||Inside(x-2,y-1);
                        pointerIcon.SetPixel(x,25-y,fill ? Paper : edge ? Dark : Color.clear);
                    }
                pointerIcon.Apply(false,true);
            }
            GUI.DrawTexture(new Rect(menuPointer.x-2,menuPointer.y-2,26,34),pointerIcon);
        }
    }
}
