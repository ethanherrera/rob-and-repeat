#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        Vector3 debugOrigin;
        float debugRadius,debugUntil;
        internal void Diagnostics(Robbery ui)
        {
            foreach(var w in Witnesses)
                if(!w.Gone && !w.Health.Incapacitated)
                    ui.DebugActor(w.Head,w.DebugGoal,w.Activity.ToString());
            foreach(var cop in Responders)
                if(cop.Ready) ui.DebugActor(cop.Head,cop.Destination,cop.Assignment.ToString());
            if(ui.Layer("hearing") && Time.time<debugUntil)
            {
                if(float.IsInfinity(debugRadius)) ui.DebugLabel(debugOrigin,"Store-wide");
                else ui.Arc(debugOrigin,Vector3.forward,debugRadius,180,Color.yellow);
            }
            if(!ui.Layer("loot")) return;
            foreach(var p in bundles) if(p && p.gameObject.activeInHierarchy) ui.DebugLabel(p.position,"Cash");
            if(safeRemaining>0) ui.DebugLabel(safeBundles[safeRemaining-1].position,"Safe");
        }
    }
    public sealed partial class Robbery
    {
        Collider[] nearby;
        float pixels;
        internal bool Layer(string name)=>debug.Layers.Contains(name);
        Vector3 ScreenPoint(Vector3 world)
        {
            var p=view.WorldToScreenPoint(world);
            return new Vector3((p.x-Screen.width*.5f)/pixels,(Screen.height*.5f-p.y)/pixels,p.z);
        }
        internal void DebugLabel(Vector3 world,string s)
        {
            var p=ScreenPoint(world);
            if(p.z<=0) return;
            Panel(p.x-55,p.y-10,110,20,new Color(0,0,0,.75f));
            Text(p.x-55,p.y-10,110,20,s,13,Color.white);
        }
        void Segment(Vector3 from,Vector3 to,Color color)
        {
            var a=ScreenPoint(from);var b=ScreenPoint(to);
            if(a.z<.08f || b.z<.08f) return;
            Vector2 delta=b-a;
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            Panel(a.x,a.y,delta.magnitude,1.5f,color);
            GUI.matrix=matrix;
        }
        internal void Arc(Vector3 center,Vector3 direction,float radius,float angle,Color color)
        {
            var previous=center;
            for(int n=0;n<=24;n++)
            {
                var next=center+Quaternion.Euler(0,angle*(n/12f-1),0)*direction*radius;
                if(n>0 || angle<180) Segment(previous,next,color);
                previous=next;
            }
            if(angle<180) Segment(previous,center,color);
        }
        internal void DebugActor(Transform head,Vector3 goal,string state)
        {
            if(Layer("states")) DebugLabel(head.position+Vector3.up*.38f,state);
            if(Layer("paths")) Segment(head.position,goal+Vector3.up*.2f,Color.magenta);
            if(Layer("vision")) Arc(head.position,head.forward,ActorVision.Range,ActorVision.HalfAngle,Color.cyan);
        }
        void DrawDiagnostics(float scale,float w,float h)
        {
            pixels=scale;
            if(Layer("fps")) Text(w-140,-h+18,120,28,Mathf.RoundToInt(1/Mathf.Max(.0001f,Time.unscaledDeltaTime))+" FPS",16,Color.green);
            if(store && (Layer("vision") || Layer("paths") || Layer("states") || Layer("loot") || Layer("hearing"))) store.Diagnostics(this);
            if(!Layer("colliders") && !Layer("loot")) return;
            nearby??=new Collider[128];
            int count=Physics.OverlapSphereNonAlloc(transform.position,10,nearby);
            for(int i=0;i<count;i++)
            {
                var box=nearby[i];nearby[i]=null;
                if(Layer("loot") && box.TryGetComponent<DroppedItem>(out var item)) DebugLabel(box.bounds.center,item.name);
                if(!Layer("colliders") || box==player) continue;
                var b=box.bounds;
                Vector3 Corner(int n)=>new((n&1)==0?b.min.x:b.max.x,(n&2)==0?b.min.y:b.max.y,(n&4)==0?b.min.z:b.max.z);
                for(int n=0;n<8;n++)
                    for(int axis=1;axis<=4;axis*=2)
                        if((n&axis)==0) Segment(Corner(n),Corner(n|axis),Color.green);
            }
        }
    }
}
#endif
