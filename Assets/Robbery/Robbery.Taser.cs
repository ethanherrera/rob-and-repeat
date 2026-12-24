using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        Texture2D stunGlow;
        bool waitForInteractRelease;
        bool Stunned => store && store.Status.Stunned;

        void InterruptForStun()
        {
            ResetBodyAction();
            if (activeLock!=null) EndLock();
            if (bankView!=null) CloseBank();
            ResetTie();
            store.ReleasePile();
            elapsed=warning=0;
            sprinting=blocked=false;
            motion.ClearJump();
            weapons.InterruptAttack();
            waitForInteractRelease=waitForMouseRelease=true;
        }

        // Horizontal slices keep the bolt sharp across HUD scales.
        static void DrawBolt()
        {
            for (int i=0;i<18;i++)
            {
                float t=i/18f;
                Panel(1-14*t,-18+i,11+8*t,1.5f,Yellow);
                Panel(-6+2*t,i,19*(1-t),1.5f,Yellow);
            }
        }

        void DrawStun(float y)
        {
            Panel(-202,y,404,105,Chip,11);
            var matrix=GUI.matrix;
            GUI.matrix*=Matrix4x4.Translate(new Vector3(-91,y+36,0));
            DrawBolt();
            GUI.matrix=matrix;
            Text(-57,y+7,180,57,"STUNNED",39,Paper,Left,headline);
            Panel(-176,y+71,352,12,Slate,4);
            Panel(-176,y+71,352*store.Status.Remaining/store.Tuning.duration,12,Yellow,4);
        }

        static void Arc(Vector2 a,Vector2 b,float thickness,Color color)
        {
            var line=b-a;
            var matrix=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg),Vector3.one);
            Panel(0,-thickness*.5f,line.magnitude+1,thickness,color);
            GUI.matrix=matrix;
        }

        // Clip before rotating an IMGUI quad. Near-plane projections can span thousands of pixels.
        internal static bool ClipArc(ref Vector2 a,ref Vector2 b,float w,float h)
        {
            var delta=b-a;
            float start=0,end=1;
            for (int axis=0;axis<2;axis++)
            {
                float limit=axis==0 ? w : h;
                if (!float.IsFinite(a[axis]) || !float.IsFinite(delta[axis])) return false;
                if (Mathf.Abs(delta[axis])<.001f)
                {
                    if (Mathf.Abs(a[axis])>limit) return false;
                    continue;
                }
                float lo=(-limit-a[axis])/delta[axis],hi=(limit-a[axis])/delta[axis];
                start=Mathf.Max(start,Mathf.Min(lo,hi));
                end=Mathf.Min(end,Mathf.Max(lo,hi));
                if (start>=end) return false;
            }
            b=a+delta*end;
            a+=delta*start;
            return true;
        }

        void DrawTaserEffects(float w,float h,float scale)
        {
            var ice=new Color(.76f,.94f,1);
            if (store.SparkTime>0)
            {
                var start=view.WorldToScreenPoint(store.SparkStart);
                var end=view.WorldToScreenPoint(store.SparkEnd);
                if (start.z>view.nearClipPlane && (end.z>view.nearClipPlane || Stunned))
                {
                    var a=new Vector2(start.x/scale-w,h-start.y/scale);
                    var b=Stunned ? new Vector2(w*.18f,h) : new Vector2(end.x/scale-w,h-end.y/scale);
                    if (ClipArc(ref a,ref b,w,h))
                    {
                        Arc(a,b,6,PoliceBlue);
                        Arc(a,b,2,ice);
                    }
                }
            }
            if (!Stunned) return;
            float amount=Mathf.Min(1,store.Status.Remaining*4);
            float impact=store.SparkTime/.14f;
            if (!stunGlow)
            {
                const int size=128;
                stunGlow=new Texture2D(size,size,TextureFormat.RGBA32,false)
                {
                    wrapMode=TextureWrapMode.Clamp,
                    filterMode=FilterMode.Bilinear
                };
                for (int y=0;y<size;y++)
                    for (int x=0;x<size;x++)
                    {
                        float u=Mathf.Abs(2f*x/(size-1)-1);
                        float v=Mathf.Abs(2f*y/(size-1)-1);
                        float edge=Mathf.Clamp01(Mathf.Pow(u,8)+Mathf.Pow(v,7));
                        Color tint=Color.Lerp(PoliceBlue,ice,edge*edge);
                        tint.a=edge;
                        stunGlow.SetPixel(x,y,tint);
                    }
                stunGlow.Apply(false,true);
            }
            GUI.DrawTexture(new Rect(-w,-h,w*2,h*2),stunGlow,ScaleMode.StretchToFill,true,0,
                new Color(1,1,1,amount*(.56f+.44f*impact)),0,0);
            ice.a=amount*.9f;
            for (int i=0;i<6;i++)
            {
                float side=i<3?-1:1;
                var a=new Vector2(side*w,h*((i%3-1)*.77f+.09f));
                for (int j=1;j<=6;j++)
                {
                    float phase=i*16+j*29+Time.time*6;
                    var b=a+new Vector2(-side*(24+35*Mathf.Sin(phase)),36*Mathf.Cos(phase*1.4f));
                    Arc(a,b,2,ice);
                    a=b;
                }
            }
        }
    }
}
